dotnet test Tests/Relay.Tools.Tests --filter "MiraBot" --logger "console;verbosity=detailed" 2>&1 | grep -vE "^\s+at " | cut -c1-300 | tail -40
dotnet test Tests/Relay.Sim.Tests --logger "console;verbosity=normal" 2>&1 | grep -vE "^\s+at |^  Passed" | cut -c1-300 | head -230
dotnet test Tests/Relay.Sim.Tests --no-build --filter "HeroRouteTests" --logger "console;verbosity=detailed" 2>&1 | grep -E "Mira|Kite|Jinwoo"
