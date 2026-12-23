using Relay.Sim;
using Relay.Sim.Tests.World;

namespace Relay.Sim.Tests.Recall
{
    /// <summary>SPEC sections 04 and 05: five seconds of standing still, and home. What ends it, and what does not.</summary>
    public class RecallTests
    {
        private const int Began = 100, Home = Began + 150;
        private static readonly Vec2 Spot = new(-30_000, 0);

        /// <summary>A match on open ground with gates and camps that do nothing. What hits whom comes from the test. The other way round it is red who recalls.</summary>
        private sealed class Match
        {
            private readonly StandingUnits _units = new();
            private readonly Simulation _simulation;
            private readonly List<StampedCommand> _next = new();
            private readonly bool _isRed;
            private int _sequence;

            public Match(bool isRed = false, bool hasField = true, HeroDef? hero = null)
            {
                _isRed = isRed;
                var world = new WorldState(7, Enumerable.Repeat(hero ?? JinwooKit.Practice, 6).ToArray());
                var idle = new IdleStages();
                _simulation = new Simulation(world, new StageSet { Lanes = _units, Camps = _units, Economy = idle, Ending = idle }, field: hasField ? TestField.Crossroads : null);
                Me.Position = Turned(Spot);
            }

            public WorldState World => _simulation.World;
            public HeroState Me => World.Heroes[_isRed ? 3 : 0];
            public HeroState Foe => World.Heroes[_isRed ? 0 : 3];
            public HeroState Friend => World.Heroes[_isRed ? 4 : 1];
            public Vec2 Fountain => new(_isRed ? 68_000 : -68_000, 2_000);
            public List<TickData> Ticks { get; } = new();
            public (int Tick, int Amount)[] Told(MatchEventKind kind) => Ticks.SelectMany(t => t.Announcements).Where(a => a.Kind == kind && a.UnitId == Me.EntityId).Select(a => (a.Tick, a.Amount)).ToArray();
            public CastRefusalReason[] Refused => Ticks.SelectMany(t => t.CastRefusals).Where(r => r.Seat == Me.Seat).Select(r => r.Reason).ToArray();

            public Vec2 Turned(Vec2 place) => _isRed ? new Vec2(-place.X, place.Y) : place;

            public Match Send(Verb verb, int target = 0, Vec2 aim = default)
            {
                aim = Turned(aim);
                _next.Add(new StampedCommand(World.Tick, new Command(Me.Seat, ++_sequence, 0, verb, target, aim.X, aim.Y)));
                return this;
            }

            /// <summary>On this tick, by the real rules of hits.</summary>
            public Match Hit(int tick, int source, int damage, HitPush? push = null)
            {
                _units.At(tick, t => t.Hits.Add(new PendingHit(World.TakeCastId(), source, Me.EntityId, damage, toSource: new Vec2(1, 0), push: push)));
                return this;
            }

            /// <summary>Works out every tick before this one.</summary>
            public Match Until(int tick)
            {
                while (World.Tick < tick)
                {
                    Ticks.Add(_simulation.Step(_next.ToArray()));
                    _next.Clear();
                }
                return this;
            }

            public Match Recall() => Until(Began).Send(Verb.Recall);
        }

        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public void Five_seconds_and_home(bool isRed)
        {
            var match = new Match(isRed).Until(Began - 20).Send(Verb.Move, aim: Spot + new Vec2(20_000, 0)).Until(Began);
            Assert.NotNull(match.Me.MoveGoal);
            match.Send(Verb.Recall).Until(Began + 1);
            Vec2 stands = match.Me.Position;
            Assert.Equal((Began, OrderKind.None, null), (match.Me.RecallStartTick, match.Me.Order, match.Me.MoveGoal));
            // Pressed again and again it goes on as if nobody had.
            for (int tick = Began + 10; tick < Home; tick += 10) match.Until(tick).Send(Verb.Recall);
            match.Until(Home);
            Assert.Equal((stands, Began), (match.Me.Position, match.Me.RecallStartTick));

            // Home before anyone acts, so an order on that very tick is obeyed from there.
            match.Send(Verb.Move, aim: new Vec2(-60_000, 0)).Until(Home + 1);
            Assert.InRange((match.Me.Position - match.Fountain).Length, 100, 200);
            Assert.Null(match.Me.RecallStartTick);
            Assert.Equal(new[] { (Began, Home) }, match.Told(MatchEventKind.RecallStarted));
            Assert.Equal(new[] { (Home, 1) }, match.Told(MatchEventKind.RecallEnded));
            Assert.Equal(stands, match.Ticks[^1].Announcements.Single(a => a.Kind == MatchEventKind.RecallEnded).Place);
            Assert.Empty(match.Refused);
            // No cooldown.
            match.Until(Home + 10).Send(Verb.Recall).Until(Home + 11);
            Assert.Equal(Home + 10, match.Me.RecallStartTick);
        }

