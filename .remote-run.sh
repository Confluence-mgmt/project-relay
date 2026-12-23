export PATH=/opt/dotnet:$PATH; rm -rf R; cat > /tmp/br.py <<"PY"
import subprocess,sys,os
S='Game/Packages/com.relay.core/Runtime/Sim/'
B=[
('fountain meets armor',S+'Loop/Stages/Economy/EconomyStage.cs','kind: HitKind.True, canBeBlocked','kind: HitKind.Physical, canBeBlocked'),
('units hit units harder',S+'Loop/Stages/Lanes/LaneStage.cs','EntityIds.IsHero(what.TargetId) && what.Damage','what.Damage'),
('the dead is level 1',S+'Loop/Stages/Economy/EconomyStage.cs','ForHero(victim.Level,','ForHero(1,'),
('the taker is level 1',S+'Loop/Stages/Economy/EconomyStage.cs','h.IsAlive, h.Level,','h.IsAlive, 1,'),
('later targets at level 1',S+'World/WorldState.cs','owner.DamageOf(shot.LaterAmount, shot.LaterDamage)','(shot.LaterDamage, owner.DamageOf(shot.LaterAmount, shot.LaterDamage).Kind)'),
('gate armor for minions too',S+'Stats/UnitGrowth.cs','EntityIds.IsHero(sourceId) ? GateArmor(tick, perMinute) : 0','GateArmor(tick, perMinute)'),
('gate ignores armor',S+'Lanes/StructureState.cs','LaneNumbers.UnescortedBp, armor)','LaneNumbers.UnescortedBp, 0)'),
('only the start of the level','Game/Packages/com.relay.protocol/Runtime/Protocol/Messages/OwnSnapshot.cs','cast, hero.Experience.Hundredths)','cast, 100 * StatTable.ExperienceForLevel[hero.Level - 1])'),
('level 1 in the table','Server/Relay.Server/ScoreSheet.cs','new FinalScore(world.Heroes[seat].Level','new FinalScore(1'),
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
        for proj,f in (('Sim','FullyQualifiedName~LevelTests|FullyQualifiedName~CombatTests'),('Protocol','FullyQualifiedName~Message'),('Server','FullyQualifiedName~ScoresTests')):
            if proj!=('Protocol' if 'protocol' in p else 'Server' if p.startswith('Server') else 'Sim'): continue
            r=subprocess.run(['dotnet','test',f'Tests/Relay.{proj}.Tests','--nologo','-p:Optimize=true']+(['--filter',f] if f else []),capture_output=True,text=True).stdout
            fails+=[l.split(' [')[0].split('Failed ')[1].replace('Relay.','') for l in r.split('\n') if l.startswith('  Failed ')]
            if 'error CS' in r: fails.append('COMPILE '+[l for l in r.split('\n') if 'error CS' in l][0][:200])
        print(n,name,'->',len(fails),'fail:',', '.join(sorted(set(x.split('.')[-1].split('(')[0] for x in fails))[:9]) or '*** NOT CAUGHT',flush=True)
    finally: open(p,'w').write(s)
PY
python3 /tmp/br.py
