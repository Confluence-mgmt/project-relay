dotnet build Tests/Relay.Tools.Tests -c Release -v q 2>&1 | tail -2
time dotnet test Tests/Relay.Tools.Tests -c Release --no-build --filter FullyQualifiedName~Matches --logger "console;verbosity=normal" | grep -E "Passed|Failed|Total"
dotnet build Tests/Relay.Tools.Tests -v q 2>&1 | tail -2
time dotnet test Tests/Relay.Tools.Tests --no-build --filter FullyQualifiedName~Matches | tail -1
export RELAY_MATCHES=200
time dotnet test Tests/Relay.Tools.Tests -c Release --no-build --filter FullyQualifiedName~Matches --logger "console;verbosity=detailed" | grep -E "Passed|Failed|won|winner|%"
