dotnet build Tools/PingProbe -c Debug -p:Optimize=true -v q | grep -E " error |Elapsed" || true
P="dotnet Tools/PingProbe/bin/Debug/net10.0/PingProbe.dll"
echo punch and guard; OFF=QREdr $P late0 4000 | grep "a guards" | cut -c1-330
echo everything; $P late0 4000 | grep "a guards" | cut -c1-120
