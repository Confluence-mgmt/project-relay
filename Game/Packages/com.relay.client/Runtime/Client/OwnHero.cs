using System;
using System.Collections.Generic;
using Relay.Protocol;
using Relay.Sim;

namespace Relay.Client
{
    /// <summary>
    /// The own hero as it should be drawn: it answers to an order on the next tick and does not wait for the server. This is the
    /// one place to ask for its place and facing. Everybody else is drawn from <see cref="ClientState.Recent"/>.
    /// <para>It plays the real rules on a small world of its own that holds only what the newest snapshot says. With every
    /// snapshot it starts again from there and repeats the orders the server has not answered. A small error glides away, a
    /// large one is corrected at once and counted.</para>
    /// <para>It has no HP, cooldowns, hits or blocks on purpose. Those come from <see cref="ClientState"/> and nowhere else.</para>
    /// </summary>
    public sealed class OwnHero
    {
        /// <summary>SPEC section 21: an error of this much or more is not smoothed.</summary>
        public const int SnapMm = 500;

        /// <summary>SPEC section 21: a smaller one is gone after this time.</summary>
        public const int SmoothMs = 100;

        /// <summary>It waits when the server is silent for so long. Otherwise a lost connection would look like a good walk.</summary>
        public const int MaxAheadTicks = 20;

        private const int SnapshotEveryTicks = 2;
        private const int WaysKept = 64; // more than it can ever be ahead

        private readonly OwnHeroRules _rules;
        private readonly WorldState _world;
        private readonly Simulation _simulation;
        private readonly LeadClock _clock = new LeadClock();
        private readonly List<OwnOrder> _orders = new List<OwnOrder>(); // oldest first
        private readonly Way[] _ways = new Way[WaysKept];
        private readonly Vec2?[] _lastSeen = new Vec2?[WorldState.SeatCount];
        private readonly List<StampedCommand> _commands = new List<StampedCommand>();

        private SnapshotMessage? _newest;
        private int _seat, _targetId, _sequence;
        private bool _isOver;
        private Kept? _kept;
        private Vec2 _before; // where it stood when the last tick began. It is drawn between that and where it stands now
        private Vec2 _offset; // how far the drawn place still is from the right one
        private long _nowMs, _offsetSinceMs;

        internal OwnHero(OwnHeroRules rules)
        {
            _rules = rules;
            _world = new WorldState(0, rules.Heroes);
            var stages = new NoOutcomes();
            _simulation = new Simulation(_world, new CommandIntake(), new MovementStage(), stages, stages, stages, rules.Map);
        }

        /// <summary>False before the first snapshot. Then nothing else here means anything.</summary>
        public bool IsKnown => _newest != null;

        /// <summary>Where to draw it now, in whole millimetres.</summary>
        public Vec2 Position => Exact() + Offset();

        /// <summary>Where to draw it looking now, as long as <see cref="Direction.Scale"/>. It turns at once, as in the rules.</summary>
        public Vec2 Facing => new Vec2(Me.Facing.X, Me.Facing.Y);

        /// <summary>
        /// The server tick that is drawn, with its fraction. It is ahead of the newest snapshot, by about the time an order takes
        /// there and an answer takes back. The ticks of <see cref="Windup"/> and <see cref="Cast"/> are on this scale.
        /// </summary>
        public double Tick => _clock.Now;

        /// <summary>The basic attack to draw winding up. Null when there is none.</summary>
        public OwnWindup? Windup => Me.Windup is AttackWindup w ? new OwnWindup(w.TargetId, w.StartTick, w.StartTick + Me.Def.Basic.WindupTicks) : (OwnWindup?)null;

        /// <summary>The cast to draw. Null when there is none.</summary>
        public OwnCast? Cast => Me.Cast is ActiveCast c ? new OwnCast(c.Slot, c.StartTick, new Vec2(c.Aim.X, c.Aim.Y)) : (OwnCast?)null;

        /// <summary>How often the server put it elsewhere.</summary>
        public int Corrections { get; private set; }

        /// <summary>How many of them were too large to smooth.</summary>
        public int Snaps { get; private set; }

        /// <summary>For each correction, for measuring.</summary>
        public event Action<OwnCorrection>? Corrected;

        private HeroState Me => _world.Heroes[_seat];

        /// <summary>
        /// Orders are carried out here when a tick begins, so that is also the moment to send them: then they all take equally long.
        /// Null while no tick begins.
        /// </summary>
        internal int? SendTick => _isOver || _newest == null || _newest.Tick == 0 ? (int?)null : _world.Tick;

        internal void HeardJoinAnswer(double roundTripTicks) => _clock.HeardRoundTrip(roundTripTicks);

