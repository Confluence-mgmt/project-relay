export PATH=/opt/dotnet:$HOME/.dotnet:$PATH
t(){ dotnet test $1 --filter "$2" 2>&1 | grep -E "error|^  Failed|^   [A-Za-z(]|Expected|Actual|Failed!|Passed!|cs:line|But was" | grep -v "xUnit\|System\.\|InvokeStub" | cut -c1-260 | awk '!a[$0]++' | head -40; }
t Tests/Relay.Protocol.Tests "FullyQualifiedName~Message" & 
wait
t Tests/Relay.Server.Tests "FullyQualifiedName~Secrecy|FullyQualifiedName~Scores|FullyQualifiedName~SnapshotSize"
t Tests/Relay.Client.Tests "FullyQualifiedName~ShopClient"
t Tests/Unity/Relay.Game.CloudTests "FullyQualifiedName~Shop"
t Tests/Relay.Sim.Tests "FullyQualifiedName~BuyingTests|FullyQualifiedName~BotShopping|FullyQualifiedName~EndingTests|FullyQualifiedName~CombatTests"
