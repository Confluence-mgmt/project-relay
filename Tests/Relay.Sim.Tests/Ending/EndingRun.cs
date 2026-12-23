using Relay.Sim;
using Relay.Sim.Tests.World;

namespace Relay.Sim.Tests.Ending
{
    /// <summary>
    /// A match on the real loop with the real end. Units stand still and nobody shoots, so everything that happens comes from the test.
    /// It is played for one side or for the other: teams, seats, structures and places a test names are those of the first side, and
    /// what it reads is turned back. So the same test must read the same thing twice (<see cref="BothWays"/>).
    /// </summary>
    internal sealed class EndingRun : IEconomyStage
    {
        private const int PreparedTick = 26_800;

        // The units have to live through every tick, but nothing else has to happen before the last minutes.
        private static readonly Lazy<WorldState> Prepared = new Lazy<WorldState>(() =>
        {
            var world = Start();
            var units = new StandingUnits();
            var tick = new TickData();
            for (; world.Tick < PreparedTick; world.Tick++)
            {
                ((ILaneStage)units).Act(world, tick);
                ((ICampStage)units).Act(world, tick);
            }
            return world;
        });

        private readonly bool _isSwapped;
        private readonly StandingUnits _units = new StandingUnits();
        private readonly Simulation _simulation;
        private readonly List<StampedCommand> _next = new List<StampedCommand>();
        private int _sequence;

        private EndingRun(bool isSwapped, bool isLate)
        {
            _isSwapped = isSwapped;
            var world = isLate ? Prepared.Value.Clone() : Start();
            _simulation = new Simulation(world, new StageSet { Lanes = _units, Camps = _units, Economy = this }, field: TestField.Crossroads);
        }

        /// <summary>Continues from this moment, as the server does when it loads a copy.</summary>
        private EndingRun(EndingRun from)
        {
            _isSwapped = from._isSwapped;
            _simulation = new Simulation(from.World.Clone(), new StageSet { Lanes = _units, Camps = _units, Economy = this }, field: TestField.Crossroads);
        }

        public WorldState World => _simulation.World;
        public MatchStatus Status => Turn(World.Status);

        /// <summary>What the ending stage announced: tick, kind, and the status or team it is about.</summary>
        public List<string> Log { get; } = new List<string>();

        /// <summary>Every hit that took HP from a structure.</summary>
        public List<(int Tick, int Structure, int Amount)> Damage { get; } = new List<(int, int, int)>();

        public int AttacksStarted { get; private set; }

        /// <summary>The last tick on which the economy ran.</summary>
        public int LastPayTick { get; private set; } = -1;

        /// <summary>Plays it for both sides, and what each saw must be the same.</summary>
        /// <param name="isLate">From tick 26,800 instead of 0. That is 200 ticks before 15:00.</param>
        public static void BothWays(Action<EndingRun> play, bool isLate = true)
        {
            var runs = new[] { new EndingRun(false, isLate), new EndingRun(true, isLate) };
            foreach (var run in runs) play(run);
            AssertSame(runs[0], runs[1]);
        }

        public static void AssertSame(EndingRun one, EndingRun other)
        {
            Assert.Equal(one.Log, other.Log);
            Assert.Equal(one.Damage, other.Damage);
            Assert.Equal((one.Status, one.World.Tick, one.World.EndingMemory.Ring.Ticks), (other.Status, other.World.Tick, other.World.EndingMemory.Ring.Ticks));
            Assert.Equal(one.RingHolder, other.RingHolder);
        }

        public EndingRun Copy() => new EndingRun(this);

        public Team? RingHolder => World.EndingMemory.Ring.Holder is Team team ? Turn(team) : null;
        public int HpOf(int structure) => World.TryFind(Turn(structure), out var unit) ? unit.Hp : -1;
        public HeroState Hero(int seat) => World.Heroes[TurnSeat(seat)];

        public EndingRun Stand(int seat, int x, int y)
        {
            Hero(seat).Position = Turn(new Vec2(x, y));
            return this;
        }

        /// <summary>Back to where nobody is.</summary>
        public EndingRun Leave(int seat) => Stand(seat, seat < 3 ? -60_000 : 60_000, 8_000 + 2_000 * (seat % 3));

        public EndingRun Send(int seat, Verb verb, int structure = EntityIds.None, int x = 0, int y = 0)
        {
            Vec2 aim = Turn(new Vec2(x, y));
            int target = structure == EntityIds.None ? EntityIds.None : Turn(structure);
            _next.Add(new StampedCommand(World.Tick, new Command(TurnSeat(seat), ++_sequence, 0, verb, target, aim.X, aim.Y)));
            return this;
        }

