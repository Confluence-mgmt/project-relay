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

run no-longer-never $C/OwnHero.cs "KeptCasts.WhyNoLonger(through, held, stunned, disabled)" "(CastRefusalReason?)null"
run press-always-waits $C/OwnHero.cs "KeptCasts.WhyNot(kept.ReadTo, held, disabled, state)" "(CastRefusalReason?)null"
run held-block-holds $C/OwnHero.cs "KeptCasts.HeldUntil(hero, cast.Slot, cast.StartTick)" "cast.StartTick + 60"
run nothing-holds $C/OwnHero.cs "KeptCasts.HeldUntil(hero, cast.Slot, cast.StartTick)" "0"
