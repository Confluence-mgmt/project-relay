export PATH=/opt/dotnet:$HOME/.dotnet:$PATH
f=Tests/Relay.Sim.Tests/Heroes/Kite/KiteTests.cs; cp $f /tmp/k.cs
for s in 5 1 2 3 4 6 7 8 9 10 11 12; do sed "s/RandomWithCasts(5, ticks, AllSeats)/RandomWithCasts($s, ticks, AllSeats)/" /tmp/k.cs > $f; echo "seed $s"; dotnet test Tests/Relay.Sim.Tests --filter "KiteTests.Random_play_replays" 2>&1 | grep -E "Assert\.|Expected|Actual|KiteTests.cs:line|Fast on" | cut -c1-200; done
