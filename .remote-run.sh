dotnet build Tests/Relay.Tools.Tests -p:Optimize=true -v q 2>&1 | tail -3
time dotnet test Tests/Relay.Tools.Tests --no-build --filter FullyQualifiedName~Matches | tail -1
export RELAY_MATCHES=200
time dotnet test Tests/Relay.Tools.Tests --no-build --filter FullyQualifiedName~Matches --logger "console;verbosity=detailed" | grep -E "Passed|Failed|won|winner|%|error"
