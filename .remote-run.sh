dotnet build Relay.slnx -c Release -v q 2>&1 | tail -8
ls -la Tests/Relay.Tools.Tests/bin/Release/net10.0/Relay.Tools.Tests.dll
time dotnet test Tests/Relay.Tools.Tests -c Release --filter FullyQualifiedName~Matches | tail -4
export RELAY_MATCHES=200
time dotnet test Tests/Relay.Tools.Tests -c Release --filter FullyQualifiedName~Matches --logger "console;verbosity=detailed" | grep -E "Passed|Failed|won|winner|%|error"
