mkdir -p /tmp/T-080-review
dotnet build -v q Tests/Relay.Server.Tests 2>&1 | grep -E "error|Error" | sort -u | head
SEEDS=700 timeout 1500 dotnet test --no-build Tests/Relay.Server.Tests --filter "FullyQualifiedName~Review" 2>&1 | cut -c1-400 | tail -12
echo RESULT; cut -c1-2500 /tmp/T-080-review/probe.txt
