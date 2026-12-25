cat > /tmp/b.py <<'P'
import subprocess
C='Game/Packages/com.relay.core/Runtime/Sim/'
B=[
('leftover never resets','Combat/CombatStage.cs','isUnbroken: windup.StartTick == hero.AttackReadyTick','isUnbroken: true'),
('leftover never kept','Combat/CombatStage.cs','isUnbroken: windup.StartTick == hero.AttackReadyTick','isUnbroken: false'),
('windup read at release','Combat/CombatStage.cs','if (world.Tick < windup.ReleaseTick) continue;','if (world.Tick < windup.StartTick + hero.WindupTicks) continue;'),
('period from the kit','World/HeroDef.cs','StatFormulas.BasicHundredths(sheet.Hero.BasicHundredths,','StatFormulas.BasicHundredths(100 * Basic.PeriodTicks,'),
('windup from the stats','World/HeroDef.cs','StatFormulas.WindupTicks(Basic.WindupTicks,','StatFormulas.WindupTicks(sheet.Hero.WindupTicks,'),
('haste on the running one','Casting/CastingStage.cs','state.NextChargeTick != 0 ? state.NextChargeTick : world.Tick + hero.CooldownTicksOf(ability)','world.Tick + hero.CooldownTicksOf(ability)'),
('no haste on the second charge','Casting/CastingStage.cs','state.NextChargeTick + hero.CooldownTicksOf(ability)','state.NextChargeTick + ability.CooldownTicks'),
('no pace in the checksum','World/HeroState.cs','            Pace.WriteTo(hasher);\n',''),
('no windup ticks in the checksum','World/AttackWindup.cs','            hasher.Add(Ticks);\n',''),
('walk from the kit','Combat/HeroEffects.cs','int own = hero.SpeedMmPerSec','int own = hero.Def.SpeedMmPerSec'),
('snapshot has the windup of the kit','../../../../../Game/Packages/com.relay.protocol/Runtime/Protocol/Messages/SnapshotMessage.cs','w.ReleaseTick)','w.StartTick + hero.Def.Basic.WindupTicks)'),
('client has the windup of the kit','../../../../../Game/Packages/com.relay.client/Runtime/Client/OwnHero.cs','windup.ReleaseTick - windup.StartTick)','hero.Def.Basic.WindupTicks)'),
('client draws the windup of the kit','../../../../../Game/Packages/com.relay.client/Runtime/Client/OwnHero.cs','start + w.Ticks)','start + Me.Def.Basic.WindupTicks)'),
('client keeps an old leftover','../../../../../Game/Packages/com.relay.client/Runtime/Client/OwnHero.cs','            hero.Pace = default;\n',''),
('CONTROL','World/HeroDef.cs','',''),
]
import os
for name,f,a,b in B:
    p=os.path.normpath(C+f); s=open(p).read()
    if a: assert s.count(a)==1,(name,s.count(a)); open(p,'w').write(s.replace(a,b))
    out=''
    for t in ('Sim','Client','Protocol'):
        out+=subprocess.run(f'dotnet test Tests/Relay.{t}.Tests --nologo -p:Optimize=true',shell=True,capture_output=True,text=True).stdout
    open(p,'w').write(s)
    bad=sorted({l.split('Tests.')[-1].split(' [')[0] for l in out.splitlines() if l.startswith('  Failed ')})
    print(name,'->','COMPILE' if 'error CS' in out else (len(bad),bad[:7]) if bad else 'SURVIVED',flush=True)
P
python3 /tmp/b.py
