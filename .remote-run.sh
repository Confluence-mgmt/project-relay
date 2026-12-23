python3 - <<'P'
f='Tests/Relay.Client.Tests/SmallServer.cs'; s=open(f).read()
a='            foreach (var refused in tick.CastRefusals) _down.Add((Now + _oneWayMs, new OrderRefusedMessage(refused.Sequence, OrderRefusedMessage.ReasonOf(refused.Reason))));'
assert s.count(a)==1
s=s.replace(a,'''            foreach (var refused in tick.CastRefusals)
            {
                if (Refusals == "never") continue;
                var no = new OrderRefusedMessage(refused.Sequence, OrderRefusedMessage.ReasonOf(refused.Reason));
                _down.Add((Now + _oneWayMs + (Refusals == "late" ? 150 : 0), no));
                if (Refusals == "twice") _down.Add((Now + _oneWayMs + 200, no));
            }''').replace('        public bool IsSilent { get; set; }','        public bool IsSilent { get; set; }\n        public string Refusals { get; set; } = "ontime";')
open(f,'w').write(s)
P
O=Game/Packages/com.relay.client/Runtime/Client/OwnHero.cs; cp $O /tmp/o.cs
t() { dotnet test Tests/Relay.Client.Tests -p:Optimize=true --nologo --filter "$1" 2>&1; }
rm -f /tmp/zz.txt; t "FullyQualifiedName~ZzRefused" | grep -aE "error|Passed!|Failed!|Message|Exception" | sort -u | head; echo "=== with the fix"; cat /tmp/zz.txt
sed -i 's/            if (order.IsRefused) return;//' $O; rm -f /tmp/zz.txt; t "FullyQualifiedName~ZzRefused" >/dev/null; echo "=== without"; grep -vE "ghosts 0 .*missing 0, snaps 0.*hanging 0, apart 0" /tmp/zz.txt; cp /tmp/o.cs $O
R="FullyQualifiedName~RefusedPressTests|FullyQualifiedName~PredictionTests"
m() { python3 - "$2" "$3" "$4" <<'P'
import sys
f=sys.argv[3]; s=open(f).read(); assert s.count(sys.argv[1])==1, s.count(sys.argv[1]); open(f,'w').write(s.replace(sys.argv[1],sys.argv[2]))
P
echo "BREAK $1: $(t "$R" | grep -aE 'error|^ +Failed ' | sort -u | sed 's/\[.*//' | cut -c1-140 | tr '\n' ';')"; git checkout -q -- Game; }
m read-ignores "            if (order.IsRefused) return;" "" $O
m kept-not-cleared "            if (_kept?.Order.Sequence == refused.Sequence) _kept = null;" "" $O
m older-ones-too "if (order.Sequence == refused.Sequence) order.IsRefused = true;" "if (order.Sequence >= refused.Sequence) order.IsRefused = true;" $O
m stun-forgotten "? KeptCasts.WhyNoLonger(through, held, stunned, disabled)" "? KeptCasts.WhyNoLonger(through, held, 0, 0)" $O
m stop-is-ignored "if (order.Verb != Verb.Recall || Told.RecallStartTick >= readFrom) _kept = null;" "" $O
echo "none: $(t "$R" | grep -aE 'Passed!|Failed!')"
