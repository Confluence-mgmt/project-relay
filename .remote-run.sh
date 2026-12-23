P="Sim Client Protocol Content"
for p in $P; do dotnet build Tests/Relay.$p.Tests -p:Optimize=true --nologo 2>&1 | grep -E "error" | sort -u; done
for i in 1 2 3 4; do (while [ ! -f /tmp/stop ]; do :; done) & done
T0=$SECONDS; ok=0
for i in $(seq 20); do timeout 100 dotnet test Tests/Relay.Sim.Tests --no-build --nologo --filter "FullyQualifiedName~PathTests|FullyQualifiedName~HostileReplay|FullyQualifiedName~BraumTests|FullyQualifiedName~LaneTests|FullyQualifiedName~UnitWorldTests" > /tmp/r.txt 2>&1 && ok=$((ok+1)) || grep -aE "FAIL|bytes" /tmp/r.txt; done
echo "Sim: $ok of 20 passed, $((SECONDS-T0)) s"
for p in Client:UnitPrediction Protocol:WireTests Content:MatchMapTests; do ok=0; for i in $(seq 20); do [ $((SECONDS-T0)) -gt 480 ] && break; timeout 100 dotnet test Tests/Relay.${p%:*}.Tests --no-build --nologo --filter "FullyQualifiedName~${p#*:}" > /tmp/r.txt 2>&1 && ok=$((ok+1)) || grep -aE "FAIL|bytes" /tmp/r.txt; done; echo "$p: $ok of $i passed"; done
touch /tmp/stop
F=Game/Packages/com.relay.core/Runtime/Sim/Navigation/PathFinder.cs
sed -i '0,/            waypoints.Clear();/s//            waypoints.Clear(); GC.KeepAlive(new object());/' $F; git diff --stat -- $F | tail -1
echo "BREAK an object for each search: $(dotnet test Tests/Relay.Sim.Tests -p:Optimize=true --nologo --filter FullyQualifiedName~PathTests.Fast_enough 2>&1 | grep -aE 'error|bytes for|Passed!|Failed!' | sort -u | cut -c1-120 | tr '\n' ' ')"
git checkout -q $F 2>/dev/null
for p in $P; do sed -i '/ConcurrentGarbageCollection/d' Tests/Relay.$p.Tests/*.csproj; echo "BREAK $p without the line: $(dotnet test Tests/Relay.$p.Tests --nologo --filter FullyQualifiedName~Nothing_collects 2>&1 | grep -aE 'error|Passed!|Failed!' | cut -c1-90)"; done
