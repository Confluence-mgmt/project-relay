using System;
using System.Collections.Generic;
using Relay.Sim;

namespace Relay.Tools.Matrix
{
    /// <summary>Something that happened between the two. The sides are 0 for the first and 1 for the second, whatever their seats are.</summary>
    /// <param name="Tick">Counted from the first press.</param>
    /// <param name="By">Whose doing it is.</param>
    /// <param name="CastId">The same for all that comes from one press. It depends on the seats, so it is no part of a fingerprint.</param>
    public readonly record struct Moment(int Tick, SimEventKind Kind, int By, int Amount, int CastId);

    /// <summary>One hero at the end of one tick.</summary>
    public struct Frame
    {
        public Vec2 Place;
        public int Hp;

        /// <summary>The first tick on which he may cast again, if nothing else happens to him. Far away when he is dead.</summary>
        public int FreeAt;

        /// <summary>The same without the stuns on him, and the first tick on which his cast lets him walk.</summary>
        public int FreeWithoutStun, WalksAt;

        /// <summary>The first tick on which a basic may start.</summary>
        public int BasicAt;

        /// <summary>The first tick without a stun or a slow. 0 without one.</summary>
        public int StunEnd, SlowEnd;

        /// <summary>The slow means nothing to him: his cast allows him no more than what the slow would leave.</summary>
        public bool IsSlowHidden;

        public bool IsDashing;

        /// <summary>In the middle of a dash that goes through people (ruling R69). So standing in someone is right.</summary>
        public bool IsInTheAir;

        /// <summary>Its own dash moved it on this tick, also when that was the last step before someone or something stopped it.</summary>
        public bool MovedItself;

        /// <summary>The running cast whose dash is over for good. 0 without one.</summary>
        public int StoppedCastId;

        /// <summary>The cast that runs, and the first tick on which it would let him go. 0 without one.</summary>
        public int CastId, CastEnd;

        /// <summary>The windup that runs. 0 without one.</summary>
        public int WindupId;

        /// <summary>The bonus damage a block has given him, and its end.</summary>
        public int BonusBp, BonusEnd;
    }

    /// <summary>
    /// One meeting of two buttons, played on the real simulation from the first press until both are free again. The other four heroes are
    /// dead and far away. Everything goes in through commands, as from a player.
    /// </summary>
    public sealed class Exchange
    {
        /// <summary>After the last press. A basic that chases someone who runs would go on for ever.</summary>
        private const int MostTicks = 90;

        public const int Never = int.MaxValue / 2;

        private readonly MatrixHero[] _heroes;
        private readonly Press?[] _presses;
        private readonly HeroState[] _states;

        private Exchange(MatrixHero[] heroes, Press?[] presses, HeroState[] states, int[] pressTicks, Scene scene)
        {
            _heroes = heroes;
            _presses = presses;
            _states = states;
            PressTicks = pressTicks;
            Scene = scene;
        }

        public Scene Scene { get; }

        /// <summary>When each of them presses. Never for one who only stands or walks.</summary>
        public int[] PressTicks { get; }

        public List<Moment> Moments { get; } = new List<Moment>();
        public List<(int Tick, int Side, CastRefusalReason Reason)> Refusals { get; } = new List<(int, int, CastRefusalReason)>();

        /// <summary>By side, one for each tick.</summary>
        public List<Frame>[] Frames { get; } = { new List<Frame>(96), new List<Frame>(96) };

        /// <summary>How far its dash threw a foe who stood where it ended.</summary>
        public int[] ThrownMm { get; } = new int[2];

        /// <summary>How far a dash of the foe moved someone who stood still, before any hit of the foe had touched him. All of the way.</summary>
        public int[] ShovedMm { get; } = new int[2];

        /// <summary>On how many ticks he stood in a wall that is up, or wanted to walk past one and got nowhere. Those of the friend count for the first one.</summary>
        public int[] CaughtTicks { get; } = new int[2];

        private HeroState? _third;
        private readonly int[] _heldTicks = new int[2];
        private bool _hasRisen; // on this tick a wall has put people aside

        /// <summary>How deep the two still stood in each other after a tick was over.</summary>
        public int OverlapMm { get; private set; }

        public HeroDef Def(int side) => _heroes[side].Def;
        public string Id(int side) => _heroes[side].Id;
        public Press? Press(int side) => _presses[side];
        public Vec2 LastPlace(int side) => Frames[side][^1].Place;