        private static readonly Dictionary<string, Action<Match, int>> Ends = new()
        {
            ["move"] = (m, t) => m.Until(t).Send(Verb.Move, aim: Spot + new Vec2(0, 5_000)),
            ["attack"] = (m, t) => m.Until(t).Send(Verb.AttackTarget, m.Foe.EntityId),
            ["stop"] = (m, t) => m.Until(t).Send(Verb.Stop),
            ["hold"] = (m, t) => m.Until(t).Send(Verb.Hold),
            ["Q"] = (m, t) => m.Until(t).Send(Verb.CastQ),
            ["guard"] = (m, t) => m.Until(t).Send(Verb.CastW),
            ["dash"] = (m, t) => m.Until(t).Send(Verb.CastE),
            ["R"] = (m, t) => m.Until(t).Send(Verb.CastR),
            ["a hero's hit"] = (m, t) => m.Hit(t, m.Foe.EntityId, 1),
            ["a minion's hit"] = (m, t) => m.Hit(t, 101, 26),
            ["a gate's shot"] = (m, t) => m.Hit(t, m.Foe.EntityId == 4 ? 15 : 12, 145),
            ["a camp's bite"] = (m, t) => m.Hit(t, 21, 16),
            ["a hit on the shield"] = (m, t) =>
            {
                m.Until(t).Me.Shields = new[] { new Shield(500, t + 100) };
                m.Hit(t, m.Foe.EntityId, 50);
            },
            ["a stun from anywhere"] = (m, t) => m.Until(t).Me.Statuses = new[] { new Status(StatusKind.Stun, 4, 0, t + 10) },
            ["a root from anywhere"] = (m, t) => m.Until(t).Me.Statuses = new[] { new Status(StatusKind.Root, 4, 0, t + 10) },
            ["a push"] = (m, t) => m.Hit(t, m.Foe.EntityId, 1, push: new HitPush(Direction.From(new Vec2(0, 1)), 300)),
            ["death"] = (m, t) => m.Hit(t, m.Foe.EntityId, 100_000),
        };

        public static IEnumerable<object[]> AllEnds => Ends.Keys.Select(name => new object[] { name });

        /// <summary>Early, in the middle, and on the last tick that still counts. For both teams.</summary>
        [Theory]
        [MemberData(nameof(AllEnds))]
        public void Every_way_to_end_it(string how)
        {
            foreach (bool isRed in new[] { false, true })
                foreach (int at in new[] { Began + 1, Began + 77, Home - 1 })
                {
                    var match = new Match(isRed);
                    match.Foe.Position = match.Turned(Spot + new Vec2(6_000, 0));
                    match.Recall().Until(Began + 1);
                    Ends[how](match, at);
                    match.Until(at);
                    Assert.Equal(Began, match.Me.RecallStartTick);
                    match.Until(at + 1);
                    Assert.Null(match.Me.RecallStartTick);
                    match.Until(Home + 20);
                    Assert.True((match.Me.Position - match.Fountain).Length > 20_000, $"{how} at {at}: {match.Me.Position}");
                    Assert.Equal(new[] { (at, 0) }, match.Told(MatchEventKind.RecallEnded));
                    Assert.Single(match.Told(MatchEventKind.RecallStarted));
                }
        }

        private static readonly Dictionary<string, Action<Match, int>> Harmless = new()
        {
            ["a click off the map"] = (m, t) => m.Until(t).Send(Verb.Move, aim: new Vec2(72_001, 0)),
            ["an attack on nobody"] = (m, t) => m.Until(t).Send(Verb.AttackTarget, 999),
            ["an ability that is not ready"] = (m, t) =>
            {
                m.Until(t).Me.Abilities[3] = new AbilityState(0, t + 900, 0);
                m.Send(Verb.CastR);
            },
            ["a hit that a guard takes"] = (m, t) =>
            {
                m.Until(t).Me.Guard = new GuardWindow(t + 5, Direction.From(new Vec2(1, 0)));
                m.Hit(t, m.Foe.EntityId, 100);
            },
            ["a friend who walks into him"] = (m, t) => m.Until(t).Friend.Position = m.Me.Position + new Vec2(100, 0),
        };

