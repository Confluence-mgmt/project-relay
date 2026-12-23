dotnet build Tests/Relay.Sim.Tests --nologo 2>&1 | grep -E "error|Elapsed" | sort -u
for i in 1 2 3 4 5 6; do (while [ ! -f /tmp/stop ]; do :; done) & done
T0=$SECONDS
for i in $(seq 20); do timeout 100 dotnet test Tests/Relay.Sim.Tests --no-build --nologo --logger "console;verbosity=detailed" --filter "FullyQualifiedName~PathTests.Fast_enough|FullyQualifiedName~HostileReplay|FullyQualifiedName~BraumTests" > /tmp/r.txt 2>&1
echo "$i $((SECONDS-T0))s:$(grep -aE 'Bytes in each' /tmp/r.txt | head -1) $(grep -aE 'Longest route' /tmp/r.txt | head -1) $(grep -aoE '(Passed|Failed) Relay.Sim.Tests.PathTests[^]]*]' /tmp/r.txt)"; done
touch /tmp/stop
F=Game/Packages/com.relay.core/Runtime/Sim/Navigation/PathFinder.cs; cp $F /tmp/good.cs
b() { cp /tmp/good.cs $F; python3 - "$2" <<'P'
import sys
f='Game/Packages/com.relay.core/Runtime/Sim/Navigation/PathFinder.cs'; s=open(f).read()
a='            waypoints.Clear();\n            LastWork = 0;\n'; assert s.count(a)==1
s=s.replace(a,a+sys.argv[1]+'\n').replace('public int LastWork {','private int _n; private object? _o;\n        public int LastWork {',1); open(f,'w').write(s)
P
echo "BREAK $1: $(dotnet test Tests/Relay.Sim.Tests --nologo --filter FullyQualifiedName~PathTests.Fast_enough 2>&1 | grep -aE 'error|Bytes in|Passed!|Failed!' | sort -u | cut -c1-230 | tr '\n' ' ')"; }
b every-search 'if (++_n > 0) _o = new object(); GC.KeepAlive(_o);'
b every-900th 'if (++_n % 900 == 0) _o = new object(); GC.KeepAlive(_o);'
