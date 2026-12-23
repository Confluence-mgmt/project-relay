cd R/arena; dotnet build -c Release 2>&1 | grep -E " error " | sort -u | head -5; A="dotnet bin/Release/net10.0/arena.dll"; S=0.2,0.5,0.8
$A burst | grep -v "20%"; K="worst=1" $A burst
for m in 6 10; do echo "PARTS $m"
J1="J.kill/burst,J.kill/b.haste+p.ad+p.ad+p.ad+p.hp+p.hp,J.kill/b.haste+p.hp+p.hp+p.hp+p.hp+p.hp,J.kill/b.haste+p.ad+p.ad+p.ad+p.ad+p.ad"
J2="J.iron/bruiser,J.iron/b.armor+p.hp+p.ar+p.hp+p.ar+p.hp,J.iron/b.armor+p.ar+p.ar+p.ar+p.hp+p.hp,J.iron/hearts,J.iron/mix"; BR=1
B="B.vanguard/tank,B.vanguard/b.armor+p.hp+p.ar+p.ar+p.hp+p.ar,B.vanguard/hearts,B.warrior/war,B.warrior/hearts,B.warrior/b.armor+p.hp+p.hp+p.ar+p.hp+p.ar,B.warrior/pwar"
KK="K.hunter/speed,K.hunter/pkite,K.hunter/b.as+p.hp+p.hp+p.ad+p.ad+p.hp,K.longbow/far,K.longbow/kspikes,K.longbow/b.as+p.hp+p.hp+p.ad+p.ad+p.hp"
s(){ echo "$1" | sed "s/,/,/g"; }
K="seed=5200000" $A team 30000 $S 0 "$J1,$J2|@$m" "$B|@$m" "$KK|@$m" | tail -n +3 | cut -c1-70; done
