dotnet test Tests/Relay.Sim.Tests -p:Optimize=true --nologo --filter "FullyQualifiedName~Vex" 2>&1 | grep -vE "^ +at (System|Object|Invoke)|RuntimeMethod" | tail -40 | cut -c1-300
dotnet test Tests/Relay.Server.Tests -p:Optimize=true --nologo --filter "FullyQualifiedName~A_strip_is" 2>&1 | grep -vE "^ +at (System|Object|Invoke)|RuntimeMethod" | tail -20| cut -c1-300
