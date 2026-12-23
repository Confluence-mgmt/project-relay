dotnet test Tests/Relay.Sim.Tests -p:Optimize=true --nologo --filter "FullyQualifiedName~Vex" 2>&1 | grep -vE "^ +at (System|Object|Invoke)|RuntimeMethod" | tail -90 | cut -c1-300
