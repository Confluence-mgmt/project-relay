using Relay.Sim;
using Relay.Sim.Tests.World;

namespace Relay.Sim.Tests.Lanes
{
    /// <summary>
    /// A match on the real loop with the real lane stage. Camps, gold and the end stay out, so that only the lanes can break these tests.
    /// After every tick it checks what must always hold for minions.
    /// </summary>
    internal sealed class LaneMatch
    {
        public const int Forever = 1_000_000;

        private readonly Simulation _simulation;
        private readonly MatchMap? _map;
        private readonly List<StampedCommand> _next = new();
        private int _sequence;

        /// <param name="waves">Without them only those walk that a test puts in.</param>
        /// <param name="onlyWavesOf">The minions of the other team are gone as soon as they spawn.</param>
        /// <param name="openGround">No walls and no brush.</param>
        public LaneMatch(bool waves = true, MatchMap? map = null, bool openGround = false, Team? onlyWavesOf = null)
        {
            _map = openGround ? null : map ?? TestField.Map;
            var idle = new IdleStages();
            ILaneStage lanes = waves && onlyWavesOf == null ? new LaneStage() : new SomeWaves(waves ? onlyWavesOf : null);
            _simulation = new Simulation(TestWorlds.New(), new StageSet { Lanes = lanes, Camps = idle, Economy = idle, Ending = idle }, _map, TestField.Crossroads);
        }

        public WorldState World => _simulation.World;
        public List<SimEvent> Events { get; } = new();
        public List<MatchEvent> Announcements { get; } = new();
        public int DeepestOverlap { get; private set; }

        public LaneMatch Hero(int seat, int x, int y, bool immune = true)
        {
            World.Heroes[seat].Position = new Vec2(x, y);
            if (immune) World.Heroes[seat].ImmuneEndTick = Forever;
            return this;
        }

        public int Minion(Team team, int x, int y, UnitKind kind = UnitKind.MeleeMinion, SmithLane lane = SmithLane.Upper) =>
            World.SpawnMinion(kind, team, lane, new Vec2(x, y), Direction.From(new Vec2(1, 0)));

        public Vec2 PlaceOf(int id) => World.TryFind(id, out var unit) ? unit.Place : throw new InvalidOperationException($"{id} is gone.");

        /// <summary>The Damage events of units carry the cast id of the attack that caused them, and so do cancelled and missed ones.</summary>
        public void AssertCastIds()
        {
            var started = Events.Where(e => e.Kind == SimEventKind.AttackStarted).ToDictionary(e => e.CastId, e => (e.SourceId, e.TargetId));
            Assert.DoesNotContain(0, started.Keys);
            foreach (var e in Events.Where(e => !EntityIds.IsHero(e.SourceId) && e.Kind is SimEventKind.Damage or SimEventKind.AttackCancelled or SimEventKind.Miss))
                Assert.Equal((e.SourceId, e.TargetId), started[e.CastId]);
        }

        public LaneMatch Send(int seat, Verb verb, int target = EntityIds.None, int x = 0, int y = 0)
        {
            _next.Add(new StampedCommand(World.Tick, new Command(seat, ++_sequence, 0, verb, target, x, y)));
            return this;
        }

        public TickData Step()
        {
            var tick = _simulation.Step(_next.ToArray());
            _next.Clear();
            Events.AddRange(tick.Events);
            Announcements.AddRange(tick.Announcements);
            Check();
            return tick;
        }

        public LaneMatch Until(int tick)
        {
            while (World.Tick < tick) Step();
            return this;
        }

        /// <summary>The same without the checks and the lists, for the clock and for very many ticks.</summary>
        public void StepOnly()
        {
            if (_next.Count == 0)
            {
                _simulation.Step(Array.Empty<StampedCommand>());
                return;
            }
            _simulation.Step(_next.ToArray());
            _next.Clear();
        }

        private void Check()
        {
            var minions = World.Minions;
            for (int i = 0; i < minions.Length; i++)
            {
                var me = minions[i];
                if (!IsAllowed(me.Place, me.Lane)) Assert.Fail($"Tick {World.Tick - 1}: {me.Id} is in the jungle at {me.Place}");
                if (_map != null && !_map.GridOf(350, World.FallenGates).Fits(me.Place)) Assert.Fail($"Tick {World.Tick - 1}: {me.Id} is in a wall at {me.Place}");
                // One step of 133 mm and a push of 300.
                if ((me.Place - me.StartPlace).Length > 434) Assert.Fail($"Tick {World.Tick - 1}: {me.Id} jumped from {me.StartPlace} to {me.Place}");
                for (int j = i + 1; j < minions.Length; j++)
                    DeepestOverlap = Math.Max(DeepestOverlap, 700 - (int)(me.Place - minions[j].Place).Length);
            }
        }

        /// <summary>On its own road of 8 m, or within 11 m of a core. Worked out apart from the game's own sums, with 2 mm for rounding.</summary>
        private static bool IsAllowed(Vec2 place, SmithLane lane)
        {
            double x = Math.Abs(place.X), y = lane == SmithLane.Upper ? place.Y : -place.Y;
            double Far(double ax, double ay, double bx, double by)
            {
                double t = Math.Clamp(((x - ax) * (bx - ax) + (y - ay) * (by - ay)) / ((bx - ax) * (bx - ax) + (by - ay) * (by - ay)), 0, 1);
                return Math.Sqrt(Math.Pow(x - ax - t * (bx - ax), 2) + Math.Pow(y - ay - t * (by - ay), 2));
            }
            return Far(0, 26_000, 46_000, 26_000) <= 4_002 || Far(46_000, 26_000, 62_000, 0) <= 4_002 || Math.Sqrt((x - 62_000) * (x - 62_000) + y * y) <= 11_002;
        }

        private sealed class SomeWaves : ILaneStage
        {
            private readonly LaneStage _lanes = new();
            private readonly Team? _only;
            public SomeWaves(Team? only) => _only = only;

            public void SpawnWaves(WorldState world, TickData tick)
            {
                if (_only == null) return;
                _lanes.SpawnWaves(world, tick);
                typeof(WorldState).GetProperty(nameof(WorldState.Minions))!.SetValue(world, world.Minions.Where(m => m.Team == _only).ToArray());
            }

            public void Act(WorldState world, TickData tick) => _lanes.Act(world, tick);
            public void AfterHits(WorldState world, TickData tick) => _lanes.AfterHits(world, tick);
        }
    }
}
