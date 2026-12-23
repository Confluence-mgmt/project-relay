dotnet build Relay.slnx --nologo -v quiet 2>&1 | grep -E " error |Error" | head -5
dotnet test Tests/Relay.Tools.Tests --no-build --nologo --filter "FullyQualifiedName~Playtests" 2>&1 | grep -E "Passed!|Failed|Assert|Expected|Actual|Range|Value|at Relay"
