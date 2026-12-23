python3 - <<'P'
f='Game/Packages/com.relay.core/Runtime/Sim/Navigation/RampartTerrain.cs'
s=open(f).read()
a='            int goal = places.Count;\n'
assert s.count(a)==1
s=s.replace(a,'''            int turns = places.Count;
            Vec2 start = turn == 0 ? from : way[turn - 1];
            if (Direction.TryFrom(to - start, out Direction ahead))
                for (int far = 500; far < (to - start).Length && far <= 12_000; far += 500)
                    if (!IsBarred(known, start + ahead.Offset(far), start + ahead.Offset(far), bodyRadiusMm)) places.Add(start + ahead.Offset(far));
'''+a)
b='at > 0 && next < goal && IsOppositeCorner'
assert s.count(b)==1
s=s.replace(b,'at > 0 && at < turns && next < turns && IsOppositeCorner')
open(f,'w').write(s)
P
dotnet test Tests/Relay.Sim.Tests -c Release --nologo --filter "FullyQualifiedName~ReviewTests.Far" --logger "console;verbosity=detailed" 2>&1 | grep -E "error|FAR|ALL|TURN|MORE|from|ASIDE|MATCH|SIX|LEAK|Passed|Failed|Message|Expected|Actual|Exception|   at Relay" | sort -u | cut -c1-400
dotnet test Tests/Relay.Sim.Tests -c Release --nologo --filter "FullyQualifiedName~RampartTests" --logger "console;verbosity=detailed" 2>&1 | grep -E "error|FAR|ALL|TURN|MORE|from|ASIDE|MATCH|SIX|LEAK|Passed|Failed|Message|Expected|Actual|Exception|   at Relay" | sort -u | cut -c1-400
