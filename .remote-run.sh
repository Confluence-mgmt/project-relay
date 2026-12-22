set -e
dotnet build Tools/PingProbe -c Debug -p:Optimize=true -v q | grep -E "error|Elapsed" || true
P="dotnet Tools/PingProbe/bin/Debug/net10.0/PingProbe.dll"
$P equal 6000; $P equalh 3000; $P loss 3000; $P hand 3000; $P drop 4000
