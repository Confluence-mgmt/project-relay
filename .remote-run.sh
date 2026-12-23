export PRESSES=90; dotnet test Tests/Relay.Client.Tests --filter "FullyQualifiedName~ZzTrace.Two" 2>&1 | grep -E "error|Passed|Failed|match " | cut -c1-300 | head; cut -c1-330 /tmp/zz.txt | head -150
