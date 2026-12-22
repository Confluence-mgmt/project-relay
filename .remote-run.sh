dotnet build Tools/Probe -c Release -v q 2>&1 | tail -3
P="dotnet Tools/Probe/bin/Release/net10.0/Probe.dll"
$P odd; $P siege 80
$P report 1 200 strong | head -14
$P report 1 200 beginner | head -14
$P report 1 200 strong regular | head -8
$P report 1 200 regular beginner | head -8
