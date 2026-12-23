using System.Diagnostics;
namespace Relay.Sim.Tests
{
    public class ProbeTests
    {
        private static object? _sink;
        // Beside all other tests of the project, for as long as they mostly take: a thread that has the rest of its 8 KB open and then only searches.
        [Fact]
        public void Jumps()
        {
            NavGrid grid = Grids.MapSized();
            var finder = new PathFinder(grid); var way = new List<Vec2>();
            Vec2 a = new Vec2(-60_000, 9_000), b = new Vec2(60_000, -9_000);
            for (int i = 0; i < 50; i++) finder.Find(MapSide.West, a, b, way);
            var jumps = new List<string>(); int turns = 0, twice = 0; var watch = Stopwatch.StartNew(); int full = GC.CollectionCount(2);
            while (watch.Elapsed.TotalSeconds < 85)
            {
                turns++;
                for (int k = 0; k <= turns % 60; k++) _sink = new byte[40];
                int gc2 = GC.CollectionCount(2), gc0 = GC.CollectionCount(0), rose = 0;
                long before = GC.GetAllocatedBytesForCurrentThread(), last = before;
                for (int i = 0; i < 100; i++)
                {
                    finder.Find(MapSide.West, a, b, way);
                    long now = GC.GetAllocatedBytesForCurrentThread();
                    if (now != last) { rose++; last = now; }
                }
                if (rose > 1) twice++;
                if (last != before) jumps.Add($"{last - before}(gen2+{GC.CollectionCount(2) - gc2},gen0+{GC.CollectionCount(0) - gc0})");
            }
            File.AppendAllText("/tmp/probe.txt", $"mode {System.Runtime.GCSettings.LatencyMode}: {jumps.Count} of {turns} rounds of 100 searches jumped, {twice} more than once, gen2 {GC.CollectionCount(2) - full}: {string.Join(" ", jumps.Take(20))}\n");
        }
    }
}