        /// <summary>The tick of its death. <see cref="Never"/> when it lives.</summary>
        public int DeathOf(int side)
        {
            foreach (var m in Moments)
                if (m.By != side && (m.Kind == SimEventKind.Executed || m.Kind == SimEventKind.Damage && Frames[side][m.Tick].Hp == 0)) return m.Tick;
            return Never;
        }

        public int Count(int by, SimEventKind kind)
        {
            int count = 0;
            foreach (var m in Moments)
                if (m.By == by && m.Kind == kind) count++;
            return count;
        }

        /// <summary>HP and shields it took from the other.</summary>
        public int Damage(int by)
        {
            int sum = 0;
            foreach (var m in Moments)
                if (m.By == by && m.Kind is SimEventKind.Damage or SimEventKind.ShieldDamaged or SimEventKind.Executed) sum += m.Amount;
            return sum;
        }

        /// <summary>The first or second one acted: a cast or a windup began.</summary>
        public bool Started(int side) => Count(side, SimEventKind.CastStarted) + Count(side, SimEventKind.AttackStarted) > 0;

        public bool WasStopped(int side) => Count(side, SimEventKind.CastCancelled) + Count(side, SimEventKind.AttackCancelled) > 0;

        /// <summary>
        /// Plays it.
        /// </summary>
        /// <param name="offset">The second presses this many ticks after the first, or before it when negative.</param>
        /// <param name="swapped">The first one sits in red's seat. Places and ticks stay the same, so everything else has to as well.</param>
        /// <param name="stages">Other rules, for the tests of the flags.</param>
        public static Exchange Play(MatrixHero a, Press? pressA, MatrixHero b, Press? pressB, Scene scene, int offset, bool swapped = false,
            Func<StageSet>? stages = null)
        {
            int seatA = swapped ? 3 : 0, seatB = swapped ? 0 : 3;
            HeroDef blue = swapped ? b.Def : a.Def, red = swapped ? a.Def : b.Def;
            var world = new WorldState(1, new[] { blue, blue, blue, red, red, red });
            var simulation = new Simulation(world, stages?.Invoke() ?? new StageSet());
            for (int seat = 0; seat < WorldState.SeatCount; seat++)
                if (seat != seatA && seat != seatB) world.Heroes[seat].Hp = 0;

            var states = new[] { world.Heroes[seatA], world.Heroes[seatB] };
            Vec2 toB = Turned(scene.TurnDegrees, scene.DistanceMm);
            states[0].Position = default;
            states[1].Position = toB;
            if (Direction.TryFrom(toB, out Direction way))
            {
                states[0].Facing = way;
                states[1].Facing = -way;
            }
            foreach (var hero in states)
                hero.Hp = scene.Health switch { Health.Full => hero.MaxHp, Health.Hurt => hero.MaxHp * 35 / 100, _ => 1 };

            pressA?.Prepare(states[0], states[1]);
            pressB?.Prepare(states[1], states[0]);

            var ticks = new[] { pressA == null ? Never : Math.Max(0, -offset), pressB == null ? Never : Math.Max(0, offset) };
            var exchange = new Exchange(new[] { a, b }, new[] { pressA, pressB }, states, ticks, scene);
            if (scene.Third)
            {
                exchange._third = world.Heroes[seatA + 1];
                exchange._third.Position = Turned(scene.TurnDegrees, scene.DistanceMm / 2) + (Direction.TryFrom(new Vec2(-toB.Y, toB.X), out Direction aside) ? aside.Offset(600) : default);
                exchange._third.Hp = exchange._third.MaxHp;
            }
            exchange.Run(simulation, Math.Abs(offset) + MostTicks);
            return exchange;
        }

        private static Vec2 Turned(int degrees, int length)
        {
            degrees = (degrees % 360 + 360) % 360;
            int half = degrees > 180 ? 360 - degrees : degrees;
            return new Vec2((int)IntMath.DivRound((long)Angles.Cos(half) * length, Direction.Scale),
                (int)IntMath.DivRound((long)Angles.Sin(half) * length, Direction.Scale) * (degrees > 180 ? -1 : 1));
        }

        /// <summary>Turns a vector by some degrees to the left.</summary>
        private static Vec2 Turn(Vec2 v, int degrees)
        {
            if (degrees == 0) return v;
            long cos = Angles.Cos(degrees), sin = Angles.Sin(degrees);
            return new Vec2((int)IntMath.DivRound(v.X * cos - v.Y * sin, Direction.Scale), (int)IntMath.DivRound(v.X * sin + v.Y * cos, Direction.Scale));
        }

