using System.Diagnostics;
using Relay.Sim.Tests.World;
namespace Relay.Sim.Tests
{
    public class ProbeTests
    {
        [Fact]
        public void Probe()
        {
            NavGrid grid = Grids.MapSized();
            var finder = new PathFinder(grid); var way = new List<Vec2>();
            Vec2 a = new Vec2(-60_000, 9_000), b = new Vec2(60_000, -9_000);
            for (int i = 0; i < 50; i++) finder.Find(MapSide.West, a, b, way);
            bool stop = false;
            var noisy = Environment.GetEnvironmentVariable("NOISE") ?? "";
            var threads = Enumerable.Range(0, noisy.Length > 0 ? 3 : 0).Select(k => new Thread(() =>
            {
                var keep = new List<byte[]>(); int turn = 0;
                while (!Volatile.Read(ref stop))
                {
                    if (noisy.Contains('g')) { keep.Add(new byte[200 + turn % 9000]); if (keep.Count > 20_000) keep.Clear(); }
                    if (noisy.Contains('j') && turn % 50 == 0) { var m = System.Linq.Expressions.Expression.Lambda<Func<int>>(System.Linq.Expressions.Expression.Constant(turn)).Compile(); m(); }
                    turn++;
                }
            })).ToArray();
            foreach (var t in threads) t.Start();
            var at = new int[64]; var bytes = new long[64]; var ms = new double[64]; var gcs = new int[64]; int n = 0, last = GC.CollectionCount(0), jits = 0;
            var jit = new long[64]; long began = Stopwatch.GetTimestamp();
            for (int i = 0; i < 8000; i++)
            {
                long before = GC.GetAllocatedBytesForCurrentThread();
                finder.Find(MapSide.West, a, b, way);
                long got = GC.GetAllocatedBytesForCurrentThread() - before;
                int gc = GC.CollectionCount(0);
                if (got != 0 && n < 64) { at[n] = i; bytes[n] = got; gcs[n] = gc - last; ms[n] = (Stopwatch.GetTimestamp() - began) * 1000.0 / Stopwatch.Frequency; jit[n] = System.Runtime.JitInfo.GetCompiledMethodCount(true); n++; }
                last = gc;
            }
            Volatile.Write(ref stop, true); foreach (var t in threads) t.Join();
            jits = (int)System.Runtime.JitInfo.GetCompiledMethodCount(true);
            File.AppendAllText("/tmp/probe.txt", $"{Environment.GetEnvironmentVariable("WHAT")} jitted-here {jits} gcs {last}: " + string.Join(" ", Enumerable.Range(0, n).Select(k => $"[search {at[k]} {ms[k]:F0}ms {bytes[k]}B gc+{gcs[k]} jit {jit[k]}]")) + "\n");
        }
    }
}
