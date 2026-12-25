S=Game/Packages/com.relay.core/Runtime/Sim; O=Game/Packages/com.relay.client/Runtime/Client/OwnHero.cs
m(){ cp "$2" /tmp/k; python3 - "$2" "$3" "$4" <<'P' || { echo "MUT $1: PATTERN MISSING"; return; }
import sys
p,o,n=sys.argv[1:]; s=open(p).read(); assert o in s; open(p,'w').write(s.replace(o,n,1))
P
  echo "MUT $1:"; for d in $5; do dotnet test Tests/$d ${6:+--filter "$6"} > /tmp/o 2>&1; grep -E " error |Passed!|Failed!" /tmp/o | cut -c1-150 | head -2; grep -oE "Failed Relay[A-Za-z.]*\.[A-Za-z_]+" /tmp/o | sort | uniq -c | head -4; done; cp /tmp/k "$2"; }
L="FullyQualifiedName~Loop|FullyQualifiedName~World|FullyQualifiedName~Movement|FullyQualifiedName~Casting|FullyQualifiedName~Rampart|FullyQualifiedName~Match"
A="Relay.Sim.Tests Relay.Server.Tests"
for l in SmithOrders SmithCommands Claiming SmithEvents Pushed PutAside Deaths Takedowns Announcements; do m "no $l.Clear" $S/World/TickData.cs "            $l.Clear();
" "" "$A" ""; done
