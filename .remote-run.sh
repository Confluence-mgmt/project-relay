set -x
dotnet build Tools/Probe -c Release -v q 2>&1 | tail -3
P="dotnet Tools/Probe/bin/Release/net10.0/Probe.dll"
$P report 1 200
$P stats 1 200
$P report 500000 200
$P stats 500000 200
