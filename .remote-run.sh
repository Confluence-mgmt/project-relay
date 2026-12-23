dotnet build Tools/PingProbe -c Debug -p:Optimize=true -v q | grep -E " error |Elapsed" || true
P="dotnet Tools/PingProbe/bin/Debug/net10.0/PingProbe.dll"
$P why0 4000 | cut -c1-420
