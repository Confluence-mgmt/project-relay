dotnet test Tests/Relay.Sim.Tests 2>&1 | grep -vE "^\s+at |^  Passed" | cut -c1-400 | head -250
