export PATH=/opt/dotnet:$PATH; rm -rf R
cat > /tmp/br.py <<"PY"
import subprocess
S='Game/Packages/com.relay.core/Runtime/Sim/'; C='Game/Packages/com.relay.client/Runtime/Client/OwnHero.cs'
B=[('no haste on the next charge',S+'Casting/CastingStage.cs','state.NextChargeTick + hero.CooldownTicksOf(ability)','state.NextChargeTick + ability.CooldownTicks'),
('client forgets the pace',C,'hero.Pace = AttackPace.Of(own.PaceHundredths);',''),]
for n,f,a,b in B:
    o=open(f).read()
    if o.count(a)!=1: print(n,'NOT FOUND',o.count(a)); continue
    open(f,'w').write(o.replace(a,b)); out=''
    for p,x in (('Sim','AttackPace|FullyQualifiedName~World|FullyQualifiedName~Casting|FullyQualifiedName~BasicAttack'),('Client','PredictionTests')):
        r=subprocess.run(f'dotnet test Tests/Relay.{p}.Tests --nologo --filter "FullyQualifiedName~{x}"',shell=True,capture_output=True,text=True).stdout
        out+=' | '+' ; '.join(sorted({l.strip()[7:110] for l in r.splitlines() if l.startswith('  Failed ')})[:4])+(' BUILD ERROR' if 'error CS' in r else '')
    print(n,out,flush=True); open(f,'w').write(o)
PY
cp /tmp/T.sh /dev/null 2>/dev/null; python3 /tmp/br.py; dotnet test Tests/Relay.Sim.Tests --nologo --filter "FullyQualifiedName~AttackPace" 2>&1 | grep -A9 "Failed\|Passed!" | head -40; dotnet test Tests/Relay.Client.Tests --nologo --filter "FullyQualifiedName~PredictionTests" 2>&1 | grep -A9 "Failed\|Passed!" | head -40
