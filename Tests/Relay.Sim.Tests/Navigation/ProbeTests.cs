using System.Diagnostics;
namespace Relay.Sim.Tests
{
    public class ProbeTests
    {
        // The old loop as it was, only that every search is looked at with all that is around it.
        [Fact]
        public void Old_loop()
        {
            NavGrid grid = Grids.MapSized();
            var finder = new PathFinder(grid); var waypoints = new List<Vec2>();
            Vec2 start = new Vec2(-60_000, 9_000), end = new Vec2(60_000, -9_000);
            double Time(Vec2 a, Vec2 b, int times)
            {
                long began = Stopwatch.GetTimestamp();
                for (int i = 0; i < times; i++) finder.Find(MapSide.West, a, b, waypoints);
                return (Stopwatch.GetTimestamp() - began) * 1000.0 / Stopwatch.Frequency / times;
            }
            Time(start, end, 50);
            var seen = new long[4000]; var jit = new long[4000]; var gc = new int[4000];
            double best = double.MaxValue;
            for (int round = 0; round < 4000; round++)
            {
                best = Math.Min(best, Time(start, end, 1));
                seen[round] = GC.GetAllocatedBytesForCurrentThread();
                jit[round] = System.Runtime.JitInfo.GetCompiledMethodCount(true);
                gc[round] = GC.CollectionCount(0);
            }
            var odd = Enumerable.Range(1, 3999).Where(i => seen[i] != seen[i - 1]).ToArray();
            File.AppendAllText("/tmp/probe.txt", $"OLD first {best:F2} ms, jit {jit[0]}..{jit[^1]}, gcs {gc[^1] - gc[0]}: " + string.Join(" ", odd.Take(12).Select(i => $"[{i}: {seen[i] - seen[i - 1]}B jit+{jit[i] - jit[i - 1]} gc+{gc[i] - gc[i - 1]}]")) + "\n");
        }
    }
}
