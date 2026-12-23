dotnet test Tests/Relay.Server.Tests --filter "FullyQualifiedName~Nothing_hidden" --logger "console;verbosity=detailed" 2>&1 | grep -E "hidden heroes|Passed|Failed"
