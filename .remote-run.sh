set -e
dotnet build Tools/PingProbe -c Debug -p:Optimize=true -v q | grep -E "error|Elapsed" || true
P="dotnet Tools/PingProbe/bin/Debug/net10.0/PingProbe.dll"
$P unequal0 2000; $P equal0 1000; $P switch0 1000
