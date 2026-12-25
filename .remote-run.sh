dotnet test Tests/Relay.Tools.Tests --filter "FullyQualifiedName~ReviewTeams" --logger "console;verbosity=detailed" 2>&1 | grep -E "TEAMS|error|Failed"
