dotnet test Tests/Relay.Server.Tests --filter "Relay.Server.Tests.ProbeTests" --logger "console;verbosity=detailed" 2>&1 | grep -v "^\s*$" | tail -40
dotnet test Tests/Unity/Relay.Game.CloudTests --logger "console;verbosity=normal" 2>&1 | grep -E "Failed|PROBE|error|Passed!|Total|Expected|But was|after buying" | head -30
export PROBE_BOTS=1; dotnet test -c Release Tests/Relay.Sim.Tests --filter "P4_bots" --logger "console;verbosity=detailed" 2>&1 | grep -E "ticks|error|Passed|Failed"
true
