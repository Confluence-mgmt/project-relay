export RELAY_MATCHES=200 RELAY_FROM=86000
S=Game/Packages/com.relay.core/Runtime/Sim/Bots/Whole/BotSkill.cs
t() { dotnet test Tests/Relay.Sim.Tests -c Release --nologo --filter "FullyQualifiedName~Beginner_can" --logger "console;verbosity=detailed" 2>&1 | grep -E "error|foes died|alone:" | sort -u | cut -c1-200; }
v() { python3 - "$@" <<'P'
import re,sys
f='Game/Packages/com.relay.core/Runtime/Sim/Bots/Whole/BotSkill.cs'; s=open('/tmp/s').read()
a=s.index('new BotSkill("beginner"'); b=s.index(';',a); t=s[a:b]
for p in sys.argv[1:]:
    k,x=p.split('='); t,n=re.subn(k+r': \d+',f'{k}: {x}',t); assert n==1,k
open(f,'w').write(s[:a]+t+s[b:])
P
echo "== $*"; t; }
cp $S /tmp/s
echo now; t
v slipPercent=56 fidgetPercent=52 lastHitErrorHp=150
v slipPercent=56 fidgetPercent=52 lastHitErrorHp=150 latePlanPercent=20 restTicks=210
v latePlanPercent=15
v slipPercent=58 fidgetPercent=55 lastHitErrorHp=160 latePlanPercent=15 restTicks=225 pressPercent=20 aimErrorDegrees=24
git fetch -q --depth 1 origin main; rm -rf Game Tests/Relay.Sim.Tests; git checkout FETCH_HEAD -- Game Tests/Relay.Sim.Tests; echo main; t
