using System.Diagnostics;
using Relay.Sim;
using Xunit.Abstractions;

namespace Relay.Content.Tests
{
    /// <summary>The rest of MatchMapTests, which needs no real map, is in Relay.Sim.Tests.</summary>
    public class MatchMapTests
    {
        private const int HeroRadius = 500, MinionRadius = 350;

        // Nobody else in this test project asks for the other states, so these are the real costs.
        private static readonly Lazy<(MatchMap Map, TimeSpan First, TimeSpan All, long Kept)> Made = new(() =>
        {
            long before = GC.GetTotalMemory(true);
            var watch = Stopwatch.StartNew();
            MatchMap map = MatchMaps.Crossroads.Map;
            map.GridOf(HeroRadius, 0);
            TimeSpan first = watch.Elapsed;
            map.MakeAll();
            TimeSpan all = watch.Elapsed;
            return (map, first, all, GC.GetTotalMemory(true) - before);
        });

        private readonly ITestOutputHelper _output;

        public MatchMapTests(ITestOutputHelper output) => _output = output;

        private static Vec2 Flip(Vec2 p) => new Vec2(-p.X, p.Y);

        /// <summary>The same gates, seen by the other team.</summary>
        private static int Swap(int gates) => (gates & 3) << 2 | gates >> 2;

        [Fact]
        public void Every_state_and_body()
        {
            var (map, first, all, kept) = Made.Value;
            _output.WriteLine($"Heroes with all gates standing: {first.TotalMilliseconds:F0} ms. All {map.StateCount} states for 2 bodies: "
                + $"{all.TotalMilliseconds:F0} ms, about {kept / 1e6:F0} MB, once per server."); // other tests run beside this one
            Assert.Equal(16, map.StateCount);

            var random = new Random(16);
            Vec2 Anywhere() => new Vec2(random.Next(-72_000, 72_001), random.Next(-40_000, 40_001));
            List<Vec2> way = new List<Vec2>(), other = new List<Vec2>();
            foreach (int radius in new[] { HeroRadius, MinionRadius })
            {
                for (int fallen = 0; fallen < 16; fallen++)
                {
                    NavGrid grid = map.GridOf(radius, fallen);
                    Assert.Equal(radius, grid.BodyRadiusMm);
                    Assert.True(CrossroadsMap.Ground((FallenGates)fallen).AsSpan().SequenceEqual(Enumerable.Range(0, grid.CellCount).Select(grid.IsGround).ToArray()));
                    foreach (MapGate gate in CrossroadsMap.Gates)
                        Assert.Equal((fallen & (int)gate.Flag) != 0, grid.Fits(gate.Footprint.Center));

                    // Red walks the exact mirror when the other team's gates are down.
                    PathFinder finder = new PathFinder(grid), mirrored = new PathFinder(map.GridOf(radius, Swap(fallen)));
                    for (int i = 0; i < 20; i++)
                    {
                        Vec2 from = Anywhere(), to = Anywhere();
                        Assert.Equal(finder.Find(MapSide.West, from, to, way), mirrored.Find(MapSide.East, Flip(from), Flip(to), other));
                        Assert.Equal(way.Select(Flip), other);
                    }
                }

                // They are made one from the other. The last of the longest chain is what a new one would be.
                // NavGridTests.After_a_change_it_is_like_a_new_grid does this for many small grids.
                PathFinder last = new PathFinder(map.GridOf(radius, 15)), anew = new PathFinder(CrossroadsMap.Grid(radius, FallenGates.All));
                for (int i = 0; i < 300; i++)
                {
                    Vec2 from = Anywhere(), to = Anywhere();
                    Assert.Equal(anew.Find(MapSide.West, from, to, other), last.Find(MapSide.West, from, to, way));
                    Assert.Equal(other, way);
                    Assert.Equal(anew.LastWork, last.LastWork);
                }
            }
        }