        /// <summary>On this tick an enemy hero hits it for exactly this many HP. Without a wave next to it only 15% of a hit count.</summary>
        public EndingRun Hurt(int tick, int structure, int amount)
        {
            // So much that this is left behind its armor of that minute.
            int baseDamage = (amount * 100 * (100 + UnitGrowth.GateArmor(tick)) + LaneNumbers.UnescortedBp - 1) / LaneNumbers.UnescortedBp;
            int attacker = structure < TestField.RedCore ? 4 : 1;
            _units.At(tick, t => t.Hits.Add(new PendingHit(World.TakeCastId(), World.Heroes[TurnSeat(attacker)].EntityId, Turn(structure), baseDamage)));
            return this;
        }

        public EndingRun Kill(int tick, int seat)
        {
            _units.At(tick, t => t.Hits.Add(new PendingHit(World.TakeCastId(), Hero((seat + 3) % 6).EntityId, Hero(seat).EntityId, 20_000)));
            return this;
        }

        /// <summary>A real shot that follows, from this far below the middle of the structure, at 1 m a tick.</summary>
        public EndingRun Shoot(int seat, int structure, int distance)
        {
            var owner = Hero(seat);
            Assert.True(World.TryFind(Turn(structure), out var target));
            World.FireFollowingShot(owner.EntityId, owner.Team, World.TakeCastId(), target.Id, 1_000, 30_000, target.Place - new Vec2(0, distance));
            return this;
        }

        /// <summary>Works out every tick before this one. Stops before the first after the end.</summary>
        public EndingRun Until(int tick)
        {
            while (World.Tick < tick && !World.IsOver) Step();
            return this;
        }

        public TickData Step()
        {
            var done = _simulation.Step(_next.ToArray());
            _next.Clear();
            foreach (var e in done.Announcements)
            {
                if (e.Kind == MatchEventKind.OvertimeStarted) Log.Add($"{e.Tick} overtime");
                if (e.Kind == MatchEventKind.RingChanged) Log.Add($"{e.Tick} ring {(e.Team is Team team ? Turn(team).ToString() : "nobody")}");
                if (e.Kind != MatchEventKind.MatchEnded) continue;
                var status = Turn((MatchStatus)e.Amount);
                Assert.Equal(status switch { MatchStatus.BlueWins => Team.Blue, MatchStatus.RedWins => Team.Red, _ => (Team?)null }, e.Team is Team winner ? Turn(winner) : null);
                Log.Add($"{e.Tick} {status}");
            }
            foreach (var e in done.Events)
            {
                if (e.Kind == SimEventKind.AttackStarted) AttacksStarted++;
                if (e.Kind == SimEventKind.Damage && EntityIds.IsStructure(e.TargetId)) Damage.Add((e.Tick, Turn(e.TargetId), e.Amount));
            }
            // Two that fall together are in the order of their ids, and the ids are what is swapped.
            Damage.Sort();
            return done;
        }

        // No gold in here. It only notes when the economy ran, to see when that stops.
        void IEconomyStage.ReturnHeroes(WorldState world, TickData tick) { }
        void IEconomyStage.Trade(WorldState world, TickData tick) { }
        void IEconomyStage.RunFountains(WorldState world, TickData tick) { }
        void IEconomyStage.Settle(WorldState world, TickData tick) => LastPayTick = world.Tick;

        private static WorldState Start()
        {
            var world = new WorldState(7, Enumerable.Range(0, WorldState.SeatCount).Select(_ => TestWorlds.Fighter()).ToArray());
            world.Place(TestField.Crossroads);
            for (int seat = 0; seat < WorldState.SeatCount; seat++)
                world.Heroes[seat].Position = new Vec2(seat < 3 ? -60_000 : 60_000, 8_000 + 2_000 * (seat % 3));
            return world;
        }

        private int TurnSeat(int seat) => _isSwapped ? (seat + 3) % 6 : seat;
        private int Turn(int structure) => !_isSwapped ? structure : structure < TestField.RedCore ? structure + 3 : structure - 3;
        private Team Turn(Team team) => !_isSwapped ? team : team == Team.Blue ? Team.Red : Team.Blue;
        private Vec2 Turn(Vec2 place) => _isSwapped ? new Vec2(-place.X, place.Y) : place;

        private MatchStatus Turn(MatchStatus status) => !_isSwapped ? status : status switch
        {
            MatchStatus.BlueWins => MatchStatus.RedWins,
            MatchStatus.RedWins => MatchStatus.BlueWins,
            _ => status,
        };
    }
}
