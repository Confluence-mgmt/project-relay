using System;
using System.Collections.Generic;

namespace Relay.Sim
{
    /// <summary>
    /// The Smith on the map. His rules are in <see cref="SmithState"/>. This tells him who is there and what they do, and turns what he says into shots.
    /// What his waves do to whom they meet is in <see cref="CombatStage"/>, and his rams come with <see cref="LaneStage"/>.
    /// </summary>
    public sealed class SmithStage : ISmithStage
    {
        private readonly List<SmithHero> _workHeroes = new List<SmithHero>();

        public void Halt(WorldState world, TickData tick)
        {
            foreach (var hero in world.Heroes)
            {
                ClaimPress? waited = hero.WaitingClaim;
                hero.WaitingClaim = null;
                if (!world.SmithMemory.IsHere || !hero.IsAlive) continue;
                SmithOrder? order = LastOf(tick, hero, SmithOrderKind.Claim, SmithOrderKind.LetGo);
                if (order is SmithOrder now) waited = now.Kind == SmithOrderKind.Claim ? new ClaimPress(now.Sequence, world.Tick) : (ClaimPress?)null;
                if (!(waited is ClaimPress pressed)) continue;
                bool isPressedNow = order.HasValue && world.SmithMemory.IsKneeling;
                if (isPressedNow ? HasLaterOrder(tick, hero, pressed.Sequence) : IsReplaced(tick, hero, pressed.Sequence)) continue;
                if (!world.SmithMemory.IsKneeling)
                {
                    // It is tried again on the next ticks, as a button is that waits for the end of a stun (rulings R27 and R121).
                    if (world.Tick - pressed.Tick < CastingStage.BufferTicks) hero.WaitingClaim = pressed;
                    continue;
                }
                if (!MayClaim(tick, hero)) continue;
                // As a stop order. The attack that winds up ends right after this, because nobody orders it any more.
                hero.Order = OrderKind.None;
                hero.OrderTargetId = EntityIds.None;
                hero.LostTargetId = EntityIds.None;
                hero.MoveGoal = null;
                if (!(hero.BufferedCast?.Sequence > pressed.Sequence)) hero.BufferedCast = null; // the newest press counts (ruling R121)
                if (hero.IsBlocking) Blocks.End(world, tick, hero); // F takes the arms down, like any other deed (ruling R116)
                RecallStage.Stop(world, tick, hero);
                tick.Claiming.Add(hero.EntityId);
            }
        }

        /// <summary>Of an F that waits: stop, hold, another button or a recall after it takes its place, and a walk does not, as with every button that waits (ruling R38). One that is refused does not.</summary>
        private static bool IsReplaced(TickData tick, HeroState hero, int sequence)
        {
            foreach (var stamped in tick.Commands)
            {
                Command later = stamped.Command;
                if (later.Seat != hero.Seat || later.Sequence <= sequence || later.Verb == Verb.Move || later.Verb == Verb.AttackTarget) continue;
                if (!tick.CastRefusals.Exists(r => r.Seat == later.Seat && r.Sequence == later.Sequence)) return true;
            }
            return false;
        }

        private static bool MayClaim(TickData tick, HeroState hero)
        {
            if (hero.IsStunned || !(!hero.Cast.HasValue || hero.IsBlocking) || HasCast(tick, hero)) return false;
            return Ranges.InRange(SmithState.Place, hero.Position, SmithState.ClaimReachMm);
        }

        /// <summary>The last order of a tick wins, as always.</summary>
        private static bool HasLaterOrder(TickData tick, HeroState hero, int sequence)
        {
            foreach (var stamped in tick.Commands)
                if (stamped.Command.Seat == hero.Seat && stamped.Command.Sequence > sequence && !AbilitySlots.Of(stamped.Command.Verb).HasValue) return true;
            return false;
        }

        public void Strike(WorldState world, TickData tick)
        {
            // Most of the match he is not here, and then nothing has to be made.
            if (!world.SmithMemory.IsHere && !SmithClock.IsWarning(world.Tick) && !SmithClock.IsSpawn(world.Tick)) return;
            _workHeroes.Clear();
            foreach (var hero in world.Heroes) _workHeroes.Add(new SmithHero(hero.EntityId, hero.Team, hero.Position, hero.IsAlive));
            var turn = world.SmithMemory.Strike(world.Tick, _workHeroes);
            Keep(world, tick, turn);
            foreach (var what in turn.Events)
            {
                if (what.Kind == SmithEventKind.WaveLeft)
                    world.FireShot(EntityIds.Smith, world.TakeCastId(), null, SmithWaves.Strike, what.Place, what.Direction, HitKind.True, wave: WaveKind.Strike);
                else if (what.Kind == SmithEventKind.ReturnLeft)
                    world.FireShot(what.HeroId, world.TakeCastId(), world.FindHero(what.HeroId)!.Team == Team.Blue ? Team.Red : Team.Blue, SmithWaves.Return,
                        what.Place, what.Direction, HitKind.True, wave: WaveKind.Return);
            }
        }

