dotnet build Tools/PingProbe -c Debug -p:Optimize=true -v q | grep -E " error |Elapsed" || true
P="dotnet Tools/PingProbe/bin/Debug/net10.0/PingProbe.dll"
for k in 0 1; do for s in 6 9; do echo "--- pair $k seed $s"; TRACE=$s OFF=QREdr $P pair0 $s $k 99 | grep -E "^   [25]0 vs" | sed -E 's/ hp far 0//;s/^.*: //' | head -90 | paste -d'|' - - - ; done; done
echo script against person, punch and guard only
OFF=QREdr $P script0 3000 0 1 | grep -E "machine at" | cut -c1-110
for w in 0 2 4 6; do echo wobble $w; OFF=QREdr WOB=$w $P pair0 4000 1 2 | grep vs | cut -c1-110;  WOB=$w $P pair0 4000 1 2 | grep vs | cut -c1-110; done
