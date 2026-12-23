python3 - <<'P'
p='Tests/Unity/Relay.Game.CloudTests/ScreenLookTests.cs'
s=open(p).read()
a='            long quiet = Measure(false), busy = Measure(true);\n'
assert s.count(a)==1
s=s.replace(a,'''            foreach (bool stun in new[]{false,true,false,true}) {
              Measure(stun);
              foreach (int mode in new[]{0,1,2,1,2,0}) {
                var line = new System.Text.StringBuilder();
                for (int i=0;i<40;i++) { if (mode==1 && i%5==2) { GC.Collect(); } if (mode==2 && i%5==2) { GC.Collect(); GC.WaitForPendingFinalizers(); System.Threading.Thread.Sleep(30);} long b = GC.GetAllocatedBytesForCurrentThread(); Engine.Frame(); long d=GC.GetAllocatedBytesForCurrentThread()-b; line.Append(d).Append(' '); }
                TestContext.Progress.WriteLine($"PROBE stun {stun} mode {mode}: {line}");
              }
            }
'''+a)
open(p,'w').write(s)
P
dotnet build Tests/Unity/Relay.Game.CloudTests 2>&1 | grep -E "error|Elapsed" | sort -u | head -20
one() { dotnet test Tests/Unity/Relay.Game.CloudTests --no-build --logger "console;verbosity=normal" > o$1.txt 2>&1; grep -E "PROBE|bytes, and" o$1.txt; }
one 0
echo "== six at once"
for r in 1 2; do for i in 1 2 3 4 5 6; do one $r$i & done; wait; done
