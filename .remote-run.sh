for p in Relay.Sim.Tests Relay.Protocol.Tests Relay.Client.Tests Relay.Server.Tests; do echo "== $p"; dotnet test Tests/$p 2>&1 | grep -vE "^\s+at |^$|->|^  Passed" | cut -c1-300 | tail -80; done
