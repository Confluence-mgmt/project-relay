dotnet test Tests/Relay.Sim.Tests --nologo 2>&1 | grep -A8 -E '^  Failed ' | cut -c1-300 | head -150
for p in Protocol Client Server Tools Architecture Content; do dotnet test Tests/Relay.$p.Tests --nologo 2>&1 | grep -A8 -E '^  Failed |Passed!|error' | cut -c1-400 | head -60; done
