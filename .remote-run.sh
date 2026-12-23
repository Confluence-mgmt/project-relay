cd R/arena; dotnet build -c Release 2>&1 | grep -E " error " | sort -u | head -5; A="dotnet bin/Release/net10.0/arena.dll"; S=0.2,0.5,0.8
for m in 6 10 15; do echo "== specs @$m"; $A team 12000 $S 0 "J.iron/bruiser,J.kill/burst|@$m" "B.vanguard/tank,B.warrior/war|@$m" "K.hunter/speed,K.longbow/far|@$m" 2>&1| cut -c1-47; done; $A burst 2>&1 | grep "Q alone" | head -20
