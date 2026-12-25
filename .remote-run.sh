export PATH=/opt/dotnet:$PATH; dotnet test Tests/Relay.Sim.Tests --nologo --filter "FullyQualifiedName~SpecMatchTests" 2>&1 | grep -E "error|Failed|Passed!|Expected|Actual|Message" -A2 | head -30
