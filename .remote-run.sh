dotnet build Tools/PingProbe -c Debug -p:Optimize=true -v q | grep -E " error |Elapsed" || true
P="dotnet Tools/PingProbe/bin/Debug/net10.0/PingProbe.dll"
$P script0 4000 | grep '|' | cut -c1-130
$P why0 3000 | grep -E "KICK a|^50|^same|^only|^20" | cut -c1-240
