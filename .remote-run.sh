python3 - <<'E'
p='Tests/Unity/Relay.Game.CloudTests/ScreenLookTests.cs'; s=open(p).read()
s=s.replace('for (int i = 0; i < 40; i++) Engine.Frame();\n                return (GC','var each = new long[40]; for (int i = 0; i < 40; i++) { long b = GC.GetAllocatedBytesForCurrentThread(); Engine.Frame(); each[i] = GC.GetAllocatedBytesForCurrentThread() - b; }\n                System.IO.File.AppendAllText("/tmp/each.txt", isStunned + ": " + string.Join(" ", each) + "\\n");\n                return (GC',1)
s=s.replace('            Measure(true);\n            long quiet','            for (int n = 0; n < 6; n++) { Measure(true); Measure(false); }\n            long quiet')
open(p,'w').write(s)
E
dotnet build Tests/Unity/Relay.Game.CloudTests --nologo -v q 2>&1 | tail -3
run(){ rm -f /tmp/each.txt; env "$@" dotnet test Tests/Unity/Relay.Game.CloudTests --no-build --nologo --filter "FullyQualifiedName~A_full_screen_makes_nothing_new" 2>&1 | grep -E "bytes|Passed!|Failed!"; echo "== $*"; cat /tmp/each.txt; }
for i in 1 2 3 4 5 6 7 8; do echo "round" >> /tmp/each.txt; DOTNET_TieredCompilation=0 dotnet test Tests/Unity/Relay.Game.CloudTests --no-build --nologo 2>&1 | grep -E "bytes|Failed!"; done; echo "== DOTNET_TieredCompilation=0"
python3 -c "
for l in open('/tmp/each.txt'):
    if l[0]=='r': print('round'); continue
    k,v=l.split(': '); v=[(i,int(x)) for i,x in enumerate(v.split()) if x!='0']
    if v: print(' ',k,v)"
