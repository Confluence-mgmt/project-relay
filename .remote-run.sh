dotnet build -c Release -v q 2>&1 | grep -E " error " | sort -u | head
for p in Relay.Sim.Tests Relay.Protocol.Tests Relay.Client.Tests Relay.Server.Tests; do echo "== $p"; dotnet test -c Release --no-build --project Tests/$p 2>&1 | grep -vE "^\s+at |^$" | cut -c1-300 | tail -45; done
