dotnet build -v q Tests/Relay.Server.Tests 2>&1 | tail -3
SEEDS=2500 timeout 1900 dotnet test --no-build Tests/Relay.Server.Tests --filter "ReviewProbe" 2>&1 | cut -c1-300 | tail -5
echo RESULT; cut -c1-2500 /tmp/T-080-review/probe.txt
