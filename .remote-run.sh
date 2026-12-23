#!/usr/bin/env bash
# deliberate breaks for T-116
export DOTNET_NOLOGO=1
C=Game/Packages/com.relay.client/Runtime/Client
F="FullyQualifiedName~Relay.Client.Tests"
run(){ # name file old new
  cp "$2" /tmp/keep.cs
  python3 - "$2" "$3" "$4" <<'P' || { echo "MUT $1: PATTERN MISSING"; return; }
import sys
p,o,n=sys.argv[1:]
s=open(p).read()
assert s.count(o)>=1
open(p,'w').write(s.replace(o,n,1))
P
  timeout 400 dotnet test Tests/Relay.Client.Tests --filter "$F" > /tmp/o.txt 2>&1
  echo "MUT $1: $(grep -E 'Passed!|Failed!|error CS' /tmp/o.txt | head -1)"
  grep -oE 'Failed Relay[A-Za-z.]*\.[A-Za-z_]+' /tmp/o.txt | sort | uniq -c | head -8
  cp /tmp/keep.cs "$2"
}
rm -f Tests/Relay.Client.Tests/Zz*.cs
dotnet test Tests/Relay.Client.Tests > /tmp/o.txt 2>&1; echo "BASE $(grep -E 'Passed!|Failed!' /tmp/o.txt)"
run half-tick $C/LeadClock.cs "- 0.5 + _frame / 2" "+ _frame / 2"
run no-frame $C/LeadClock.cs "- 0.5 + _frame / 2" "- 0.5"
run no-join-frame $C/LeadClock.cs "- 0.75 * _frame" ""
run no-join-fit $C/LeadClock.cs "bool fits = _isRoundTripKnown &&" "bool fits = false &&"
run believe-slow-join $C/LeadClock.cs "_isRoundTripKnown = ticks <= BelievedRoundTrip;" "_isRoundTripKnown = true;"
run one-order $C/LeadClock.cs "Orders = 24" "Orders = 1"
run many-orders $C/LeadClock.cs "Orders = 24" "Orders = 2400"
run no-drop $C/LeadClock.cs "while (Answered() is var (least, most) && least > most) _orders.Dequeue();" ""
run quickest-floor $C/LeadClock.cs "clock + Math.Max(quickest, ArrivalOf(quickest) - 0.5 + _frame / 2)" "clock + ArrivalOf(quickest) - 0.5 + _frame / 2"
run hitch-counts $C/LeadClock.cs "Math.Min(passed, LongestFrame)" "passed"
run sentat-every-step $C/OwnHero.cs "if (order.Sequence == 0) order.SentAt" "order.SentAt"
run to-plus-one $C/OwnHero.cs "earlier.Tick, snapshot.Tick);

" "earlier.Tick, snapshot.Tick + 1);

"
run from-tick0 $C/OwnHero.cs "is double sentAt && earlier?.Tick > 0" "is double sentAt && earlier != null"
run no-timer $C/MatchClient.cs "_nextPacket = now - _nextPacket" "if (_packet != null) _nextPacket = now - _nextPacket"
run waits-after-block $C/OwnHero.cs "? KeptCasts.WhyNoLonger(snapshot.Tick, through, held, stunned, disabled, state)" "? (stunned > through ? CastRefusalReason.Disabled : (CastRefusalReason?)null)"
