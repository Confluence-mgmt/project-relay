dotnet build Tools/Probe -c Release -v q 2>&1 | grep -E "error|Elapsed" | head -5
P="dotnet Tools/Probe/bin/Release/net10.0/Probe.dll"
$P perf
$P cheat 12
$P assault 3300000 200
$P marks 7700000 200
$P marks 6600 200
for s in 3300001 3300002 3300003; do $P watch $s; done
