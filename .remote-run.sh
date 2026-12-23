dotnet test Tests/Relay.Sim.Tests -c Release 2>&1 | grep -E "\[FAIL\]|Expected|Actual|↓|↑|Failed|Passed!|error" 
