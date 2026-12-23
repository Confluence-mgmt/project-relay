export PATH=/opt/dotnet:$PATH; rm -rf R; cat > /tmp/br.py <<"PY"
import subprocess,sys,os
S='Game/Packages/com.relay.core/Runtime/Sim/'
B=[
('armor off for heroes',S+'Combat/CombatStage.cs','takenBp, target.ResistTo(hit.Kind));','takenBp, 0);'),
('block after armor (R117)',S+'Combat/CombatStage.cs','int stopped = StatFormulas.Damage(before, hit.AttackerBp, takenBp, 0);','int stopped = StatFormulas.Damage(before, hit.AttackerBp, takenBp, target.ResistTo(hit.Kind));'),
('magic is physical',S+'World/HeroState.cs','kind == HitKind.Physical ? StatKind.Armor : StatKind.MagicResist','StatKind.Armor'),
('true damage meets armor',S+'World/HeroState.cs','sheet == null || kind == HitKind.True ? 0','sheet == null ? 0'),
('minions meet the extra health',S+'Combat/CombatStage.cs','EntityIds.IsHero(hit.SourceId) ? UnitGrowth.ExtraHealthPercent(target, world.Tick) : 0;','UnitGrowth.ExtraHealthPercent(target, world.Tick);'),
('Smith returns as hard as he strikes',S+'Combat/CombatStage.cs','hit.Wave == WaveKind.Strike ? SmithWaves.StrikeBp : SmithWaves.ReturnBp','SmithWaves.StrikeBp'),
('level-up heals nothing',S+'World/HeroState.cs','            (Hp, HighestMaxHp) = StatFormulas.HealthAfterChange(Hp, HighestMaxHp, MaxHp);\n',''),
('ultimate stays locked',S+'World/HeroState.cs','ability.FromLevel > before && ability.FromLevel <= Level','ability.FromLevel > before && ability.FromLevel < Level'),
('every level refills buttons',S+'World/HeroState.cs','ability.FromLevel > before && ability.FromLevel <= Level','ability.FromLevel <= Level'),
('regeneration on every tick',S+'Loop/Stages/Economy/EconomyStage.cs','world.Tick % Simulation.TicksPerSecond == 0) hero.Hp','world.Tick % 2 == 0) hero.Hp'),
('the dead regenerate',S+'Loop/Stages/Economy/EconomyStage.cs','if (hero.IsAlive && world.Tick % Simulation','if (world.Tick % Simulation'),
('part in a takedown not counted',S+'Loop/Stages/Economy/EconomyStage.cs','h.EntityId == death.KillerId : tick.HadPart(victim.EntityId, h.EntityId)','h.EntityId == death.KillerId : h.EntityId == death.KillerId'),
('camp pays both in full',S+'Loop/Stages/Economy/EconomyStage.cs','killer.Seat] += ExperienceRules.ForCamp(isShared)','killer.Seat] += ExperienceRules.ForCamp(false)'),
('nobody told of the level',S+'Loop/Stages/Economy/EconomyStage.cs','if (hero.Gain(experience) > 0) tick','if (hero.Gain(experience) > 1) tick'),
('regeneration above the most',S+'Loop/Stages/Economy/EconomyStage.cs','hero.Hp = Math.Min(hero.MaxHp, hero.Hp + StatTable.HealthPerSecond)','hero.Hp = hero.Hp + StatTable.HealthPerSecond'),
('level not in the snapshot','Game/Packages/com.relay.client/Runtime/Client/OwnHero.cs','                hero.RaiseTo(seen.Level);\n',''),
('ember bites physically',S+'Loop/Stages/Camps/CampStage.cs','HitKind.Magic','HitKind.Physical'),
('kit may differ from its stats',S+'World/HeroDef.cs','CheckAgainst(','NoCheck('),
]
only=sys.argv[1:]
for n,(name,p,o,w) in enumerate(B):
    if only and str(n) not in only: continue
    s=open(p).read()
    if s.count(o)<1: print(n,name,'ANCHOR MISSING',flush=True); continue
    if name=='kit may differ from its stats': 
        i=s.find('CheckAgainst('); print(s[max(0,i-200):i+300]) if only else None
        continue
    open(p,'w').write(s.replace(o,w))
    try:
        fails=[]
        for proj,f in (('Sim',''),('Client','FullyQualifiedName~PredictionTests')):
            if ('com.relay.client' in p)!=(proj=='Client'): continue
            r=subprocess.run(['dotnet','test',f'Tests/Relay.{proj}.Tests','--nologo','-p:Optimize=true']+(['--filter',f] if f else []),capture_output=True,text=True).stdout
            fails+=[l.split(' [')[0].split('Failed ')[1].replace('Relay.','') for l in r.split('\n') if l.startswith('  Failed ')]
            if 'error CS' in r: fails.append('COMPILE '+[l for l in r.split('\n') if 'error CS' in l][0][:200])
        print(n,name,'->',len(fails),'fail:',', '.join(sorted(set(x.split('.')[-1].split('(')[0] for x in fails))[:9]) or '*** NOT CAUGHT',flush=True)
    finally: open(p,'w').write(s)
PY
python3 /tmp/br.py