        [Fact]
        public void What_does_not_end_it()
        {
            foreach (var (name, play) in Harmless)
            {
                var match = new Match().Recall();
                play(match, Began + 50);
                match.Until(Home + 1);
                Assert.True(match.Me.Position == match.Fountain, name);
                Assert.Equal(new[] { (Home, 1) }, match.Told(MatchEventKind.RecallEnded));
            }
            // A hit on the tick he is home finds him there. It is a hit like any other, and no recall is left to end.
            var late = new Match().Recall().Hit(Home, 4, 10).Until(Began + 60);
            late.Me.Facing = Direction.From(new Vec2(-1, 3));
            late.Until(Home + 1);
            Assert.Equal(Direction.From(new Vec2(1, 0)), late.Me.Facing); // toward the middle, as after a return to life
            Assert.Equal((late.Fountain, 1_190), (late.Me.Position, late.Me.Hp));
            Assert.Equal(new[] { (Home, 1) }, late.Told(MatchEventKind.RecallEnded));
        }

        /// <summary>The newest press counts (ruling R121): a button that waits is taken away by a recall after it, and not by one before it.</summary>
        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public void A_button_that_waits(bool isPressedAfter)
        {
            var match = new Match().Until(Began);
            match.Me.Abilities[(int)AbilitySlot.E] = new AbilityState(1, 0, Began + 3);
            if (!isPressedAfter) match.Send(Verb.CastE, aim: new Vec2(1_000, 0));
            match.Send(Verb.Recall);
            if (isPressedAfter) match.Send(Verb.CastE, aim: new Vec2(1_000, 0));
            match.Until(Began + 3);
            Assert.Equal(Began, match.Me.RecallStartTick);
            match.Until(Began + 5);
            Assert.Equal(isPressedAfter ? (int?)null : Began, match.Me.RecallStartTick);
            Assert.Equal(isPressedAfter, match.Me.Cast.HasValue);
        }

        [Fact]
        public void When_it_cannot_begin()
        {
            foreach (var kind in new[] { StatusKind.Stun, StatusKind.Root })
            {
                var held = new Match().Until(Began);
                held.Me.Statuses = new[] { new Status(kind, 4, 0, Began + 5) };
                held.Send(Verb.Recall).Until(Began + 10);
                Assert.Null(held.Me.RecallStartTick);
                Assert.Equal(new[] { CastRefusalReason.Disabled }, held.Refused);
            }

            // In the middle of a cast, and on the same tick after one that has no recovery. What the hero was doing goes on.
            foreach (var verb in new[] { Verb.CastQ, Verb.CastW })
            {
                Vec2 goal = Spot + new Vec2(15_000, 0);
                var busy = new Match().Until(Began).Send(Verb.Move, aim: goal).Send(verb).Send(Verb.Recall).Until(Began + 1);
                Assert.Equal((null, OrderKind.Move, goal), (busy.Me.RecallStartTick, busy.Me.Order, busy.Me.MoveGoal));
                Assert.Equal(new[] { CastRefusalReason.Busy }, busy.Refused);
            }

            // The dead do not, and nobody tells them.
            var dead = new Match().Until(Began);
            dead.Me.Hp = 0;
            dead.Send(Verb.Recall).Until(Home + 1);
            Assert.Null(dead.Me.RecallStartTick);
            Assert.Empty(dead.Told(MatchEventKind.RecallStarted));

            // A duel has no fountain.
            var duel = new Match(hasField: false).Recall().Until(Began + 1);
            Assert.Null(duel.Me.RecallStartTick);
            Assert.Equal(RejectReason.UnknownVerb, duel.Ticks[^1].Rejections.Single().Reason);
        }

        /// <summary>A recall that is refused leaves everything as it was: the cast that waits, and the enemy who was lost from sight.</summary>
        [Fact]
        public void A_refused_one_changes_nothing()
        {
            // The dash waits for the end of Q.
            var match = new Match().Until(Began).Send(Verb.CastQ);
            int free = Began + JinwooKit.Practice.Q!.ControlTick;
            match.Until(free - 3).Send(Verb.CastE).Until(free - 2);
            Assert.Equal(AbilitySlot.E, match.Me.BufferedCast?.Slot);
            match.Send(Verb.Recall).Until(free + 1);
            Assert.Equal(new[] { CastRefusalReason.Busy }, match.Refused);
            Assert.Equal(2, match.Ticks.SelectMany(t => t.Events).Count(e => e.Kind == SimEventKind.CastStarted));

            // He walks after someone who is out of sight, and goes on with the attack when he sees him again.
            match = new Match();
            match.Foe.Position = Spot + new Vec2(9_000, 0);
            match.Until(Began - 5).Send(Verb.AttackTarget, 4).Until(Began - 2);
            match.Foe.Position = new Vec2(60_000, 0);
            match.Until(Began);
            Assert.Equal(4, match.Me.LostTargetId);
            match.Me.Statuses = new[] { new Status(StatusKind.Root, 5, 0, Began + 3) };
            match.Send(Verb.Recall).Until(Began + 1);
            Assert.Equal(new[] { CastRefusalReason.Disabled }, match.Refused);
            match.Foe.Position = Spot + new Vec2(9_000, 0);
            match.Until(Began + 3);
            Assert.Equal((OrderKind.Attack, 4), (match.Me.Order, match.Me.OrderTargetId));
        }

