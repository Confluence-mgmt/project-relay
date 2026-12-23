cd R/arena; dotnet build -c Release 2>&1 | grep -E " error |Warn|Elapsed" | sort -u | head -5; A="dotnet bin/Release/net10.0/arena.dll"; S=0.2,0.5,0.8
$A burst
for m in 10; do K="seed=70000" $A team 8000 $S 0 "J.iron/bruiser,J.kill/burst|@$m" "B.vanguard/tank,B.warrior/war|@$m" "K.hunter/speed,K.longbow/far|@$m" | cut -c1-46; done
echo PARTS; for m in 6 10; do K="seed=90000" $A team 9000 $S 0 "J.kill/burst,J.kill/spikes,J.kill/ambspikes,J.iron/bruiser,J.iron/mix,J.iron/nethearts|@$m" "B.vanguard/tank,B.vanguard/hearts,B.vanguard/netmix,B.warrior/war,B.warrior/warspikes,B.warrior/wargrudge|@$m" "K.hunter/speed,K.hunter/kspikes,K.hunter/kmix,K.longbow/far,K.longbow/kspikes,K.longbow/dspikes|@$m" | cut -c1-46; done
echo DUELS; K="seed=50000" $A 300 $S 0 "J.kill/burst,J.kill/spikes,K.longbow/far,K.longbow/kspikes,B.warrior/war,B.warrior/warspikes|@6" "J.kill/burst,J.iron/bruiser,B.warrior/war,K.hunter/speed,K.longbow/far|@6"
