C=Game/Packages/com.relay.client/Runtime/Client
t(){ dotnet test Tests/Relay.Client.Tests --filter "$1" 2>&1 | grep -E "error|Passed!|Failed|^ *match " | cut -c1-260 | head -14; }
m(){ cp $C/OwnHero.cs /tmp/k; python3 - "$2" "$3" <<'P'
import sys
p='Game/Packages/com.relay.client/Runtime/Client/OwnHero.cs'; s=open(p).read(); assert sys.argv[1] in s; open(p,'w').write(s.replace(sys.argv[1],sys.argv[2],1))
P
echo "BREAK $1"; t "FullyQualifiedName~RefusedPress"; cp /tmp/k $C/OwnHero.cs; }
echo ALL; t "FullyQualifiedName~Relay"
m no-memory "order.IsRefused = true" "order.IsRefused = false"
m memory-not-read "if (order.IsRefused) return;" ""
m wrong-number "order.Sequence == refused.Sequence" "order.Sequence >= refused.Sequence"
m late-refusal-ignored "if (_kept?.Order.Sequence == refused.Sequence) _kept = null;" ""
m stun-forgotten "KeptCasts.WhyNoLonger(through, held, stunned, disabled)" "(CastRefusalReason?)null"
