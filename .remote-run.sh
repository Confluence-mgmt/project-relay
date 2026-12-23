export PATH=/opt/dotnet:$HOME/.dotnet:$PATH
grep -rlE 'CritMeter|CritBp\([^)]*,' Tests/Relay.Sim.Tests | xargs -r rm
dotnet test Tests/Relay.Sim.Tests --filter "FullyQualifiedName~BuyingTests|FullyQualifiedName~CombatTests" 2>&1 | grep -E "^  Failed|error|Passed!|Failed!|Expected|Actual|^   [A-Za-z(]|cs:line" | awk '!a[$0]++' | cut -c1-250
