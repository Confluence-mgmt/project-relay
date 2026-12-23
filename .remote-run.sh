dotnet build Tools/PingProbe -c Debug -p:Optimize=true -v q | grep -E " error |Elapsed" || true
P="dotnet Tools/PingProbe/bin/Debug/net10.0/PingProbe.dll"
$P sweep0 3000 | cut -c1-330
for o in "" b c k bck d Q R E r QE bckd bckdQ bckdR bckdE bckdQRE bckdQREr; do OFF=$o $P case0 4000 1 2 | tail -1 | cut -c1-330; done
