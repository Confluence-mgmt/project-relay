dotnet test Tests/Relay.Sim.Tests --nologo 2>&1 | grep -A8 -E '^  Failed |Passed!|error' | cut -c1-300 | head -100
