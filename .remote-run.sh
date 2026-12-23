dotnet test Tests/Relay.Sim.Tests --filter "NewHeroSpec|OneButton|SpecTable|ReplayTests|StateFields|WorldState" 2>&1 | grep -vE "^\s+at Sys|^$|->|^  Passed|Restored|xUnit" | cut -c1-300 | head -100
dotnet test Tests/Relay.Client.Tests --filter "NewSpec|Mystic|Leap" 2>&1 | grep -vE "^\s+at Sys|^$|->|^  Passed|Restored|xUnit" | cut -c1-300 | head -70
