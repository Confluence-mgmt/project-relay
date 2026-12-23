using Relay.Sim.Tests.World;

namespace Relay.Sim.Tests.Movement
{
    /// <summary>Crossroads as a <see cref="MatchMap"/>. A grid takes most of a second to make, so all tests share these.</summary>
    internal static class RealMap
    {
        public static SightMap Sight { get; } = new SightMap(
            new[] { Around(-21_000, 6_000, 8_000), Around(-21_000, -6_000, 8_000), Around(21_000, 6_000, 8_000), Around(21_000, -6_000, 8_000) },
            new[] { Around(-15_000, 19_000, 6_000), Around(-15_000, -19_000, 6_000), Around(15_000, 19_000, 6_000), Around(15_000, -19_000, 6_000) });

        private static readonly Lazy<NavGrid> LazyGrid = new Lazy<NavGrid>(Grids.MapSized);
        private static readonly Lazy<MatchMap> LazyMap = new Lazy<MatchMap>(() => new MatchMap(Sight, new[] { Grid }));

        /// <summary>For heroes, with all gates standing.</summary>
        public static NavGrid Grid => LazyGrid.Value;

        public static MatchMap Map => LazyMap.Value;

        private static MapRect Around(int x, int y, int width) =>
            new MapRect(new Vec2(x - width / 2, y - 1_500), new Vec2(x + width / 2, y + 1_500));
    }

    /// <summary>A match on a map in which the test gives the orders. Checks after every tick that everyone stands where a body fits.</summary>
    internal sealed class MapMatch
    {
        private readonly NavGrid _grid;
        private readonly Simulation _simulation;
        private readonly List<StampedCommand> _next = new List<StampedCommand>();
        private int _sequence;

        /// <param name="map">The real one unless told otherwise.</param>
        /// <param name="grid">Of that map.</param>
        /// <param name="world">Everyone at the start unless told otherwise.</param>
        public MapMatch(MatchMap? map = null, NavGrid? grid = null, WorldState? world = null)
        {
            _grid = grid ?? RealMap.Grid;
            _simulation = new Simulation(world ?? TestWorlds.New(), map ?? RealMap.Map);
        }

        /// <summary>
        /// A match in a room of 16 by 12 metres around zero, for a test that needs one certain wall. The heroes begin along its
        /// north side.
        /// </summary>
        /// <param name="walls">What is solid, by the middle of each square. More than one: what is left after each set of gates fell.</param>
        public static MapMatch InRoom(params Func<Vec2, bool>[] walls)
        {
            const int width = 64, height = 48;
            var grids = walls.Select(isSolid =>
            {
                var ground = new bool[width * height];
                for (int cell = 0; cell < ground.Length; cell++)
                    ground[cell] = !isSolid(new Vec2(cell % width * 250 - 7_875, cell / width * 250 - 5_875));
                return new NavGrid(new Vec2(-8_000, -6_000), width, height, ground, Grids.HeroRadius);
            }).ToArray();
            var world = TestWorlds.New();
            foreach (var hero in world.Heroes) hero.Position = new Vec2(-7_000 + 1_200 * hero.Seat, 5_200);
            return new MapMatch(new MatchMap(RealMap.Sight, grids), grids[^1], world);
        }

        public WorldState World => _simulation.World;
        public HeroState this[int seat] => World.Heroes[seat];
        public List<SimEvent> Events { get; } = new List<SimEvent>();

        public MapMatch Place(int seat, int x, int y)
        {
            Assert.True(_grid.Fits(new Vec2(x, y)), $"No room at {x}, {y}");
            this[seat].Position = new Vec2(x, y);
            return this;
        }

        public MapMatch Order(int seat, Verb verb, int x = 0, int y = 0, int target = EntityIds.None)
        {
            _next.Add(new StampedCommand(World.Tick, new Command(seat, ++_sequence, 0, verb, target, x, y)));
            return this;
        }

        public MapMatch Move(int seat, Vec2 to) => Order(seat, Verb.Move, to.X, to.Y);

        public TickData Step()
        {
            var tick = _simulation.Step(_next.ToArray());
            _next.Clear();
            Events.AddRange(tick.Events);
            foreach (var hero in World.Heroes)
                if (!_grid.Fits(hero.Position)) Assert.Fail($"Tick {World.Tick - 1}: seat {hero.Seat} is in a wall at {hero.Position}");
            return tick;
        }

        public MapMatch Steps(int count)
        {
            for (int i = 0; i < count; i++) Step();
            return this;
        }
    }
}