        private void Run(Simulation simulation, int mostTicks)
        {
            var world = simulation.World;
            var orders = new List<StampedCommand>();
            var before = new Vec2[2];
            var isBasicDone = new[] { !(_presses[0]?.Slot == null && _presses[0] != null), !(_presses[1]?.Slot == null && _presses[1] != null) };
            int sequence = 0, lastPress = 0;
            foreach (int tick in PressTicks)
                if (tick != Never) lastPress = Math.Max(lastPress, tick);

            for (int tick = 0; tick <= mostTicks; tick++)
            {
                orders.Clear();
                for (int side = 0; side < 2; side++)
                {
                    before[side] = _states[side].Position;
                    if (tick == 0 && WalkOf(side) is Vec2 goal) Order(side, Verb.Move, goal);
                    if (tick == PressTicks[side]) GivePress(side);
                    // One basic is enough. Without this he would go on hitting for ever.
                    if (isBasicDone[side] && _presses[side] is Press done && done.Slot == null && _states[side].Order == OrderKind.Attack) Order(side, Verb.Stop, default);
                }

                TickData data = simulation.Step(orders);
                Read(data, tick, isBasicDone);
                for (int side = 0; side < 2; side++) Frames[side].Add(FrameOf(side, tick));
                _hasRisen = Array.Exists(world.Ramparts, r => r.RiseTick == tick);
                Watch(tick, before);
                WatchWalls(world, before);
                if (tick >= lastPress && IsQuiet(world, isBasicDone)) break;
            }

            void Order(int side, Verb verb, Vec2 aim, int target = EntityIds.None) =>
                orders.Add(new StampedCommand(world.Tick, new Command(_states[side].Seat, ++sequence, 0, verb, target, aim.X, aim.Y)));

            void GivePress(int side)
            {
                Press press = _presses[side]!;
                HeroState foe = _states[1 - side];
                if (press.Slot is AbilitySlot slot)
                {
                    Vec2 aim = foe.Position - _states[side].Position;
                    if (press.AbilityOf(Def(side))?.Wall != null) aim = AimOfWall(aim);
                    aim = Turn(press.Away ? -aim : aim, side == 0 ? Scene.AimOff : Scene.OtherAimOff);
                    Order(side, Verb.CastQ + (int)slot, aim);
                }
                else Order(side, Verb.AttackTarget, default, foe.EntityId);
            }
        }

        /// <summary>From himself to the middle of the wall.</summary>
        private Vec2 AimOfWall(Vec2 toFoe)
        {
            const int behindMm = 1_000, besideMm = 3_000;
            if (!Direction.TryFrom(toFoe, out Direction way)) return toFoe;
            return Scene.Wall switch
            {
                WallSpot.Between => new Vec2(toFoe.X / 2, toFoe.Y / 2),
                WallSpot.Behind => toFoe + way.Offset(behindMm),
                WallSpot.Beside => toFoe + Direction.From(new Vec2(-way.Y, way.X)).Offset(besideMm),
                _ => toFoe,
            };
        }

        /// <summary>Where it walks from the start. Null when it stands.</summary>
        private Vec2? WalkOf(int side)
        {
            const int far = 25_000;
            Vec2 self = _states[side].Position, foe = _states[1 - side].Position;
            if (!Direction.TryFrom(foe - self, out Direction to)) return null;
            return (side == 0 ? Scene.Walk : Scene.OtherWalk) switch
            {
                Walk.Closer => foe,
                Walk.Away => self + (-to).Offset(far),
                Walk.Around => self + Turn(to.Offset(far), 90),
                _ => (Vec2?)null,
            };
        }

        private void Read(TickData data, int tick, bool[] isBasicDone)
        {
            foreach (var e in data.Events)
            {
                int by = SideOf(e.SourceId);
                // A stun or a guard is told about by the one who did it. What stopped is told about by the one it belongs to.
                if (by < 0 || _third != null && e.TargetId == _third.EntityId) continue;
                Moments.Add(new Moment(tick, e.Kind, by, e.Amount, e.CastId));
            }
            foreach (var refusal in data.CastRefusals)
                for (int side = 0; side < 2; side++)
                    if (_states[side].Seat == refusal.Seat) Refusals.Add((tick, side, refusal.Reason));

            for (int side = 0; side < 2; side++)
            {
                if (isBasicDone[side]) continue;
                bool started = false, stopped = false;
                foreach (var m in Moments)
                {
                    if (m.By != side) continue;
                    if (m.Kind == SimEventKind.AttackStarted) (started, stopped) = (true, false);
                    if (m.Kind == SimEventKind.AttackCancelled) stopped = true;
                }
                isBasicDone[side] = started && !stopped && !_states[side].Windup.HasValue;
            }
        }

