cd R/arena; dotnet build -c Release 2>&1 | grep -E " error " | sort -u | head -5; A="dotnet bin/Release/net10.0/arena.dll"; S=0.2,0.5,0.8
for m in 6 10; do echo "PARTS $m"; K="seed=700000" $A team 24000 $S 0 "J.kill/burst,J.kill/pkill,J.kill/spikes,J.iron/bruiser,J.iron/mix,J.iron/piron,J.iron/hearts|@$m" "B.vanguard/tank,B.vanguard/pbraum,B.vanguard/hearts,B.warrior/war,B.warrior/pwar,B.warrior/warspikes,B.warrior/hearts|@$m" "K.hunter/speed,K.hunter/kspikes,K.hunter/pkite,K.longbow/far,K.longbow/kspikes,K.longbow/plong|@$m" | tail -n +3 | cut -c1-46; done
echo BUILDS; $A team 12000 $S 0 "J.iron/bruiser,J.iron/tank,J.iron/ad,J.kill/burst,J.kill/crit,J.kill/antitank|@10" "B.vanguard/tank,B.vanguard/bruiser,B.warrior/war,B.warrior/tank,B.warrior/ad|@10" "K.hunter/speed,K.hunter/life,K.hunter/safe,K.longbow/far,K.longbow/speed,K.longbow/antitank|@10" | tail -n +3 | cut -c1-46
$A 300 $S 0 "K/speed,K/life,K/antitank,K/safe,K/far|@10" "J/bruiser,J/burst,K/speed|@10" | cut -c1-120


