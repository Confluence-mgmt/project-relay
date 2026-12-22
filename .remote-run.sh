set -x
dotnet build Tools/Probe -c Release -v q 2>&1 | tail -3
P="dotnet Tools/Probe/bin/Release/net10.0/Probe.dll"
$P perf
$P cheat 6
$P odd
$P siege 80
