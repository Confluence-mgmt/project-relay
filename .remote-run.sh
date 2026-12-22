set -e
dotnet build Tools/PingProbe -c Debug -p:Optimize=true -v q | grep -E "error|Elapsed" || true
P="dotnet Tools/PingProbe/bin/Debug/net10.0/PingProbe.dll"
$P switch 4000; $P switchh 4000; $P switch0 4000; $P fineh 6000
