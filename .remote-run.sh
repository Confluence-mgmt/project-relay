export PATH=/opt/dotnet:$HOME/.dotnet:$PATH
dotnet test Tests/Relay.Sim.Tests --filter "FullyQualifiedName~Bot|FullyQualifiedName~CombatTests|FullyQualifiedName~Buying|FullyQualifiedName~SimulationTests" --logger "console;verbosity=normal" 2>&1 | grep -E "^  Failed|error|Passed:|Failed:|Expected|Actual|^   [A-Za-z(]|cs:line|won |beats|alone" | awk '!a[$0]++' | cut -c1-250