        internal void Give(OwnOrder order)
        {
            order.Tick = _world.Tick;
            if (SendTick != null) order.Lead = _clock.Lead;
            _orders.Add(order);
        }

        /// <summary>It was replaced before it was sent.</summary>
        internal void Withdraw(OwnOrder order) => _orders.Remove(order);

        internal void Hear(OrderRefusedMessage refused)
        {
            if (_kept?.Order.Sequence == refused.Sequence) _kept = null;
        }

        /// <summary>The match has ended. What is drawn is what the server said last.</summary>
        internal void Finish()
        {
            if (_isOver || _newest == null) return;
            _isOver = true;
            Vec2 drawn = Position;
            _orders.Clear();
            Load(_newest);
            Vec2 error = drawn - Exact();
            Glide(error.LengthSquared >= (long)SnapMm * SnapMm ? default : error);
        }

        /// <summary>Goes on to this moment. Call it before anything that arrived is handed in.</summary>
        internal void Advance(long nowMs)
        {
            _nowMs = nowMs;
            if (_isOver || _newest == null || _newest.Tick == 0) return;
            _clock.Run(ClockOf(nowMs), _newest.Tick + MaxAheadTicks);
            CatchUp();
        }

        /// <param name="snapshot">Full, and newer than the one before.</param>
        /// <param name="seat">Of this player.</param>
        internal void Take(SnapshotMessage snapshot, int seat)
        {
            if (_isOver || !(snapshot.Find(seat + 1) is HeroSnapshot me)) return;
            var earlier = _newest;
            bool wasRunning = earlier?.Tick > 0;
            bool isBackToLife = me.Hp > 0 && earlier?.Find(seat + 1)?.Hp == 0;
            Vec2 drawn = wasRunning ? Exact() : default;

            _seat = seat;
            _newest = snapshot;
            foreach (var hero in snapshot.Heroes) _lastSeen[hero.EntityId - 1] = hero.Position;
            double clock = ClockOf(_nowMs);
            if (snapshot.Tick > 0) _clock.HeardSnapshot(clock, snapshot.Tick);
            HearAnswers(snapshot, earlier);

            if (snapshot.Tick == 0)
            {
                Load(snapshot);
                return;
            }
            _clock.JumpIfFarOff(clock, snapshot.Tick, isForced: !wasRunning);
            Load(snapshot);
            LetOthersWalkOn(snapshot, earlier);
            CatchUp();

            if (!wasRunning || isBackToLife)
            {
                _offset = default;
                return;
            }
            Vec2 error = drawn - Exact();
            if (error == default) return;
            Corrections++;
            bool isSnap = error.LengthSquared >= (long)SnapMm * SnapMm;
            Glide(isSnap ? default : Offset() + error);
            if (isSnap) Snaps++;
            Corrected?.Invoke(new OwnCorrection(snapshot.Tick, (int)error.Length, isSnap));
        }

        // The client's own clock, in ticks from any starting point.
        internal static double ClockOf(long ms) => ms * (double)Simulation.TicksPerSecond / 1000;

        /// <summary>It is drawn this far off now, and in a short time where it belongs.</summary>
        private void Glide(Vec2 offset)
        {
            _offset = offset;
            _offsetSinceMs = _nowMs;
        }

        private Vec2 Offset()
        {
            long left = SmoothMs - (_nowMs - _offsetSinceMs);
            return left <= 0 ? default : new Vec2((int)(_offset.X * left / SmoothMs), (int)(_offset.Y * left / SmoothMs));
        }

        /// <summary>The place the rules give for this moment, between two ticks.</summary>
        private Vec2 Exact()
        {
            double part = Math.Max(0, Math.Min(1, _clock.Now - (_world.Tick - 1)));
            Vec2 way = Me.Position - _before;
            return _before + new Vec2((int)Math.Round(way.X * part), (int)Math.Round(way.Y * part));
        }

        // One tick further than what is drawn, so that there is always something to draw towards.
        private void CatchUp()
        {
            while (_world.Tick <= _clock.Now) Step();
        }

        private void Step()
        {
            _commands.Clear();
            foreach (var order in _orders)
            {
                if (order.IsDone || order.Tick > _world.Tick) continue;
                order.IsDone = true;
                // As the server: someone who is not seen is nobody.
                int target = _newest!.Find(order.TargetId) == null ? EntityIds.None : order.TargetId;
                _commands.Add(new StampedCommand(_world.Tick, new Command(_seat, ++_sequence, 0, order.Verb, target, order.Aim.X, order.Aim.Y)));
            }
            _before = Me.Position;
            _simulation.Step(_commands);
            _ways[_world.Tick % WaysKept] = new Way(_world.Tick, Me);
        }

