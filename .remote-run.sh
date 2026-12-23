python3 - 0 2 <<"X"
import subprocess,sys
S='Game/Packages/com.relay.core/Runtime/Sim/';C=S+'Combat/CombatStage.cs';W=S+'World/';E_=S+'Loop/Stages/Economy/EconomyStage.cs';P='Game/Packages/com.relay.protocol/Runtime/Protocol/Messages/';O='Game/Packages/com.relay.client/Runtime/Client/OwnHero.cs'
M=[('BASE',C,'Units grow with the match','Units grow  with the match','SCVP'),
('basic punch forgets level',C,'hit.TargetId' if 0 else 'windup.TargetId, hero.BasicDamage,','windup.TargetId, hero.Def.Basic.Damage,','S'),
('arrow forgets level',W+'WorldState.cs','targetId, owner.BasicDamage,','targetId, owner.Def.Basic.Damage,','S'),
('camp extra health off',C,'target.State.TakenBp / DamageFormula.FullBp), ExtraHealth(world, hit, UnitKind.Camp))','target.State.TakenBp / DamageFormula.FullBp), 0)','S'),
('gate armor never passed',C,'EntityIds.IsHero(hit.SourceId) ? UnitGrowth.GateArmor(world.Tick) : 0','0','S'),
('gate armor for minions too',C,'EntityIds.IsHero(hit.SourceId) ? UnitGrowth.GateArmor(world.Tick) : 0','UnitGrowth.GateArmor(world.Tick)','S'),
('execute by level 1 health',C,'(long)target.MaxHp * hit.ExecuteBelowBp','(long)target.Def.MaxHp * hit.ExecuteBelowBp','S'),
('smith by level 1 health',C,'OfHealth(target.MaxHp,','OfHealth(target.Def.MaxHp,','S'),
('brace not on damage',C,'int damage = StatFormulas.Damage(before, hit.AttackerBp, takenBp, target','int damage = StatFormulas.Damage(before, hit.AttackerBp, DamageFormula.FullBp, target','S'),
('later targets like first',S+'Projectiles/ProjectileStage.cs','shot.First : shot.Later','shot.First : shot.First','S'),
('later amount at level 1',W+'WorldState.cs','owner.DamageOf(shot.LaterAmount, shot.LaterDamage)','(shot.LaterDamage, owner.DamageOf(shot.LaterAmount, shot.LaterDamage).Kind)','S'),
('fountain meets armor',E_,'kind: HitKind.True, canBeBlocked','kind: HitKind.Physical, canBeBlocked','S'),
('experience not in checksum',W+'HeroState.cs','            Experience.WriteTo(hasher);\n','','S'),
('highest health not in checksum',W+'HeroState.cs','            hasher.Add(HighestMaxHp);\n','','S'),
('shot damage not in checksum',W+'Projectile.cs','            hasher.Add(First.Damage);\n','','S'),
('shot later kind not in checksum',W+'Projectile.cs','            hasher.Add((int)Later.Kind);\n','','S'),
('stats not in checksum',W+'HeroDef.cs','            hasher.Add(StatTable.NumberOf(Stats));\n','','S'),
('replay forgets stats',S+'Replay/ReplayFile.cs','writer.Signed(StatTable.NumberOf(def.Stats));','writer.Signed(0);','S'),
('replay swaps amounts',S+'Replay/ReplayFile.cs','writer.Signed((int)shot.LaterAmount);','writer.Signed((int)shot.Amount);','S'),
('last hit from afar gives none',E_,'victim == null ? h.EntityId == death.KillerId :','victim == null ? false :','S'),
('worth of the dead always level 1',E_,'ForHero(victim.Level,','ForHero(1,','S'),
('taker level always 1',E_,'h.IsAlive, h.Level,','h.IsAlive, 1,','S'),
('revive keeps old highest',W+'HeroState.cs','internal void Revive() => Hp = HighestMaxHp = MaxHp;','internal void Revive() => Hp = MaxHp;','S'),
('jump over level 3 no ult',W+'HeroState.cs','ability.FromLevel > before && ability.FromLevel <= Level','ability.FromLevel == Level','S'),
('camp bite does not grow',S+'Loop/Stages/Camps/CampStage.cs','what.HeroId, UnitGrowth.DamageToHero(UnitKind.Camp, what.Damage, world.Tick)','what.HeroId, what.Damage','S'),
('units hit units harder',S+'Loop/Stages/Lanes/LaneStage.cs','EntityIds.IsHero(what.TargetId) && what.Damage','what.Damage','S'),
('camp bolt belongs to armor at level',S+'Loop/Stages/Camps/CampStage.cs','new ShotDef(0, UnitGrowth.DamageToHero(UnitKind.Camp, what.Damage, world.Tick)','new ShotDef(0, what.Damage','S'),
('enemy level told to all','Server/Relay.Server/TeamView.cs','case MatchEventKind.LevelReached: return Sees(e.UnitId);','case MatchEventKind.LevelReached: return true;','V'),
('own experience is only the level',P+'OwnSnapshot.cs','cast, hero.Experience.Hundredths)','cast, 100 * StatTable.ExperienceForLevel[hero.Level - 1])','VP'),
('client raises only itself',O,'                hero.RaiseTo(seen.Level);','                if (hero.Seat == _seat) hero.RaiseTo(seen.Level);','C'),
('client keeps a locked button',O,' || snapshot.Own!.Abilities[(int)slot].IsLocked','','C'),
('server lets the locked button',S+'Casting/CastingStage.cs','if (hero.Abilities[(int)order.Slot].IsLocked) return','if (false) return','S'),
('final level wrong','Server/Relay.Server/ScoreSheet.cs','new FinalScore(world.Heroes[seat].Level','new FinalScore(1','V'),
('shoulder by first value',S+'Casting/Dashes.cs','heroes[met].EntityId, damage,','heroes[met].EntityId, hit.Damage,','S'),
]
F={'S':['Tests/Relay.Sim.Tests','--filter','FullyQualifiedName!~Bots'],'C':['Tests/Relay.Client.Tests'],'V':['Tests/Relay.Server.Tests'],'P':['Tests/Relay.Protocol.Tests']}
p,q=int(sys.argv[1]),int(sys.argv[2])
for n,(name,f,a,b,t) in enumerate(M):
    if n%2!=1 or (n//2)%q!=p: continue
    s=open(f).read()
    if s.count(a)<1: print('MUT',name,'NOT APPLIED',flush=True); continue
    open(f,'w').write(s.replace(a,b,1)); x=[];e=[];ok=0
    for k in t:
        o=subprocess.run(["timeout","-k","5","240","dotnet","test"]+F[k]+['-p:Optimize=true','--nologo'],capture_output=True,text=True).stdout
        e+=[l for l in o.splitlines() if 'error ' in l]; ok+=o.count('Passed!'); x+=['TIMED OUT'] if 'Passed!' not in o and 'Failed!' not in o and not e else []
        x+=[l.split(' [')[0].split('Failed ')[1].replace('Relay.','').replace('.Tests','')[:80] for l in o.splitlines() if l.startswith('  Failed ')]
    print('MUT',name,('COMPILE '+e[0][-150:]) if e else f'CAUGHT {len(x)}' if x else f'SURVIVED ok={ok}',x[:3],flush=True); open(f,'w').write(s)
X
