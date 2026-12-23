dotnet build Tools/Relay.Tools -c Release --nologo -v quiet >&2
R="dotnet Tools/Relay.Tools/bin/Release/net10.0/Relay.Tools.dll"
RELAY_MATCHES=200 dotnet test Tests/Relay.Sim.Tests --filter "FullyQualifiedName~BotLevelTests.Steps" --logger "console;verbosity=detailed" 2>&1 | grep -E " error |beats|Passed|Failed|Range|Actual"
FROM=73000 N=160 dotnet test Tests/Relay.Tools.Tests --filter ZzTeams --logger "console;verbosity=detailed" 2>&1 | grep -E " error |team-|machine-"