        /// <summary>Lets go of the orders the server has read, and learns from when it did.</summary>
        private void HearAnswers(SnapshotMessage snapshot, SnapshotMessage? earlier)
        {
            int answered = 0;
            foreach (var order in _orders)
            {
                if (order.Sequence == 0 || order.Sequence > snapshot.LastSequence) break;
                answered++;
                // The snapshot before did not know it yet, so it was carried out on one of the two ticks in between. Here too, or not?
                if (order.Lead is double lead && earlier != null && snapshot.Tick - earlier.Tick == SnapshotEveryTicks)
                    _clock.HeardAnswer(lead + Math.Max(earlier.Tick, Math.Min(snapshot.Tick - 1, order.Tick)) - order.Tick);

                if (order.Verb == Verb.AttackTarget) _targetId = order.TargetId;
                else if (order.Verb != Verb.Move) _kept = AbilitySlots.Of(order.Verb).HasValue ? new Kept(order, earlier?.Tick ?? 0, snapshot.Tick - 1) : null;
            }
            _orders.RemoveRange(0, answered);
            if (snapshot.Own!.OrderTargetId != EntityIds.None) _targetId = snapshot.Own.OrderTargetId;
            if (_kept != null && !IsStillKept(_kept, snapshot)) _kept = null;
        }

        /// <summary>
        /// A cast can wait at the server for the end of another one (rulings R20 and R38). The snapshot does not say so, but it
        /// follows from the rest: the server has read it, it has not started, and what it waits for is not over.
        /// </summary>
        private bool IsStillKept(Kept kept, SnapshotMessage snapshot)
        {
            var hero = _rules.Heroes[_seat];
            var slot = AbilitySlots.Of(kept.Order.Verb)!.Value;
            var own = snapshot.Own!;
            if (!(hero.Ability(slot) is AbilityDef ability)) return false;
            int next = own.Abilities[(int)slot].NextCastTick;
            int started = next - ability.TicksBetweenCasts;
            if (started >= kept.ReadFrom && started < snapshot.Tick) return false;
            foreach (var status in own.Statuses)
                if (status.Kind == StatusKind.Stun) return false;
            int free = own.Cast is CastSnapshot cast ? Math.Max(next, cast.StartTick + hero.Ability(cast.Slot)!.ControlTick) : next;
            // Pressed too early it was refused. The message about that can be later than the snapshot.
            return free >= snapshot.Tick && kept.ReadTo >= ability.UnlockTick && kept.ReadTo >= free - CastingStage.BufferTicks;
        }

        /// <summary>Makes the small world exactly what this snapshot says. Whoever is not in it is not in the way either.</summary>
        private void Load(SnapshotMessage snapshot)
        {
            _world.Tick = snapshot.Tick;
            foreach (var hero in _world.Heroes)
            {
                Clear(hero);
                if (!(snapshot.Find(hero.EntityId) is HeroSnapshot seen)) continue;
                hero.Hp = seen.Hp;
                hero.Position = seen.Position;
                if (Direction.TryFrom(seen.Facing, out var facing)) hero.Facing = facing;
                if (hero.Seat == _seat && hero.IsAlive) LoadOwn(hero, seen, snapshot.Own!);
            }
            _before = Me.Position;

            foreach (var order in _orders) order.IsDone = false;
            _sequence = 0;
            _world.Seats[_seat].LastSequence = 0;
            _world.Seats[_seat].CommandLoad = 0;

            // The snapshot does not say which way round a wall it goes. If it was right about this moment, it goes on along its way.
            var way = _ways[snapshot.Tick % WaysKept];
            if (way.Tick == snapshot.Tick && Me.IsAlive) way.GiveTo(Me);
            _ways[snapshot.Tick % WaysKept] = new Way(snapshot.Tick, Me);
        }

