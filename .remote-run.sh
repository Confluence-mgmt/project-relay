dotnet test Tests/Relay.Client.Tests 2>&1 | grep -E 'error|^  Failed|Assert|Expected|Actual|cs:line| of |^(Passed|Failed)!' | sort -u | head -40
