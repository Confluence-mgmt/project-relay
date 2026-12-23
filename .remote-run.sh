dotnet build Tools/Probe -c Release -v q 2>&1 | grep -E "error|Elapsed" | head -5
P="dotnet Tools/Probe/bin/Release/net10.0/Probe.dll"
$P report 7700000 200
$P stats 7700000 200
$P report 123456789 200
$P report 7700000 200 strong regular | head -8
$P report 7700000 200 regular beginner | head -8
$P odd
dotnet build Tests/Relay.Tools.Tests -p:Optimize=true -v q 2>&1 | tail -2
export RELAY_MATCHES=200
dotnet test Tests/Relay.Tools.Tests --no-build --filter FullyQualifiedName~Matches --logger "console;verbosity=detailed" | grep -E "Passed|Failed|won|winner|%|rror"
