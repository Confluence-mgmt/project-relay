python3 - 0 2 <<"X"
import subprocess,sys
S='Game/Packages/com.relay.core/Runtime/Sim/';C=S+'Combat/CombatStage.cs';W=S+'World/';E_=S+'Loop/Stages/Economy/EconomyStage.cs';P='Game/Packages/com.relay.protocol/Runtime/Protocol/Messages/';O='Game/Packages/com.relay.client/Runtime/Client/OwnHero.cs'
M=[('BASE',C,'Units grow with the match','Units grow  with the match','SCVP'),
('camp extra health off',C,'target.State.TakenBp / DamageFormula.FullBp), ExtraHealth(world, hit, UnitKind.Camp))','target.State.TakenBp / DamageFormula.FullBp), 0)','S'),
('gate armor never passed',C,'UnitGrowth.GateArmorAgainst(hit.SourceId, world.Tick)','0','S'),
('gate armor for minions too',S+'Stats/UnitGrowth.cs','EntityIds.IsHero(sourceId) ? GateArmor(tick, perMinute) : 0','GateArmor(tick, perMinute)','S'),
('later amount at level 1',W+'WorldState.cs','owner.DamageOf(shot.LaterAmount, shot.LaterDamage)','(shot.LaterDamage, owner.DamageOf(shot.LaterAmount, shot.LaterDamage).Kind)','S'),
('fountain meets armor',E_,'kind: HitKind.True, canBeBlocked','kind: HitKind.Physical, canBeBlocked','S'),
('worth of the dead always level 1',E_,'ForHero(victim.Level,','ForHero(1,','S'),
('taker level always 1',E_,'h.IsAlive, h.Level,','h.IsAlive, 1,','S'),
('units hit units harder',S+'Loop/Stages/Lanes/LaneStage.cs','EntityIds.IsHero(what.TargetId) && what.Damage','what.Damage','S'),
('own experience is only the level',P+'OwnSnapshot.cs','cast, hero.Experience.Hundredths)','cast, 100 * StatTable.ExperienceForLevel[hero.Level - 1])','VP'),
('final level wrong','Server/Relay.Server/ScoreSheet.cs','new FinalScore(world.Heroes[seat].Level','new FinalScore(1','V'),
]
F={'S':['Tests/Relay.Sim.Tests','--filter','FullyQualifiedName~Combat|FullyQualifiedName~Match|FullyQualifiedName~Stats|FullyQualifiedName~Heroes|FullyQualifiedName~Lanes'],'C':['Tests/Relay.Client.Tests'],'V':['Tests/Relay.Server.Tests','--filter','FullyQualifiedName~Scores'],'P':['Tests/Relay.Protocol.Tests']}
p,q=int(sys.argv[1]),int(sys.argv[2])
for n,(name,f,a,b,t) in enumerate(M):
    if n%q!=p: continue
    s=open(f).read()
    if s.count(a)<1: print('MUT',name,'NOT APPLIED',flush=True); continue
    open(f,'w').write(s.replace(a,b,1)); x=[];e=[];ok=0
    for k in t:
        o=subprocess.run(["timeout","-k","5","240","dotnet","test"]+F[k]+['-p:Optimize=true','--nologo'],capture_output=True,text=True).stdout
        e+=[l for l in o.splitlines() if 'error ' in l]; ok+=o.count('Passed!'); x+=['TIMED OUT'] if 'Passed!' not in o and 'Failed!' not in o and not e else []
        x+=[l.split(' [')[0].split('Failed ')[1].replace('Relay.','').replace('.Tests','')[:80] for l in o.splitlines() if l.startswith('  Failed ')]
    print('MUT',name,('COMPILE '+e[0][-150:]) if e else f'CAUGHT {len(x)}' if x else f'SURVIVED ok={ok}',x[:3],flush=True); open(f,'w').write(s)
X
