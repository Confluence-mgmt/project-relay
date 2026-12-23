dotnet test Tests/Relay.Sim.Tests -p:Optimize=true --nologo --filter "FullyQualifiedName~Bots" 2>&1 | grep -E "error|FAIL|Actual|Expected|Range|line|Passed!|Failed!" | sort -u | head -40
bash scripts/playtest.sh --here 40
