cd R/arena; dotnet build -c Release 2>&1 | grep -E " error " | sort -u | head -5; A="dotnet bin/Release/net10.0/arena.dll"; S=0.2,0.5,0.8
for m in 6; do for sd in 200000 300000; do K="seed=$sd" $A team 9000 $S 0 "J.iron/bruiser,J.iron/mix|@$m" "B.vanguard/tank,B.warrior/war,B.warrior/warspikes|@$m" "K.hunter/speed,K.hunter/kspikes,K.longbow/far,K.longbow/kspikes|@$m" | cut -c1-46; done; done
