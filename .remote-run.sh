V=Tests/Relay.Server.Tests/VisibilityTests.cs; P=Tests/Relay.Tools.Tests/ReplayPage/ReplayPageTests.cs
cp $V /tmp/v; cp $P /tmp/p
for i in 1 2 3 4 5 6 7 8; do
 sed "s/RandomStream(36, \"visibility\")/RandomStream($((36+i)), \"visibility\")/" /tmp/v > $V
 sed "s/Seed = 15, StartPlayers = 4, PracticeKit = true }, 15,/Seed = $((15+i)), StartPlayers = 4, PracticeKit = true }, $((15+i)),/" /tmp/p > $P
 echo "== +$i"
 dotnet test Tests/Relay.Server.Tests --nologo --filter Hidden_heroes_are_not_sent 2>&1 | grep -E "hidden [0-9]|^(Passed|Failed)!|error"
 dotnet test Tests/Relay.Tools.Tests --nologo --filter Shows_abilities 2>&1 | grep -E "^(Passed|Failed)!|error|Actual|line" 
done
