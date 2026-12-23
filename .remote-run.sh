dotnet build Relay.slnx -v q 2>&1 | grep -E "error" | sort -u | cut -c60-400 | head -30
(dotnet test Tests/Relay.Sim.Tests --no-build 2>&1 | grep -vE "^\s+at |^  Passed" | cut -c1-300 | head -230 > /tmp/sim.txt) &
for p in Tests/Relay.Protocol.Tests Tests/Unity/Relay.Game.CloudTests Tests/Relay.Architecture.Tests Tests/Relay.Client.Tests; do dotnet test $p --no-build 2>&1 | grep -vE "^\s+at |^  Passed" | cut -c1-300 | tail -60; done
dotnet test Tests/Relay.Server.Tests --no-build --filter "Mystic|Snapshot" 2>&1 | grep -vE "^  Passed" | cut -c1-300 | tail -40
wait; cat /tmp/sim.txt
