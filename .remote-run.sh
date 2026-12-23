set +e
for p in Tests/Relay.Sim.Tests Tests/Relay.Protocol.Tests Tests/Relay.Server.Tests Tests/Relay.Client.Tests; do [ -d $p ] || { echo missing $p; continue; }; echo "=== $p"; dotnet test $p -c Release 2>&1 | grep -vE '^\s+at |Determining|restored' | tail -${LINES_MAX:-120}; done
