python3 - <<'P'
p='Tests/Unity/Relay.Game.CloudTests/ScreenLookTests.cs'
s=open(p).read()
a='''                for (int i = 0; i < 40; i++) Engine.Frame();
                return (GC.GetAllocatedBytesForCurrentThread() - before) / 40;'''
assert s.count(a)==1
s=s.replace(a,'''                for (int i = 0; i < 80; i++) {
                  int c0 = GC.CollectionCount(0); long b0 = GC.GetAllocatedBytesForCurrentThread();
                  if (i % 2 == 0) Engine.Frame(); else System.Threading.Thread.SpinWait(3000);
                  long d = GC.GetAllocatedBytesForCurrentThread() - b0;
                  if (d != 0) { hits++; if (hits < 12) said += $"turn {turn} {(i % 2 == 0 ? "frame" : "SPIN")} {i} {d}B gcs {GC.CollectionCount(0) - c0} {watch.ElapsedMilliseconds}ms; "; }
                }
                turn++;
                return (GC.GetAllocatedBytesForCurrentThread() - before) / 40;''')
s=s.replace('            long Measure(bool isStunned)\n            {\n                server.Mine = isStunned ?','            int turn = 0, hits = 0; string said = ""; var watch = System.Diagnostics.Stopwatch.StartNew();\n            long Measure(bool isStunned)\n            {\n                server.Mine = isStunned ?')
s=s.replace('            long quiet = Measure(false), busy = Measure(true);','''            for (int k = 0; k < 150; k++) Measure(k % 2 == 0);
            TestContext.Progress.WriteLine($"PROBE {hits} in {watch.ElapsedMilliseconds}ms, gc {GC.CollectionCount(0)}/{GC.CollectionCount(1)}/{GC.CollectionCount(2)} server {System.Runtime.GCSettings.IsServerGC} {System.Runtime.GCSettings.LatencyMode}: {said}");
            long quiet = Measure(false), busy = Measure(true);''')
open(p,'w').write(s)
P
dotnet build Tests/Unity/Relay.Game.CloudTests --nologo -v quiet -p:Optimize=true 2>&1 | tail -3
one() { dotnet test Tests/Unity/Relay.Game.CloudTests --no-build --filter "FullyQualifiedName~ScreenLookTests" --logger "console;verbosity=normal" > o$1.txt 2>&1; grep -hE "PROBE|bytes, and" o$1.txt; }
batch() { echo "== $*"; for r in 1 2 3 4 5 6; do for i in 1 2 3 4 5 6; do env "$@" bash -c "$(declare -f one); one $r$i" & done; wait; done; }
batch A=1
batch DOTNET_gcConcurrent=0
