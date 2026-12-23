RELAY_MATCHES=200 dotnet test Tests/Relay.Sim.Tests --filter "FullyQualifiedName~BotLevelTests.Steps|FullyQualifiedName~BotLevelTests.No_level" --logger "console;verbosity=detailed" 2>&1 | grep -E " error |beats|Passed|Failed|Range|Actual|stand"
FROM=71000 N=120 LEVEL=strong,beginner,regular OUT=/tmp/w.txt dotnet test Tests/Relay.Sim.Tests --filter ZzProbe 2>&1 | grep -E " error |Failed"; grep -v GATE /tmp/w.txt
dotnet build Tools/Relay.Tools -c Release --nologo -v quiet >&2
for s in exact strong regular beginner; do echo "== $s"; dotnet Tools/Relay.Tools/bin/Release/net10.0/Relay.Tools.dll match --count 60 --skill $s --heroes jinwoo,braum,kite; done