        /// <summary>Otherwise every test that counts bytes is red once in a while, also when nothing is made: see the project file.</summary>
        [Fact]
        public void Nothing_collects_beside_a_test() => Assert.Equal(System.Runtime.GCLatencyMode.Batch, System.Runtime.GCSettings.LatencyMode);

        [Fact]
        public void Little_memory_for_each_match()
        {
            MatchMap every = Made.Value.Map, one = new MatchMap(CrossroadsMap.Sight, new[] { every.GridOf(HeroRadius, 0) });
            Use(one, new[] { HeroRadius }); // whatever is only made once in a process does not count
            long little = Use(one, new[] { HeroRadius }), much = Use(every, new[] { HeroRadius, MinionRadius });
            _output.WriteLine($"One match with one state: {little / 1e6:F2} MB. With 16 states and 2 bodies: {much / 1e6:F2} MB.");
            Assert.InRange(much, 1, 2 * little);

            // Everything that a match and its searches allocate, in every state.
            static long Use(MatchMap map, int[] radii)
            {
                var way = new List<Vec2>(100);
                long before = GC.GetAllocatedBytesForCurrentThread();
                var match = NewMatch(map);
                for (int fallen = 0; fallen < map.StateCount; fallen++)
                {
                    match.World.DropGates(fallen);
                    ITerrain terrain = match.Step(Array.Empty<StampedCommand>()).Terrain;
                    foreach (int radius in radii) Assert.True(terrain.FindRoute(MapSide.West, new Vec2(-68_000, 0), new Vec2(60_000, 26_000), radius, way));
                }
                return GC.GetAllocatedBytesForCurrentThread() - before;
            }
        }

        [Fact]
        public void A_gate_falls_without_a_hitch()
        {
            MatchMap map = Made.Value.Map;
            var grids = Enumerable.Range(0, 16).Select(fallen => map.GridOf(HeroRadius, fallen)).ToArray();
            for (int warm = 0; warm < 2; warm++) _ = Play(map, null, out _);
            WorldState played = Play(map, null, out long most);
            _output.WriteLine($"At most {most} bytes on one tick, also when a gate falls.");
            Assert.InRange(most, 0, 40_000);
            for (int fallen = 0; fallen < 16; fallen++) Assert.Same(grids[fallen], map.GridOf(HeroRadius, fallen));

            // With new working memory after every gate it goes the same way, so nothing from the state before is left in it.
            Assert.Equal(Checksum(played), Checksum(Play(map, w => new Simulation(w, map), out _)));

            static ulong Checksum(WorldState world)
            {
                var hasher = new StateHasher();
                world.WriteTo(hasher);
                return hasher.Checksum;
            }
        }

        /// <summary>Everyone walks from base to base, and every three seconds a gate falls.</summary>
        private static WorldState Play(MatchMap map, Func<WorldState, Simulation>? again, out long mostBytes)
        {
            var match = NewMatch(map);
            mostBytes = 0;
            for (int tick = 0; tick < 450; tick++)
            {
                bool falls = tick % 90 == 0 && tick > 0;
                var orders = tick != 1 ? Array.Empty<StampedCommand>() : Enumerable.Range(0, 6).Select(seat =>
                    new StampedCommand(1, new Command(seat, 1, 0, Verb.Move, EntityIds.None, seat < 3 ? 50_000 : -50_000, seat % 2 == 0 ? 26_000 : -26_000))).ToArray();
                long before = GC.GetAllocatedBytesForCurrentThread();
                if (falls) match.World.DropGates(1 << tick / 90 - 1);
                match.Step(orders);
                mostBytes = Math.Max(mostBytes, GC.GetAllocatedBytesForCurrentThread() - before);
                if (falls && again != null) match = again(match.World);
            }
            Assert.Equal(15, match.World.FallenGates);
            return match.World;
        }

        private static Simulation NewMatch(MatchMap map) => new Simulation(1, Enumerable.Repeat(JinwooKit.Hero, WorldState.SeatCount).ToArray(), map);
    }
}
