set +e
dotnet test Tests/Relay.Tools.Tests -p:Optimize=true 2>&1 | grep -vE 'at (Xunit|System|Reflect|Invoke)|Determining|restored' | tail -100
dotnet test Tests/Unity/Relay.Game.CloudTests 2>&1 | grep -vE 'Determining|estored' | tail -30