        /// <summary>After a perfect block Braum may start anything at once (ruling R72), so also this. It ends his brace. Before the block it is refused.</summary>
        [Fact]
        public void After_a_perfect_block()
        {
            foreach (bool blocks in new[] { false, true })
            {
                var match = new Match(hero: BraumKit.Hero).Until(Began - 8).Send(Verb.CastW, aim: new Vec2(1_000, 0));
                if (blocks) match.Hit(Began - 5, 4, 100);
                match.Until(Began);
                Assert.NotNull(match.Me.Cast);
                Assert.Equal(blocks ? 1 : 0, match.Ticks.SelectMany(t => t.Events).Count(e => e.Kind == SimEventKind.Blocked));
                match.Send(Verb.Recall).Until(Began + 1);
                if (!blocks)
                {
                    Assert.Equal(new[] { CastRefusalReason.Busy }, match.Refused);
                    continue;
                }
                Assert.Equal((Began, null), (match.Me.RecallStartTick, match.Me.Cast));
                Assert.Equal(match.Fountain, match.Until(Home + 1).Me.Position);
            }
        }

        /// <summary>The recall takes a held block down and begins on that same tick (ruling R120). What waited behind the arms is forgotten.</summary>
        [Fact]
        public void Behind_his_arms()
        {
            foreach (bool dashWaits in new[] { false, true })
            {
                var match = new Match().Until(Began - 8);
                if (dashWaits) match.Send(Verb.CastE, aim: new Vec2(0, 1_000)); // the next one may come on Began + 1
                match.Until(Began - 1).Send(Verb.CastW, aim: new Vec2(1_000, 0));
                if (dashWaits) match.Until(Began).Send(Verb.CastE, aim: new Vec2(0, 1_000));
                match.Until(Began);
                Assert.True(match.Me.IsBlocking);
                match.Send(Verb.Recall).Until(Began + 1);
                Assert.Empty(match.Refused);
                Assert.Equal((Began, null, null), (match.Me.RecallStartTick, match.Me.Cast, match.Me.Guard));
                Assert.Single(match.Ticks[^1].Events, e => e.Kind == SimEventKind.CastCancelled && e.Amount == (int)AbilitySlot.W);
                Assert.Equal(match.Fountain, match.Until(Home + 1).Me.Position);
            }
        }

        /// <summary>In a fight it begins like anywhere else, and the first hit ends it. A swing that has begun is over.</summary>
        [Fact]
        public void In_a_fight()
        {
            var match = new Match();
            match.Foe.Position = Spot + new Vec2(1_500, 0);
            match.Until(Began - 3).Send(Verb.AttackTarget, 4).Until(Began);
            Assert.NotNull(match.Me.Windup);
            match.Send(Verb.Recall).Hit(Began, 4, 10).Until(Began + 1);
            Assert.Null(match.Me.Windup);
            Assert.Null(match.Me.RecallStartTick);
            Assert.Equal((OrderKind.None, 1), (match.Me.Order, match.Ticks[^1].Events.Count(e => e.Kind == SimEventKind.AttackCancelled)));
            Assert.Equal(new[] { (Began, 0) }, match.Told(MatchEventKind.RecallEnded));
            Assert.Equal(1_200, match.Foe.Hp);
        }

