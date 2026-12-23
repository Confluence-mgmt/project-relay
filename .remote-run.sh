t(){ dotnet test $1 --filter "$2" 2>&1 | grep -E "error|Passed!|Failed|Assert|Expected|Actual|But was|^ *[a-zQ]+, [0-9]+| with it" | cut -c1-260 | sort | uniq | head -${3:-24}; }
t Tests/Relay.Sim.Tests "FullyQualifiedName~BuyingTests"
t Tests/Relay.Server.Tests "FullyQualifiedName~ServerSecrecyTests"
t Tests/Unity/Relay.Game.CloudTests "FullyQualifiedName~MatchShopTests"
