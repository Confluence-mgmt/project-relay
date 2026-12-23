cd R/arena; dotnet build -c Release 2>&1 | grep -E " error " | sort -u | head -5; A="dotnet bin/Release/net10.0/arena.dll"; S=0.2,0.5,0.8; H="J.iron/bruiser,J.kill/burst,B.vanguard/tank,B.warrior/war,K.hunter/speed,K.longbow/far"
for m in 6 15; do $A 400 $S 0 "$H|@$m" "$H|@$m" | cut -c1-160; done
for m in 6 10 15; do echo "TEAM $m"; K="seed=900000" $A team 12000 $S 0 "J.iron/bruiser,J.kill/burst|@$m" "B.vanguard/tank,B.warrior/war|@$m" "K.hunter/speed,K.longbow/far|@$m" | tail -n +3 | cut -c1-46; done
echo UPS; $A team 12000 $S 0 "J.iron.mountain/bruiser,J.iron.reversal/bruiser,J.kill.lunge/burst,J.kill.next/burst|@10" "B.vanguard.warcry/tank,B.vanguard.unbreakable/tank,B.warrior.splitter/war,B.warrior.relentless/war|@10" "K.hunter.twin/speed,K.hunter.trail/speed,K.longbow.nail/far,K.longbow.eagle/far|@10" | tail -n +3 | cut -c1-46
echo HUNTS; for h in 0 1 2 3; do K="h0=$h" $A team 6000 $S 0 "J.iron/bruiser,J.kill/burst|@10" "B.vanguard/tank,B.warrior/war|@10" "K.hunter/speed,K.longbow/far|@10" | grep K.hunter | cut -c1-46; done
echo BURST; K="worst=1" $A burst | sed 's/first hit.*//' ; $A burst | grep "K\." | sed 's/first hit.*//'
