RELAY_MATCHES=200 dotnet test Tests/Relay.Tools.Tests --filter "FullyQualifiedName~WholeMatchTests.They_all_end" --logger "console;verbosity=detailed" 2>&1 | grep -E "winner|Actual|Assert|Passed|Failed"
for s in regular strong; do dotnet run --project Tools/Relay.Tools -c Release -- match --skill $s --count 200 2>&1 | grep -E "ended by|takedowns|length|first gate"; done
