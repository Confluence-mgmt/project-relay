for p in Sim Client Server Protocol; do dotnet test Tests/Relay.$p.Tests --nologo 2>&1 | grep -A8 -E '^  Failed |Passed!|error' | cut -c1-300 | head -90; done
