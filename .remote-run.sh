export PATH=/opt/dotnet:$HOME/.dotnet:$PATH
dotnet test Tests/Relay.Sim.Tests --filter "TmpSeed|Random_play_replays|T19_same" --logger "console;verbosity=normal" 2>&1 | grep -E "^  (Failed|Passed) |error|Expected|Actual" | cut -c1-200
