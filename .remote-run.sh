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

run no-uneven $C/LeadClock.cs "UnevenTicks = 0.75" "UnevenTicks = 0"
run very-uneven $C/LeadClock.cs "UnevenTicks = 0.75" "UnevenTicks = 5"
run keep-half-contradiction $C/LeadClock.cs "while (Contradiction() > 0)" "while (Contradiction() > UnevenTicks)"
run hitch-counts $C/LeadClock.cs "Math.Min(passed, LongestFrame)" "passed"
run recall-clears-always $C/OwnHero.cs "if (order.Verb != Verb.Recall || Told.RecallStartTick >= readFrom) _kept = null;" "_kept = null;"
run recall-never-clears $C/OwnHero.cs "order.Verb != Verb.Recall || Told.RecallStartTick >= readFrom" "order.Verb != Verb.Recall"
run recall-old-one-clears $C/OwnHero.cs "Told.RecallStartTick >= readFrom" "Told.RecallStartTick != null"
run no-timer $C/MatchClient.cs "_nextPacket = now - _nextPacket" "if (_packet != null) _nextPacket = now - _nextPacket"
run half-tick $C/LeadClock.cs "- 0.5 + _frame / 2" "+ _frame / 2"
