dotnet test Tests/Relay.Client.Tests 2>&1 | grep -E "error|FAIL|Passed!|Failed!| of [0-9]+$"
