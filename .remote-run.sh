dotnet test Tests/Relay.Sim.Tests -c Release --filter "FullyQualifiedName~ReviewDrive" --logger "console;verbosity=detailed" 2>&1 | grep -E "REV|error|Failed|Assert|Tick" | head -390
