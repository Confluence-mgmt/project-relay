RELAY_MATCHES=120 dotnet test Tests/Relay.Sim.Tests -c Release --filter "FullyQualifiedName~BotLevelTests.No_level" --logger "console;verbosity=detailed" 2>&1 | grep -E --line-buffered " error |stand|Passed|Failed|Range|Actual"
FROM=71000 N=120 LEVEL=strong,regular OUT=/tmp/w.txt dotnet test Tests/Relay.Sim.Tests -c Release --filter ZzProbe 2>&1 | grep -E " error |Failed"; grep -v GATE /tmp/w.txt
