set -e
dotnet build Tools/PingProbe -c Debug -p:Optimize=true -v q | grep -E "error|Elapsed" || true
P="dotnet Tools/PingProbe/bin/Debug/net10.0/PingProbe.dll"
$P xk 4000 0 1 700000
