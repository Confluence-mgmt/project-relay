dotnet test Tests/Relay.Sim.Tests -p:Optimize=true --nologo --filter "FullyQualifiedName~long_bow" 2>&1 | grep -A14 "FAIL"
