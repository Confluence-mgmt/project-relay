dotnet test Tests/Relay.Server.Tests --filter "FullyQualifiedName~ZRoom" 2>&1 | grep -E "error|True|False"
sed -n '/^for m in/,$p' /dev/null
t() { timeout 200 dotnet test Tests/Relay.Server.Tests --filter "FullyQualifiedName~Nothing_hidden" --logger "console;verbosity=detailed" 2>&1 | grep -E "hidden heroes|Passed|Failed|error|seed|^ *[0-9]+ [0-9]"|cut -c1-300; }
t
F=Game/Packages/com.relay.core/Runtime/Sim/Combat/CombatStage.cs
echo M1; sed -i 's/            else if (hero.Order != OrderKind.Move)/            else if (hero.Order != OrderKind.Move || !target.IsAlive)/' $F; git diff --stat $F|cat; t; git checkout -q $F
echo M2; sed -i 's/                if (!exists) return EndOrder(hero);/                if (!exists || !target.IsAlive) return EndOrder(hero);/' $F;  git diff --stat $F|cat; t; git checkout -q $F
