G() { grep -E "^ *(MATCH|FOG|BASH)|error|Failed|Passed" | sort -u | head -30; }
dotnet test Tests/Relay.Tools.Tests --filter "ReviewVex" --logger "console;verbosity=detailed" 2>&1 | G
dotnet test Tests/Relay.Sim.Tests --filter "FullyQualifiedName~ReviewProbe.Fog" --logger "console;verbosity=detailed" 2>&1 | G
cp Game/Packages/com.relay.core/Runtime/Sim/Casting/Leaps.cs /tmp/k.cs
python3 - <<'PY'
f='Game/Packages/com.relay.core/Runtime/Sim/Casting/Leaps.cs'; s=open(f).read(); a='if (world.FindHero(trail.TargetId) is HeroState target && IsSeen(world, tick, hero, target))'; assert a in s; open(f,'w').write(s.replace(a,a.replace("IsSeen(world, tick, hero, target)","target.IsAlive")))
PY
echo "leap sees into brush:"; dotnet test Tests/Relay.Sim.Tests --filter "FullyQualifiedName~VexTests|FullyQualifiedName~VexBotTests|FullyQualifiedName~ReviewProbe.Fog" --logger "console;verbosity=detailed" 2>&1 | G
cp /tmp/k.cs Game/Packages/com.relay.core/Runtime/Sim/Casting/Leaps.cs
sed -i 's/HeroReleaseGraceMm = 350/HeroReleaseGraceMm = 440/' Game/Packages/com.relay.core/Runtime/Sim/Combat/CombatStage.cs
echo "grace 440:"; dotnet test Tests/Relay.Sim.Tests --filter "FullyQualifiedName~ReviewProbe.Bash" --logger "console;verbosity=detailed" 2>&1 | G
