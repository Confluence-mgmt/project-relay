export PATH=/opt/dotnet:$PATH; rm -rf R; dotnet test Tests/Relay.Tools.Tests --nologo -p:Optimize=true --filter FullyQualifiedName~BotLevelTests 2>&1 | grep -E "error|\(|Passed" | head -5
dotnet test Tests/Relay.Sim.Tests --nologo -p:Optimize=true 2>&1 | grep -E "error|Passed!|Failed" | head
