set +e
for p in Tests/Relay.Sim.Tests Tests/Relay.Protocol.Tests Tests/Relay.Server.Tests Tests/Relay.Client.Tests $EXTRA; do [ -d $p ] || { echo missing $p; continue; }; echo "=== $p"; dotnet test $p -p:Optimize=true 2>&1 | grep -vE 'at (Xunit|System|Reflect|Invoke)|Determining|restored' | tail -${LINES_MAX:-120}; done
echo "=== cloud"; dotnet test Tests/Unity/Relay.Game.CloudTests 2>&1 | grep -vE '^\s+at |Determining|estored' | tail -60
