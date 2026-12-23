A="dotnet bin/Release/net10.0/arena.dll"
for m in ${M:-6 10 15}; do K="$1" $A team ${N:-4000} 0.2,0.5,0.8 0 "${J:-J.kill/burst,J.kill/crit,J.iron/iron,J.iron/bruiser}|@$m" "${B:-B.vanguard/tank,B.warrior/war}|@$m" "${Q:-K.hunter/speed,K.longbow/far}|@$m" | tail -n +3 | cut -c1-46 | awk -v m=$m '{printf "%s %s | ",$1,$2} END{print ""}'; done
