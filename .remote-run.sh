python3 - <<'P'
p='Tests/Unity/Relay.Game.CloudTests/ScreenLookTests.cs'
s=open(p).read()
a='            long quiet = Measure(false), busy = Measure(true);'
assert s.count(a)==1
s=s.replace(a,'''            for (int k = 0; k < 4; k++) Measure(k % 2 == 0);
            var log = new (int Kind, int At, long Bytes, int Gc0, int Gc2, long Ms)[4000]; int n = 0;
            var watch = System.Diagnostics.Stopwatch.StartNew();
            for (int i = 0; i < 40000; i++) {
              int kind = i % 2; int c0 = GC.CollectionCount(0), c2 = GC.CollectionCount(2);
              long b = GC.GetAllocatedBytesForCurrentThread();
              if (kind == 0) Engine.Frame(); else System.Threading.Thread.SpinWait(3000);
              long d = GC.GetAllocatedBytesForCurrentThread() - b;
              if (d != 0 && n < 4000) log[n++] = (kind, i, d, GC.CollectionCount(0) - c0, GC.CollectionCount(2) - c2, watch.ElapsedMilliseconds);
            }
            TestContext.Progress.WriteLine($"PROBE took {watch.ElapsedMilliseconds} ms, {n} jumps, gcs {GC.CollectionCount(0)}: " + string.Join("  ", log.Take(Math.Min(n, 12)).Select(l => $"{(l.Kind == 0 ? "frame" : "spin")} {l.At} {l.Bytes}B gc{l.Gc0}/{l.Gc2} {l.Ms}ms")));
'''+a)
open(p,'w').write(s)
P
dotnet --version
dotnet build Tests/Unity/Relay.Game.CloudTests --nologo -v quiet -p:Optimize=true 2>&1 | tail -3
one() { dotnet test Tests/Unity/Relay.Game.CloudTests --no-build --filter "FullyQualifiedName~ScreenLookTests" --logger "console;verbosity=normal" > o$1.txt 2>&1; grep -hE "PROBE|bytes, and" o$1.txt; }
batch() { echo "== $*"; for r in 1 2 3; do for i in 1 2 3 4 5 6; do env "$@" bash -c "$(declare -f one); one $r$i" & done; wait; done; }
batch A=1
batch DOTNET_TieredCompilation=0
batch DOTNET_gcConcurrent=0
