dotnet build -v q Tests/Relay.Server.Tests 2>&1 | tail -3
SEEDS=1200 timeout 1000 dotnet test --no-build Tests/Relay.Server.Tests --filter "ReviewProbe" 2>&1 | cut -c1-600 | tail -20
echo RESULT; cut -c1-1800 /tmp/T-059-review/probe.txt
