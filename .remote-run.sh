echo 'using Relay.Content; using Relay.Sim; namespace Relay.Server.Tests { public class ZRoom { [Fact] public void Z() { string l=""; var g = MatchMaps.Crossroads.Map.GridOf(500,0); foreach (var p in new Vec2[]{new(-21_021,13_771),new(-21_500,14_100)}) l+=$"{p} {g.Fits(p)}\n"; Assert.Fail(l);}}}' > Tests/Relay.Server.Tests/ZRoom.cs
dotnet test Tests/Relay.Server.Tests --filter "FullyQualifiedName~ZRoom|FullyQualifiedName~A_crash_shows" 2>&1 | grep -E "error|True|False"
rm Tests/Relay.Server.Tests/ZRoom.cs; dotnet test Tests/Relay.Client.Tests 2>&1 | grep -E "error|\[FAIL|^(Passed|Failed)!"
t() { timeout 200 dotnet test Tests/Relay.Server.Tests --filter "FullyQualifiedName~Nothing_hidden" --logger "console;verbosity=detailed" 2>&1 | grep -E "hidden heroes|Passed|Failed|error|seed|^ *[0-9]+ [0-9]"|cut -c1-300; }
t
F=Game/Packages/com.relay.core/Runtime/Sim/Combat/CombatStage.cs
echo M1; sed -i 's/            else if (hero.Order != OrderKind.Move)/            else if (hero.Order != OrderKind.Move || !target.IsAlive)/' $F; git diff --stat $F|cat; t; git checkout -q $F
echo M2; sed -i 's/                if (!exists) return EndOrder(hero);/                if (!exists || !target.IsAlive) return EndOrder(hero);/' $F;  git diff --stat $F|cat; t; git checkout -q $F
