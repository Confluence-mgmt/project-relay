cd R/arena; dotnet build -c Release 2>&1 | grep -E " error " | sort -u | head -5; A="dotnet bin/Release/net10.0/arena.dll"; S=0.2,0.5,0.8
$A burst 2>&1 | grep "Q alone" | head -14
for m in 6 10; do echo "== parts @$m"; $A team 24000 $S 0 "J.iron/bruiser,J.iron/bigh,J.kill/burst,J.kill/bigh,J.kill/axes,J.kill/mauls|@$m" "B.vanguard/tank,B.warrior/war|@$m" "K.hunter/speed,K.hunter/ktwin,K.longbow/far|@$m" 2>&1 | cut -c1-47; done
for m in 6 10 15; do echo "== specs @$m"; $A team 12000 $S 0 "J.iron/bruiser,J.kill/burst|@$m" "B.vanguard/tank,B.warrior/war|@$m" "K.hunter/speed,K.longbow/far|@$m" 2>&1| cut -c1-47; done
echo "== without ambush passive @6"; K="ambush.flat=0;ambush.pct=0;sash.sh=0" $A team 24000 $S 0 "J.iron/bruiser,J.kill/burst,J.kill/bigh|@6" "B.vanguard/tank,B.warrior/war|@6" "K.hunter/speed,K.longbow/far|@6" 2>&1 | cut -c1-47