        public void Claim(WorldState world, TickData tick)
        {
            if (!world.SmithMemory.IsKneeling) return;
            _workHeroes.Clear();
            foreach (var hero in world.Heroes)
                _workHeroes.Add(new SmithHero(hero.EntityId, hero.Team, hero.Position, hero.IsAlive, tick.Claiming.Contains(hero.EntityId), BreakOf(world, tick, hero), PingOf(tick, hero)));

            RoadsLeft blue = default, red = default;
            foreach (var claim in world.SmithMemory.Claims)
            {
                if (!claim.IsDone(world.Tick)) continue;
                blue = RoadsOf(world, tick.Field!, Team.Blue);
                red = RoadsOf(world, tick.Field!, Team.Red);
                break;
            }
            Keep(world, tick, world.SmithMemory.Claim(world.Tick, _workHeroes, blue, red));
        }

        /// <summary>What he is now, and what everyone may know of it.</summary>
        internal static void Keep(WorldState world, TickData tick, SmithTurn turn)
        {
            world.SmithMemory = turn.Next;
            tick.SmithEvents.AddRange(turn.Events);
        }

        private static ClaimBreak BreakOf(WorldState world, TickData tick, HeroState hero)
        {
            foreach (var done in tick.Events)
                if (done.TargetId == hero.EntityId && (done.Kind == SimEventKind.Damage || done.Kind == SimEventKind.ShieldDamaged)
                    && world.FindHero(done.SourceId) is HeroState source && source.Team != hero.Team) return ClaimBreak.EnemyHeroDamage;
            if (tick.Pushed.Contains(hero.EntityId) || tick.PutAside.Contains(hero.EntityId) || hero.Has(StatusKind.Taunt)) return ClaimBreak.Displaced;
            if (LastOf(tick, hero, SmithOrderKind.Claim, SmithOrderKind.LetGo)?.Kind == SmithOrderKind.LetGo) return ClaimBreak.LetGo;
            if (HasCast(tick, hero) || hero.RecallStartTick.HasValue) return ClaimBreak.Cast;
            // Whoever pressed F after it has not taken a step.
            return !tick.Claiming.Contains(hero.EntityId) && HasToWalk(tick, hero) ? ClaimBreak.Moved : ClaimBreak.None;
        }

        private static bool HasCast(TickData tick, HeroState hero)
        {
            foreach (var started in tick.Events)
                if (started.Kind == SimEventKind.CastStarted && started.SourceId == hero.EntityId) return true;
            return false;
        }

        /// <summary>He was sent somewhere or at someone on this tick, however short the way is.</summary>
        private static bool HasToWalk(TickData tick, HeroState hero)
        {
            foreach (var stamped in tick.Commands)
                if (stamped.Command.Seat == hero.Seat && (stamped.Command.Verb == Verb.Move || stamped.Command.Verb == Verb.AttackTarget)) return true;
            return false;
        }

        private static SmithLane? PingOf(TickData tick, HeroState hero) => LastOf(tick, hero, SmithOrderKind.PingUpper, SmithOrderKind.PingLower)?.Kind switch
        {
            SmithOrderKind.PingUpper => SmithLane.Upper,
            SmithOrderKind.PingLower => SmithLane.Lower,
            _ => (SmithLane?)null,
        };

        /// <summary>The last order of this hero of one of these two kinds, null without one.</summary>
        private static SmithOrder? LastOf(TickData tick, HeroState hero, SmithOrderKind one, SmithOrderKind other)
        {
            for (int i = tick.SmithOrders.Count - 1; i >= 0; i--)
            {
                SmithOrder order = tick.SmithOrders[i];
                if (order.Seat == hero.Seat && (order.Kind == one || order.Kind == other)) return order;
            }
            return null;
        }

        private static RoadsLeft RoadsOf(WorldState world, MatchField field, Team team) =>
            new RoadsLeft(RoadLeft(world, field, team, SmithLane.Upper), RoadLeft(world, field, team, SmithLane.Lower));

        /// <summary>From the team's foremost minion on this road to the gate that still stands there, or else to the core. Null without a minion.</summary>
        private static int? RoadLeft(WorldState world, MatchField field, Team team, SmithLane lane)
        {
            var road = field.Road(team, lane);
            Vec2 end = field.Core(team == Team.Blue ? Team.Red : Team.Blue);
            for (int i = 0; i < world.Structures.Length; i++)
                if (world.Structures[i].Team != team && world.Structures[i].Lane == lane && world.Structures[i].IsAlive) end = world.Structures[i].Place;
            LaneRoad.Nearest(road, end, out int goal);

            int? left = null;
            for (int i = 0; i < world.Minions.Length; i++)
            {
                ref readonly Minion minion = ref world.Minions[i];
                if (minion.Team != team || minion.Lane != lane || !minion.IsAlive) continue;
                LaneRoad.Nearest(road, minion.Place, out int along);
                int rest = Math.Max(0, goal - along);
                if (left == null || rest < left) left = rest;
            }
            return left;
        }
    }
}
