set -e
dotnet build Tools/PingProbe -c Debug -p:Optimize=true -v q | grep -E "error|Elapsed" || true
P="dotnet Tools/PingProbe/bin/Debug/net10.0/PingProbe.dll"
$P xmode 3000 0 1 700000; $P xone 3000 0 1 700000
