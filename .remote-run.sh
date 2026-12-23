export PATH=/opt/dotnet:$PATH; rm -rf R
cat > /tmp/br.py <<"PY"
import subprocess
S='Game/Packages/com.relay.core/Runtime/Sim/'; C='Game/Packages/com.relay.client/Runtime/Client/OwnHero.cs'
B=[('nothing left over',S+'Combat/CombatStage.cs','hero.Pace = pace;',''),
('left over after a pause',S+'Combat/CombatStage.cs','isUnbroken: windup.StartTick == hero.AttackReadyTick','isUnbroken: true'),
('windup changes under way',S+'Combat/CombatStage.cs','if (world.Tick < windup.ReleaseTick) continue;','if (world.Tick < windup.StartTick + hero.WindupTicks) continue;'),
('kit windup',S+'Combat/CombatStage.cs','world.Tick, hero.WindupTicks)','world.Tick, basicW)'.replace('basicW','hero.Def.Basic.WindupTicks')),
('no haste',S+'Casting/CastingStage.cs','world.Tick + hero.CooldownTicksOf(ability)','world.Tick + ability.CooldownTicks'),
('no haste on the next charge',S+'Casting/CastingStage.cs','state.NextChargeTick + hero.CooldownTicksOf(ability)','state.NextChargeTick + ability.CooldownTicks'),
('no boots',S+'Combat/HeroEffects.cs','int own = hero.SpeedMmPerSec','int own = hero.Def.SpeedMmPerSec'),
('client forgets the pace',C,'hero.Pace = AttackPace.Of(own.PaceHundredths);',''),
('client winds up as the kit',C,'windup.StartTick, windup.ReleaseTick - windup.StartTick)','windup.StartTick, hero.Def.Basic.WindupTicks)'),
('pace not hashed',S+'World/HeroState.cs','            Pace.WriteTo(hasher);\n','')]
for n,f,a,b in B:
    o=open(f).read()
    if o.count(a)!=1: print(n,'NOT FOUND',o.count(a)); continue
    open(f,'w').write(o.replace(a,b)); out=''
    for p,x in (('Sim','AttackPace|FullyQualifiedName~World|FullyQualifiedName~Casting|FullyQualifiedName~BasicAttack'),('Client','PredictionTests')):
        r=subprocess.run(f'dotnet test Tests/Relay.{p}.Tests --nologo --filter "FullyQualifiedName~{x}"',shell=True,capture_output=True,text=True).stdout
        out+=' | '+' ; '.join(sorted({l.strip()[7:110] for l in r.splitlines() if l.startswith('  Failed ')})[:4])+(' BUILD ERROR' if 'error CS' in r else '')
    print(n,out,flush=True); open(f,'w').write(o)
PY
python3 /tmp/br.py
