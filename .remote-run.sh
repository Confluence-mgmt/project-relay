dotnet build Tests/Relay.Sim.Tests --nologo 2>&1 | grep -E "error|Elapsed" | sort -u
F=Game/Packages/com.relay.core/Runtime/Sim/Navigation/PathFinder.cs
for i in 1 2 3; do (while [ ! -f /tmp/stop ]; do :; done) & done
T0=$SECONDS
for i in $(seq 20); do
  [ $((SECONDS-T0)) -gt 420 ] && { echo "stopped after $((i-1)) runs"; break; }
  dotnet test Tests/Relay.Sim.Tests --no-build --nologo --logger "console;verbosity=detailed" --filter "FullyQualifiedName~Fast_enough|FullyQualifiedName~ProbeTests|FullyQualifiedName~Bots|FullyQualifiedName~Replay|FullyQualifiedName~RampartTests" > /tmp/r.txt 2>&1 &
  p=$!; for s in $(seq 45); do sleep 1; kill -0 $p 2>/dev/null || break; done; kill $p 2>/dev/null; wait $p 2>/dev/null
  echo "$i: $(grep -E 'Bytes in each' /tmp/r.txt | head -1) $(grep -oE '(Passed|Failed) Relay.Sim.Tests.PathTests.Fast_enough[^]]*]' /tmp/r.txt)"
done
touch /tmp/stop; cat /tmp/probe.txt | cut -c1-500; cp $F /tmp/good.cs
b() { cp /tmp/good.cs $F; python3 - "$2" <<'P'
import sys
f='Game/Packages/com.relay.core/Runtime/Sim/Navigation/PathFinder.cs'; s=open(f).read()
a='            waypoints.Clear();\n            LastWork = 0;\n'; assert s.count(a)==1
s=s.replace(a,a+sys.argv[1]+'\n').replace('public int LastWork {','private int _n; private object? _o;\n        public int LastWork {',1); open(f,'w').write(s)
P
echo "BREAK $1: $(dotnet test Tests/Relay.Sim.Tests --nologo --filter FullyQualifiedName~PathTests.Fast_enough 2>&1 | grep -E 'error|Bytes in|Passed!|Failed!' | sort -u | cut -c1-230 | tr '\n' ' ')"; }
b every-search '_o = new object();'
b every-900th 'if (++_n % 900 == 0) _o = new object();'
