dotnet build Relay.slnx -v q 2>&1 | grep -E "error|Error" | sort -u | cut -c1-260 | head -20
for p in Protocol Client Server Service Rooms Content Architecture Sim; do dotnet test Tests/Relay.$p.Tests 2>&1 | grep -vE "^\s+at (System|Xunit)|->|warn" | cut -c1-300 | grep -A7 -E "^\s+Failed |Failed!|Passed!|error" | head -100; done
dotnet test Tests/Unity/Relay.Game.CloudTests 2>&1 | grep -A8 -E "^\s+Failed |Failed!|Passed!|error" | cut -c1-300 | head -60
