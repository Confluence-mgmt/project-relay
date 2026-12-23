dotnet test Tests/Relay.Sim.Tests -p:Optimize=true --nologo --filter "FullyQualifiedName~Bot" 2>&1 | grep -E "error|FAIL|Failure|Expected|Actual|Passed!|Failed!|Assert|answered|blocked" | sort -u | head -40
dotnet test Tests/Relay.Tools.Tests -p:Optimize=true --nologo --filter "FullyQualifiedName~Match" 2>&1 | grep -E "error|FAIL|Failure|Expected|Actual|Passed!|Failed!|Assert|line" | sort -u | head -40
dotnet test Tests/Relay.Server.Tests -p:Optimize=true --nologo --filter "FullyQualifiedName~Bot" 2>&1 | grep -E "error|FAIL|Failure|Expected|Actual|Passed!|Failed!|Assert" | sort -u | head -40
