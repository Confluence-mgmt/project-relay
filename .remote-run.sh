dotnet test Tests/Relay.Client.Tests --filter "FullyQualifiedName~Attacks_a_shown" 2>&1 | grep -vE "restored|->" | tail -40
sed -i 's|^\( *\)hero.Hp = seen.Hp;|&\n\1hero.BrushRevealEndTick = int.MaxValue; // whoever is shown is seen, also in brush|' Game/Packages/com.relay.client/Runtime/Client/OwnHero.cs
echo ==== WITH FIX; git diff Game/Packages/com.relay.client | grep '^[+-]'
dotnet test Tests/Relay.Client.Tests 2>&1 | grep -vE "restored|->" | tail -20
dotnet test Tests/Relay.Server.Tests --filter "FullyQualifiedName~ZRoom|FullyQualifiedName~Visib|FullyQualifiedName~Recall" 2>&1 | grep -vE "restored|->" | tail -70
dotnet test Tests/Relay.Server.Tests --filter "FullyQualifiedName~Nothing_hidden" --logger "console;verbosity=detailed" 2>&1 | grep -E "hidden heroes|Passed|Failed|error|seed"|cut -c1-300
for m in 's/            else if (hero.Order != OrderKind.Move)/            else if (hero.Order != OrderKind.Move || !target.IsAlive)/' 's/                if (!exists) return EndOrder(hero);/                if (!exists || !target.IsAlive) return EndOrder(hero);/'; do
sed -i "$m" Game/Packages/com.relay.core/Runtime/Sim/Combat/CombatStage.cs; git diff --stat Game/Packages/com.relay.core | cat
timeout 200 dotnet test Tests/Relay.Server.Tests --filter "FullyQualifiedName~Nothing_hidden" --logger "console;verbosity=detailed" 2>&1 | grep -E "hidden heroes|Passed|Failed|seed"|cut -c1-300
git checkout Game/Packages/com.relay.core/Runtime/Sim/Combat/CombatStage.cs
done
