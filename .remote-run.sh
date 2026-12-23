dotnet test Tests/Relay.Sim.Tests -c Release --nologo --filter "FullyQualifiedName~ReviewTests" --logger "console;verbosity=detailed" 2>&1 | grep -E "error|FAR|ALL|TURN|MORE|from|ASIDE|MATCH|SIX|LEAK|Passed|Failed|Message|Expected|Actual|   at Relay" | sort -u | cut -c1-400
echo "######## the break: all barred stretches"
python3 - <<'P'
f='Game/Packages/com.relay.core/Runtime/Sim/Navigation/RampartTerrain.cs'
s=open(f).read()
a='while (resume + 1 < way.Count && IsBarred(known, way[resume], way[resume + 1], bodyRadiusMm)) resume++;'
assert s.count(a)==1
open(f,'w').write(s.replace(a,'for (int i = 1; i < way.Count; i++) if (IsBarred(known, way[i - 1], way[i], bodyRadiusMm)) resume = i;'))
P
dotnet test Tests/Relay.Sim.Tests -c Release --nologo --filter "FullyQualifiedName~ReviewTests.Far" --logger "console;verbosity=detailed" 2>&1 | grep -E "error|FAR|ALL|TURN|MORE|from|ASIDE|MATCH|SIX|LEAK|Passed|Failed|Message|Expected|Actual|   at Relay" | sort -u | cut -c1-400
dotnet test Tests/Relay.Sim.Tests -c Release --nologo --filter "FullyQualifiedName~ReviewTests.Six" --logger "console;verbosity=detailed" 2>&1 | grep -E "error|FAR|ALL|TURN|MORE|from|ASIDE|MATCH|SIX|LEAK|Passed|Failed|Message|Expected|Actual|   at Relay" | sort -u | cut -c1-400
