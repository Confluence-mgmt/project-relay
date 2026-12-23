using Relay.Sim;
using Relay.Sim.Tests.World;

namespace Relay.Sim.Tests.Smith
{
    /// <summary>
    /// A match on the real loop with the real Smith, hits, casts and shots. Waves only when a test asks for them. Everyone waits at home until a test puts
    /// him somewhere. The clock can start late, or every test would play two and a half minutes first.
    /// </summary>
    internal sealed class SmithMatch
    {
        private readonly Simulation _simulation;
        private readonly Script _script = new();
        private readonly OpenDoor _door = new();
        private readonly List<StampedCommand> _next = new();
        private readonly bool _waves;
        private int _sequence;

        /// <param name="tick">The first one to play. Only the clock is there already, nothing has happened.</param>
        public SmithMatch(int tick, HeroDef? hero = null, bool waves = false)
            : this(tick, Enumerable.Repeat(hero ?? TestWorlds.JinwooWithAbilities(), 6).ToArray(), waves) { }

        public SmithMatch(int tick, HeroDef[] heroes, bool waves = false) : this(new WorldState(7, heroes), waves) => World.Tick = tick;

        private SmithMatch(WorldState world, bool waves)
        {
            var idle = new IdleStages();
            var stages = new StageSet
            {
                Intake = _door, Lanes = waves ? new OnlySpawns() : idle, Camps = _script, Economy = idle, Ending = idle,
            };
            _simulation = new Simulation(world, stages, field: TestField.Crossroads);
            _waves = waves;
        }

        /// <summary>Another match that goes on from here, with stages of its own.</summary>
        public SmithMatch Copy() => new(World.Clone(), _waves) { _sequence = _sequence };

        public WorldState World => _simulation.World;
        public SmithState Smith => World.SmithMemory;
        public List<TickData> Ticks { get; } = new();
        public IEnumerable<SmithEvent> Told => Ticks.SelectMany(t => t.SmithEvents);
        public IEnumerable<SimEvent> Events => Ticks.SelectMany(t => t.Events);
        public HeroState this[int id] => World.Heroes[id - 1];

        public (int Tick, SmithEventKind Kind)[] Kinds => Ticks.SelectMany(t => t.SmithEvents.Select(e => (TickOf(t), e.Kind))).ToArray();

        private readonly Dictionary<TickData, int> _tickOf = new();
        private int TickOf(TickData tick) => _tickOf[tick];

        public SmithMatch Put(int id, int x, int y)
        {
            this[id].Position = new Vec2(x, y);
            this[id].MoveGoal = null;
            return this;
        }

        public SmithMatch Send(int id, SmithOrderKind kind)
        {
            _door.Orders.Add(new SmithOrder(id - 1, ++_sequence, kind));
            return this;
        }

        public SmithMatch Send(int id, Verb verb, int target = EntityIds.None, int x = 0, int y = 0)
        {
            _next.Add(new StampedCommand(World.Tick, new Command(id - 1, ++_sequence, 0, verb, target, x, y)));
            return this;
        }

        /// <summary>On this tick, by the real rules of hits.</summary>
        public SmithMatch Hit(int tick, int source, int target, int damage, HitPush? push = null)
        {
            _script.Lines.Add((tick, t => t.Hits.Add(new PendingHit(World.TakeCastId(), source, target, damage, toSource: new Vec2(1, 0), push: push))));
            return this;
        }

        public SmithMatch Step()
        {
            int now = World.Tick;
            var tick = _simulation.Step(_next.ToArray());
            _next.Clear();
            Ticks.Add(tick);
            _tickOf[tick] = now;
            return this;
        }

        /// <summary>Works out every tick before this one.</summary>
        public SmithMatch Until(int tick)
        {
            while (World.Tick < tick) Step();
            return this;
        }

        /// <summary>
        /// A Smith who kneels since the tick before this match begins, two blocks by hero 1. The return is long gone.
        /// </summary>
        public static SmithMatch Kneeling(int spawn = 4_500, bool waves = false, HeroDef? hero = null)
        {
            var run = new SmithRun(spawn);
            var blocker = new SmithHero(1, Team.Blue, new Vec2(0, 5_000), true);
            var north = Direction.From(new Vec2(0, 1));
            run.Until(spawn + 155, blocker).Step((1, blocker.Place, north), blocker).Until(spawn + 395, blocker).Step((1, blocker.Place, north), blocker).Until(spawn + 420);
            var match = new SmithMatch(run.Tick, hero, waves);
            match.World.SmithMemory = run.State;
            Assert.True(match.Smith.IsKneeling);
            return match;
        }

        /// <summary>The real waves, but the minions stand where they came, because units cannot begin in the middle of a match.</summary>
        private sealed class OnlySpawns : ILaneStage
        {
            private readonly LaneStage _real = new();
            public void SpawnWaves(WorldState world, TickData tick) => _real.SpawnWaves(world, tick);
            public void Act(WorldState world, TickData tick) { }
            public void AfterHits(WorldState world, TickData tick) { }
        }

        /// <summary>In place of the camps: hits that a test asks for.</summary>
        private sealed class Script : ICampStage
        {
            public List<(int Tick, Action<TickData> Do)> Lines { get; } = new();

            public void Act(WorldState world, TickData tick)
            {
                foreach (var (when, action) in Lines)
                    if (when == world.Tick) action(tick);
            }

            public void AfterHits(WorldState world, TickData tick) { }
        }

        /// <summary>
        /// The real intake, and the orders for the Smith, which the wire does not have yet.
        /// </summary>
        private sealed class OpenDoor : ICommandIntake
        {
            private readonly CommandIntake _real = new();
            public List<SmithOrder> Orders { get; } = new();

            public void Accept(WorldState world, IReadOnlyList<StampedCommand> arrived, TickData tick)
            {
                tick.SmithOrders.AddRange(Orders);
                Orders.Clear();
                _real.Accept(world, arrived, tick);
            }
        }
    }
}