        private int SideOf(int id) => id == _states[0].EntityId ? 0 : id == _states[1].EntityId ? 1 : -1;

        private Frame FrameOf(int side, int tick)
        {
            HeroState hero = _states[side];
            int next = tick + 1;
            var frame = new Frame { Place = hero.Position, Hp = hero.Hp, FreeAt = Never, FreeWithoutStun = Never, WalksAt = Never, BasicAt = hero.AttackReadyTick };
            if (hero.DamageBuff is DamageBuff buff) (frame.BonusBp, frame.BonusEnd) = (buff.BonusBp, buff.EndTick);
            if (!hero.IsAlive) return frame;

            int slowBp = 0;
            foreach (var status in hero.Statuses)
            {
                if (status.Kind == StatusKind.Stun) frame.StunEnd = Math.Max(frame.StunEnd, status.EndTick);
                if (status.Kind == StatusKind.Slow) (frame.SlowEnd, slowBp) = (Math.Max(frame.SlowEnd, status.EndTick), Math.Max(slowBp, status.AmountBp));
            }

            int free = next, walks = next;
            bool isCancelled = false;
            if (hero.Cast is ActiveCast cast)
            {
                AbilityDef ability = hero.Def.Ability(cast.Slot)!;
                int castTick = tick - cast.StartTick;
                // Arms that are up come down with whatever he starts (ruling R101).
                if (!hero.IsBlocking) free = Math.Max(free, cast.StartTick + ability.ControlTick);
                (frame.CastId, frame.CastEnd) = (cast.CastId, hero.IsBlocking ? cast.StartTick + ability.ControlTick : free);
                if (ability.WalkingBp == 0) walks = free;
                frame.IsSlowHidden = ability.WalkingBp > 0 && ability.WalkingBp <= DamageFormula.FullBp - slowBp;
                isCancelled = frame.StunEnd > next && castTick + 1 <= ability.LastEffectTick;
                frame.IsDashing = !cast.DashStopped && ability.Dash?.MovesOn(castTick) == true;
                bool wasStopped = cast.DashStopped && tick > 0 && Frames[side][tick - 1].StoppedCastId == cast.CastId;
                frame.StoppedCastId = cast.DashStopped ? cast.CastId : 0;
                frame.MovedItself = ability.Dash?.MovesOn(castTick) == true && !wasStopped;
                frame.IsInTheAir = frame.IsDashing && ability.Dash is DashDef dash && !dash.StopsAtBodies && castTick < dash.FirstTick + dash.Ticks - 1;
            }
            if (hero.Windup is AttackWindup windup)
            {
                frame.WindupId = windup.CastId;
                free = Math.Max(free, windup.StartTick + hero.Def.Basic.WindupTicks + 1);
                isCancelled |= frame.StunEnd > next;
            }
            if (isCancelled) free = walks = next;
            frame.FreeWithoutStun = free;
            frame.WalksAt = walks;
            frame.FreeAt = Math.Max(free, frame.StunEnd);
            return frame;
        }

        private void Watch(int tick, Vec2[] before)
        {
            int touching = Def(0).RadiusMm + Def(1).RadiusMm;
            for (int side = 0; side < 2; side++)
            {
                Frame frame = Frames[side][tick], foe = Frames[1 - side][tick];
                if (frame.IsDashing)
                {
                    ActiveCast cast = _states[side].Cast!.Value;
                    DashDef dash = Def(side).Ability(cast.Slot)!.Dash!.Value;
                    int castTick = tick - cast.StartTick;
                    bool isLast = castTick == dash.FirstTick + dash.Ticks - 1;
                    bool wantsInside = (before[side] + dash.StepOn(castTick, cast.Aim) - before[1 - side]).LengthSquared < (long)touching * touching;
                    if (isLast && wantsInside && foe.Hp > 0 && !foe.MovedItself && Stands(1 - side)) ThrownMm[side] = (int)(foe.Place - before[1 - side]).Length;
                }
                else if (foe.MovedItself && !frame.MovedItself && Stands(side) && !WasHit(side) && !_hasRisen) ShovedMm[side] += (int)(frame.Place - before[side]).Length;
            }
            if (Frames[0][tick].Hp > 0 && Frames[1][tick].Hp > 0 && !Frames[0][tick].IsInTheAir && !Frames[1][tick].IsInTheAir)
                OverlapMm = Math.Max(OverlapMm, touching - (int)(Frames[0][tick].Place - Frames[1][tick].Place).Length);
        }

