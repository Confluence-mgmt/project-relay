namespace Relay.Sim.Tests
{
    public class ProbeTests
    {
        private static object? _sink;
        // The thread has the rest of its 8 KB open, as in any test. Then it only searches, and a collection runs beside it.
        [Fact]
        public void Jumps()
        {
            NavGrid grid = Grids.MapSized();
            var finder = new PathFinder(grid); var way = new List<Vec2>();
            Vec2 a = new Vec2(-60_000, 9_000), b = new Vec2(60_000, -9_000);
            for (int i = 0; i < 50; i++) finder.Find(MapSide.West, a, b, way);
            var keep = Enumerable.Range(0, 400_000).Select(i => new byte[60]).ToArray();
            var jumps = new List<string>(); int most = 0;
            var ask = new AutoResetEvent(false); bool stop = false;
            var other = new Thread(() => { while (true) { ask.WaitOne(); if (Volatile.Read(ref stop)) return; GC.Collect(2, GCCollectionMode.Forced, blocking: false); } });
            other.Start();
            for (int turn = 0; turn < 60; turn++)
            {
                for (int k = 0; k <= turn; k++) _sink = new byte[40];
                int gc = GC.CollectionCount(2); int times = 0, rose = 0;
                long before = GC.GetAllocatedBytesForCurrentThread(), last = before;
                ask.Set();
                for (; times < 150; times++)
                {
                    finder.Find(MapSide.West, a, b, way);
                    long now = GC.GetAllocatedBytesForCurrentThread();
                    if (now != last) { rose++; last = now; }
                }
                most = Math.Max(most, rose);
                if (last != before) jumps.Add($"{last - before}");
            }
            Volatile.Write(ref stop, true); ask.Set(); other.Join(); GC.KeepAlive(keep);
            File.AppendAllText("/tmp/probe.txt", $"{Environment.GetEnvironmentVariable("WHAT")} mode {System.Runtime.GCSettings.LatencyMode}: {jumps.Count} of 60 turns jumped, at most {most} times in one, bytes {string.Join(" ", jumps.Take(25))}\n");
        }
    }
}
