export PATH=/opt/dotnet:$HOME/.dotnet:$PATH
T="dotnet test Tests/Relay.Sim.Tests -c Release --logger console;verbosity=detailed"
$T --filter "FullyQualifiedName~ReviewOracle" 2>&1 | grep -E "wedge|siege|mirror|alone|phase|ticks=|hero \(|rror|Passed|Failed" | cut -c1-900
$T --filter "FullyQualifiedName!~ReviewOracle&(FullyQualifiedName~Tests.Lanes|FullyQualifiedName~Tests.Match)" 2>&1 | grep -E "Failed|Total tests|     Passed"
F=Game/Packages/com.relay.core/Runtime/Sim/Loop/Stages/Lanes/LaneMarch.cs; cp $F /tmp/F
echo ==== WITHOUT side = 0
sed -i '/^                    side = 0;$/d' $F
$T --filter "FullyQualifiedName!~ReviewOracle&FullyQualifiedName~Tests.Lanes" 2>&1 | grep -E "Failed |rror CS"
echo ==== BEFORE THE TICKET
sed -i '/^                    path.Side = path.Side < 0 ? 1 : -1;$/d' $F
$T --filter "FullyQualifiedName~ReviewOracle.Siege|FullyQualifiedName~ReviewOracle.Wedges" 2>&1 | grep -E "wedge|siege|hero \(|rror" | cut -c1-900
