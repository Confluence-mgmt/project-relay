dotnet build Tests/Relay.Tools.Tests -p:Optimize=true -v q 2>&1 | grep -E "error|Elapsed" | head
dotnet test Tests/Relay.Tools.Tests -p:Optimize=true --filter FullyQualifiedName~Matches | grep -E "Failed|Passed!|rror" | head -20
dotnet test Tests/Relay.Sim.Tests -p:Optimize=true --filter FullyQualifiedName~Relay.Sim.Tests.Bots | grep -E "Failed|Passed!|rror" | head -20
