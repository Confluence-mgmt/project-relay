set +e
dotnet test Tests/Relay.Sim.Tests -p:Optimize=true 2>&1 | grep -E "error|Failed|Passed!|Assert|Expected|Actual|Tests.cs|Error" | cut -c1-250 | tail -50
