export PATH=/opt/dotnet:$HOME/.dotnet:$PATH
T="dotnet test Tests/Relay.Sim.Tests -c Release --logger console;verbosity=detailed"
$T --filter "FullyQualifiedName~ReviewOracle.Wedges" 2>&1 | grep -E "wedge|hero \(|hero |rror|Passed|Failed" | cut -c1-420 | head -90
echo ==== OLD MARCH
python3 - <<'P'
p='Game/Packages/com.relay.core/Runtime/Sim/Loop/Stages/Lanes/LaneMarch.cs'
s=open(p).read(); a="                    path.Side = path.Side < 0 ? 1 : -1;\n"; assert s.count(a)==1
open(p,'w').write(s.replace(a,''))
P
$T --filter "FullyQualifiedName~ReviewOracle.Wedges" 2>&1 | grep -E "wedge|hero |rror" | cut -c1-420| head -90
