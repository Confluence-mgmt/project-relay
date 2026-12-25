set -e
export RELAY_MATCHES=200 RELAY_FROM=4242000 REV_N=240
G='won\|beats\|alone\|longest\|team-\|Passed\|Failed\|Assert\|error\|died'
dotnet test Tests/Relay.Sim.Tests -c Release --filter "FullyQualifiedName~BotLevelTests" --logger "console;verbosity=detailed" 2>&1 | grep "$G" || true
dotnet test Tests/Relay.Tools.Tests -p:Optimize=true --filter "FullyQualifiedName~RevPeople" --logger "console;verbosity=detailed" 2>&1 | grep "$G" || true
