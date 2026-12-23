dotnet test Tests/Relay.Sim.Tests 2>&1 | grep -E "error|^  Failed|Assert|Expected|Actual|cs:line|^(Passed|Failed)!" | sort -u | head -90
dotnet test Tests/Relay.Client.Tests 2>&1 | grep -E "error|^  Failed|Assert|Expected|Actual|cs:line|^(Passed|Failed)!" | head -30