        /// <summary>A dash that waits for its moment, and an enemy who was lost from sight: neither may bring the hero out of it.</summary>
        [Fact]
        public void What_waited_before_is_forgotten()
        {
            var match = new Match().Until(Began - 1);
            match.Me.Abilities[(int)AbilitySlot.E] = new AbilityState(1, 0, Began + 2);
            match.Send(Verb.CastE).Until(Began);
            Assert.NotNull(match.Me.BufferedCast);
            match.Send(Verb.Recall).Until(Home + 1);
            Assert.Equal(match.Fountain, match.Me.Position);

            match = new Match();
            match.Foe.Position = Spot + new Vec2(8_000, 0);
            match.Until(Began - 5).Send(Verb.AttackTarget, 4).Until(Began - 2);
            match.Foe.Position = new Vec2(60_000, 0);
            match.Until(Began);
            Assert.Equal(4, match.Me.LostTargetId);
            // He is back in sight on the very tick of the press.
            match.Foe.Position = Spot + new Vec2(8_000, 0);
            match.Send(Verb.Recall).Until(Began + 1);
            Assert.Equal((OrderKind.None, Began), (match.Me.Order, match.Me.RecallStartTick));
            Assert.Equal(match.Fountain, match.Until(Home + 1).Me.Position);
            Assert.Equal(new[] { (Home, 1) }, match.Told(MatchEventKind.RecallEnded));
        }

        /// <summary>The last of several orders on one tick counts, as always.</summary>
        [Fact]
        public void Orders_of_one_tick()
        {
            var match = new Match().Until(Began).Send(Verb.Move, aim: default).Send(Verb.Recall).Until(Began + 1);
            Assert.Equal((Began, OrderKind.None), (match.Me.RecallStartTick, match.Me.Order));
            match = new Match().Until(Began).Send(Verb.Recall).Send(Verb.Move, aim: default).Until(Began + 1);
            Assert.Equal((null, OrderKind.Move), (match.Me.RecallStartTick, match.Me.Order));
            // Ended and begun again on the same tick: five new seconds.
            match = new Match().Recall().Until(Began + 60).Send(Verb.Stop).Send(Verb.Recall).Until(Home + 59);
            Assert.Equal(Began + 60, match.Me.RecallStartTick);
            Assert.Equal(match.Fountain, match.Until(Home + 61).Me.Position);
        }

        private static ulong ChecksumOf(WorldState world)
        {
            var hasher = new StateHasher();
            world.WriteTo(hasher);
            return hasher.Checksum;
        }

        /// <summary>A copy goes on the same way, a replay leads to the same end, and east is the mirror of west.</summary>
        [Fact]
        public void Saved_and_fair()
        {
            var map = new NamedMap("recall", TestField.Map);
            var world = new WorldState(7, Enumerable.Repeat(JinwooKit.Practice, 6).ToArray());
            var recorder = new ReplayRecorder(new Simulation(world, map.Map), RulesVersion.Current, map: map);
            var random = new RandomStream(80, "recall");
            var sequences = new int[6];
            WorldState? copy = null;
            Simulation? other = null;
            int home = 0, ended = 0;
            for (int tick = 0; tick < 2_500; tick++)
            {
                var orders = new List<StampedCommand>();
                for (int seat = 0; seat < 3; seat++)
                {
                    if (random.Next(110) != 0) continue;
                    bool recalls = random.Next(3) > 0;
                    Vec2 aim = new(-60_000 + random.Next(30_000), random.Next(20_000) - 10_000);
                    foreach (int side in new[] { 0, 3 })
                        orders.Add(new StampedCommand(tick, new Command(seat + side, ++sequences[seat + side], 0, recalls ? Verb.Recall : Verb.Move, 0, side == 0 ? aim.X : -aim.X, aim.Y)));
                }
                var done = recorder.Step(orders);
                home += done.Announcements.Count(a => a.Kind == MatchEventKind.RecallEnded && a.Amount == 1);
                ended += done.Announcements.Count(a => a.Kind == MatchEventKind.RecallEnded && a.Amount == 0);
                for (int seat = 0; seat < 3; seat++)
                {
                    HeroState west = world.Heroes[seat], east = world.Heroes[seat + 3];
                    Assert.Equal((west.Position.X, west.Position.Y, west.RecallStartTick), (-east.Position.X, east.Position.Y, east.RecallStartTick));
                }
                if (other != null)
                {
                    other.Step(orders);
                    Assert.Equal(ChecksumOf(world), ChecksumOf(copy!));
                }
                else if (tick > 500 && world.Heroes[0].RecallStartTick < world.Tick - 60) other = new Simulation(copy = world.Clone(), map.Map);
            }
            Assert.True(home > 6 && ended > 6 && other != null, $"{home} {ended}");
            Assert.Equal(ReplayReadStatus.Ok, MatchReplay.TryRead(recorder.ToReplay().ToBytes(), out var replay, out _));
            var verdict = ReplayVerifier.Verify(replay!, RulesVersion.Current, map);
            Assert.True(verdict.Outcome == ReplayOutcome.Match, verdict.Message);
        }
    }
}
