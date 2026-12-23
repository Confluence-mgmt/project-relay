dotnet test Tests/Relay.Sim.Tests --filter "NewHeroSpec|Vex|Mira" 2>&1 | grep -vE "^\s+at Sys|^$|->|^  Passed|Restored" | cut -c1-260 | head -150
