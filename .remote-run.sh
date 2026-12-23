dotnet test Tests/Relay.Sim.Tests -p:Optimize=true --nologo --filter "FullyQualifiedName~Bots" 2>&1 | grep -E "error|FAIL|Actual|Expected|Range|Passed!|Failed!" | sort -u | head -40
