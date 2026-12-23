python3 - <<'P'
p='Tests/Unity/Relay.Game.CloudTests/ScreenLookTests.cs'
s=open(p).read()
a='''                for (int i = 0; i < 40; i++) Engine.Frame();
                return (GC.GetAllocatedBytesForCurrentThread() - before) / 40;'''
assert s.count(a)==1
s=s.replace(a,'''                for (int i = 0; i < 40; i++) { long b0 = GC.GetAllocatedBytesForCurrentThread(); Engine.Frame(); each[i] = GC.GetAllocatedBytesForCurrentThread() - b0; }
                long sum = GC.GetAllocatedBytesForCurrentThread() - before;
                turn++;
                if (sum > 0) TestContext.Progress.WriteLine($"PROBE turn {turn} " + string.Join(" ", each.Select((v, i) => (v, i)).Where(x => x.v > 0).Select(x => $"{x.i}:{x.v}")));
                return sum / 40;''')
s=s.replace('            long Measure(bool isStunned)\n            {\n                server.Mine = isStunned ?','            var each = new long[40]; int turn = 0;\n            long Measure(bool isStunned)\n            {\n                server.Mine = isStunned ?')
s=s.replace('            long quiet = Measure(false), busy = Measure(true);','            for (int k = 0; k < 12; k++) Measure(k % 2 == 0);\n            long quiet = Measure(false), busy = Measure(true);')
open(p,'w').write(s)
P
dotnet build Tests/Unity/Relay.Game.CloudTests --nologo -v quiet -p:Optimize=true 2>&1 | tail -3
one() { dotnet test Tests/Unity/Relay.Game.CloudTests --no-build --filter "$F" --logger "console;verbosity=normal" > o$1.txt 2>&1; grep -hE "PROBE|bytes, and" o$1.txt; }
batch() { echo "== $*"; for r in 1 2 3 4 5; do for i in 1 2 3 4 5 6; do env "$@" bash -c "$(declare -f one); F='$F' one $r$i" & done; wait; done | sort | uniq -c | sort -rn | head -14; }
F="FullyQualifiedName~ScreenLookTests"
batch A=1
batch DOTNET_TieredPGO=0
batch DOTNET_TieredCompilation=0
F="FullyQualifiedName~Tests"
batch A=1
batch DOTNET_TieredCompilation=0
