dotnet test Tests/Relay.Sim.Tests 2>&1 | grep -vE "^\s+at |^  Passed" | cut -c1-300 | head -230
dotnet test Tests/Relay.Protocol.Tests 2>&1 | grep -vE "^  Passed" | cut -c1-300 | tail -14