        /// <summary>
        /// Nobody is ever in a wall that stands, and nobody who wants to get around one is held by it. Someone who comes up against his foe is held by him, and someone
        /// who wants to go to where it stands waits beside it. To stop for one or two ticks is no complaint: he may just have come there or lost sight of his foe.
        /// </summary>
        private void WatchWalls(WorldState world, Vec2[] before)
        {
            const int feltTicks = 3;
            // A tick with no wall costs nothing here: there are 100 million of them in a check.
            var up = world.Ramparts.Length == 0 ? world.Ramparts : Array.FindAll(world.Ramparts, r => r.IsUp(world.Tick));
            if (up.Length == 0)
            {
                _heldTicks[0] = _heldTicks[1] = 0;
                return;
            }
            bool IsIn(Vec2 place, HeroState who) => Array.Exists(up, r => r.Overlaps(place, place, who.Def.RadiusMm));
            for (int side = 0; side < 2; side++)
            {
                HeroState hero = _states[side], foe = _states[1 - side];
                int touching = hero.Def.RadiusMm + foe.Def.RadiusMm + 50;
                bool isHeld = hero.IsAlive && hero.CanWalk && hero.MoveGoal is Vec2 goal && goal != hero.Position && !IsIn(goal, hero)
                    && hero.Position == before[side] && (hero.Position - foe.Position).LengthSquared > (long)touching * touching;
                _heldTicks[side] = isHeld ? _heldTicks[side] + 1 : 0;
                if (_heldTicks[side] >= feltTicks || hero.IsAlive && IsIn(hero.Position, hero)) CaughtTicks[side]++;
            }
            if (_third != null && IsIn(_third.Position, _third)) CaughtTicks[0]++;
        }

        private bool Stands(int side) => !_states[side].MoveGoal.HasValue && (side == 0 ? Scene.Walk : Scene.OtherWalk) == Walk.Stands;

        private bool WasHit(int side)
        {
            foreach (var m in Moments)
                if (m.By != side && m.Kind is SimEventKind.Damage or SimEventKind.Blocked or SimEventKind.ShieldDamaged) return true;
            return false;
        }

        private bool IsQuiet(WorldState world, bool[] isBasicDone)
        {
            if (world.Projectiles.Length + world.FollowingShots.Length + world.GroundAreas.Length > 0) return false;
            bool isFight = _states[0].IsAlive && _states[1].IsAlive;
            for (int side = 0; side < 2; side++)
            {
                HeroState hero = _states[side];
                if (!hero.IsAlive) continue;
                if (hero.Cast.HasValue || hero.Windup.HasValue || hero.Guard.HasValue || hero.Has(StatusKind.Stun) || isFight && !isBasicDone[side]) return false;
            }
            return true;
        }

        /// <summary>The same happened to the same people at the same time and at the same place. All that a fingerprint sees counts.</summary>
        public bool IsSameAs(Exchange other) => Signature() == other.Signature();

        private ulong Signature()
        {
            var hasher = new StateHasher();
            WriteTo(hasher);
            return hasher.Checksum;
        }

        /// <summary>
        /// For the fingerprint, everything that a player could notice: what happened, what was refused and why, and for every tick where both
        /// were, their HP, stuns, slows and bonus damage. On one tick the events come in the order of the seats, so each side is written alone.
        /// </summary>
        public void WriteTo(StateHasher hasher)
        {
            for (int side = 0; side < 2; side++)
            {
                hasher.AddLength(Count(side));
                foreach (var m in Moments)
                {
                    if (m.By != side) continue;
                    hasher.Add(m.Tick);
                    hasher.Add((int)m.Kind);
                    hasher.Add(m.Amount);
                }
                foreach (var refusal in Refusals)
                {
                    if (refusal.Side != side) continue;
                    hasher.Add(refusal.Tick);
                    hasher.Add((int)refusal.Reason);
                }
                hasher.AddLength(Frames[side].Count);
                Frame last = default;
                foreach (Frame f in Frames[side])
                {
                    // Most ticks change nothing but the place, if that.
                    hasher.Add(f.Place.X);
                    hasher.Add(f.Place.Y);
                    bool isSame = f.Hp == last.Hp && f.StunEnd == last.StunEnd && f.SlowEnd == last.SlowEnd && f.BonusBp == last.BonusBp && f.BonusEnd == last.BonusEnd;
                    hasher.Add(isSame);
                    last = f;
                    if (isSame) continue;
                    foreach (int part in new[] { f.Hp, f.StunEnd, f.SlowEnd, f.BonusBp, f.BonusEnd }) hasher.Add(part);
                }
            }
        }

        private int Count(int side)
        {
            int count = 0;
            foreach (var m in Moments)
                if (m.By == side) count++;
            return count;
        }
    }
}
