cd R/arena; dotnet build -c Release 2>&1 | grep -E " error " | sort -u | head -5; A="dotnet bin/Release/net10.0/arena.dll"; S=0.2,0.5,0.8
$A burst > /tmp/b.txt 2>&1; grep "Q alone" /tmp/b.txt | grep "K\." 
for m in 6 10; do echo "== parts @$m"; $A team 24000 $S 0 "J.iron/bruiser,J.iron/bigh,J.iron/axes,J.iron/coat,J.kill/burst,J.kill/mauls,J.kill/bigh,J.kill/axes|@$m" "B.vanguard/tank,B.vanguard/coat,B.vanguard/bigh,B.warrior/war,B.warrior/axes,B.warrior/bigh|@$m" "K.hunter/speed,K.hunter/ktwin,K.hunter/kmaul,K.longbow/far,K.longbow/kmaul,K.longbow/bigh|@$m" 2>&1 | cut -c1-47; done
for m in 6 10 15; do echo "== specs @$m"; $A team 12000 $S 0 "J.iron/bruiser,J.kill/burst|@$m" "B.vanguard/tank,B.warrior/war|@$m" "K.hunter/speed,K.longbow/far|@$m" 2>&1| cut -c1-47; done
for m in 6 10; do echo "== third item @$m"; $A team 12000 $S 0 "J.kill/burst,J.kill/burstdead|@$m" "B.vanguard/tank,B.warrior/war|@$m" "K.hunter/speed,K.longbow/far|@$m" 2>&1| cut -c1-47; done