        /// <summary>
        /// Whoever walked until now is expected to walk on. Otherwise a chase would end here at every place where the other one
        /// was. It only matters for the own steps: nobody is drawn there.
        /// </summary>
        private void LetOthersWalkOn(SnapshotMessage snapshot, SnapshotMessage? earlier)
        {
            if (earlier == null || snapshot.Tick - earlier.Tick > MaxAheadTicks) return;
            foreach (var hero in _world.Heroes)
            {
                if (hero.Seat == _seat || !hero.IsAlive || !(snapshot.Find(hero.EntityId) is HeroSnapshot now) || now.Windup.HasValue) continue;
                if (!(earlier.Find(hero.EntityId) is HeroSnapshot then) || then.Hp == 0) continue;
                Vec2 way = now.Position - then.Position;
                long walked = way.Length * Simulation.TicksPerSecond / (snapshot.Tick - earlier.Tick);
                // Slower is a push or somebody who has just stopped, and faster is a dash. Nothing is known about how those go on.
                if (walked < hero.Def.SpeedMmPerSec / 2 || walked > hero.Def.SpeedMmPerSec * 11L / 10) continue;
                Vec2 goal = hero.Position + Direction.From(way).Offset(hero.Def.SpeedMmPerSec);
                if (!Crossroads.Contains(goal)) continue;
                hero.Order = OrderKind.Move;
                hero.MoveGoal = goal;
            }
        }

        private void LoadOwn(HeroState hero, HeroSnapshot seen, OwnSnapshot own)
        {
            hero.MoveRemainder = own.MoveRemainder;
            hero.Order = own.Order;
            hero.OrderTargetId = own.OrderTargetId;
            hero.MoveGoal = own.MoveGoal;
            if (own.Order == OrderKind.Attack && own.OrderTargetId == EntityIds.None)
            {
                // He is out of sight. The server sends the hero to where he was seen last (SPEC section 04).
                hero.Order = OrderKind.Move;
                hero.MoveGoal = _targetId == EntityIds.None ? hero.Position : _lastSeen[_targetId - 1] ?? hero.Position;
            }
            if (seen.Windup is WindupSnapshot windup) hero.Windup = new AttackWindup(windup.CastId, windup.TargetId, windup.StartTick);
            hero.AttackReadyTick = own.AttackReadyTick;
            for (int slot = 0; slot < hero.Abilities.Length; slot++) hero.Abilities[slot] = own.Abilities[slot];
            if (own.Cast is CastSnapshot cast && Direction.TryFrom(cast.Aim, out var aim)) hero.Cast = new ActiveCast(cast.CastId, cast.Slot, cast.StartTick, aim, cast.DashStopped);
            var statuses = new Status[own.Statuses.Count];
            for (int i = 0; i < statuses.Length; i++) statuses[i] = new Status(own.Statuses[i].Kind, EntityIds.None, own.Statuses[i].AmountBp, own.Statuses[i].EndTick);
            hero.Statuses = statuses;
            if (_kept is Kept kept) hero.BufferedCast = new BufferedCast(0, AbilitySlots.Of(kept.Order.Verb)!.Value, kept.Order.Aim);
        }

        // Shields, guard and bonus are left out: they change only what a hit does.
        private static void Clear(HeroState hero)
        {
            hero.Hp = 0;
            hero.MoveRemainder = default;
            hero.Order = OrderKind.None;
            hero.OrderTargetId = EntityIds.None;
            hero.MoveGoal = null;
            hero.Windup = null;
            hero.AttackReadyTick = 0;
            hero.Cast = null;
            hero.BufferedCast = null;
            hero.Statuses = Array.Empty<Status>();
            hero.Guard = null;
            hero.NextSearchTick = 0;
            default(Way).GiveTo(hero);
        }

        /// <summary>A cast the server has read on one of these ticks and that may still wait.</summary>
        private sealed class Kept
        {
            public Kept(OwnOrder order, int readFrom, int readTo)
            {
                Order = order;
                ReadFrom = readFrom;
                ReadTo = readTo;
            }

            public OwnOrder Order { get; }
            public int ReadFrom { get; }
            public int ReadTo { get; }
        }

        /// <summary>What a hero remembers about its way around walls, as it was when a tick began.</summary>
        private readonly struct Way
        {
            private readonly Vec2[]? _route;
            private readonly Vec2? _goal;
            private readonly Vec2 _place;
            private readonly int _nextSearchTick, _wayLeftMm, _progressTick;

            public Way(int tick, HeroState hero)
            {
                Tick = tick;
                _route = hero.Route;
                _goal = hero.RouteGoal;
                _place = hero.RoutePlace;
                _nextSearchTick = hero.NextSearchTick;
                _wayLeftMm = hero.WayLeftMm;
                _progressTick = hero.ProgressTick;
            }

            public int Tick { get; }

            /// <summary>The rules check it themselves: a way to another goal, or from another place, is looked for again.</summary>
            public void GiveTo(HeroState hero)
            {
                hero.Route = _route ?? Array.Empty<Vec2>();
                hero.RouteGoal = _goal;
                hero.RoutePlace = _place;
                hero.NextSearchTick = _nextSearchTick;
                hero.WayLeftMm = _wayLeftMm;
                hero.ProgressTick = _progressTick;
            }
        }
    }
}
