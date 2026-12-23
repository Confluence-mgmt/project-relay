python3 - <<'E'
p='Tests/Unity/Relay.Game.CloudTests/ScreenLookTests.cs'; s=open(p).read()
s=s.replace('for (int i = 0; i < 40; i++) Engine.Frame();\n                return (GC','var each = new long[40]; for (int i = 0; i < 40; i++) { long b = GC.GetAllocatedBytesForCurrentThread(); Engine.Frame(); each[i] = GC.GetAllocatedBytesForCurrentThread() - b; }\n                System.IO.File.AppendAllText("/tmp/each.txt", isStunned + ": " + string.Join(" ", each) + "\\n");\n                return (GC',1)
s=s.replace('            Measure(true);\n            long quiet','            for (int n = 0; n < 6; n++) { Measure(true); Measure(false); }\n            long quiet')
open(p,'w').write(s)
E
dotnet build Tests/Unity/Relay.Game.CloudTests --nologo -v q 2>&1 | tail -3
run(){ rm -f /tmp/each.txt; env "$@" dotnet test Tests/Unity/Relay.Game.CloudTests --no-build --nologo --filter "FullyQualifiedName~A_full_screen_makes_nothing_new" 2>&1 | grep -E "bytes|Passed!|Failed!"; echo "== $*"; cat /tmp/each.txt; }
run A=1
run DOTNET_JitObjectStackAllocation=0
run DOTNET_TieredCompilation=0 DOTNET_JitObjectStackAllocation=0
run DOTNET_TieredCompilation=0
rm -f /tmp/each.txt; for i in 1 2 3; do dotnet test Tests/Unity/Relay.Game.CloudTests --no-build --nologo 2>&1 | grep -E "bytes|Passed!|Failed!"; done; echo == whole; cat /tmp/each.txt
