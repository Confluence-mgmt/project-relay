t(){ dotnet test $1 ${2:+--filter "$2"} 2>&1 | grep -E " error |Passed!|Failed|Collection:|but was" | cut -c1-230 | sort | uniq | head -${3:-22}; }
echo "TRAIN-3 + T-144, as git joins them"; t Tests/Relay.Sim.Tests "FullyQualifiedName~Loop|FullyQualifiedName~Buying"; t Tests/Relay.Server.Tests; t Tests/Relay.Client.Tests
python3 - <<'P'
p='Game/Packages/com.relay.core/Runtime/Sim/World/TickData.cs'; s=open(p).read(); o="            Hits.Clear();\n"; assert o in s
open(p,'w').write(s.replace(o,o+"            ShopOrders.Clear();\n            ShopCommands.Clear();\n            ShopRefusals.Clear();\n",1))
P
echo "SHOP LISTS CLEARED, Marking still forgotten"; t Tests/Relay.Sim.Tests; t Tests/Relay.Server.Tests; t Tests/Relay.Client.Tests
