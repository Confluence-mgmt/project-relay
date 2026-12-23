export PATH=/opt/dotnet:$HOME/.dotnet:$PATH
cat > /tmp/b.py <<'PYEND'
import subprocess,re
S='Game/Packages/com.relay.core/Runtime/Sim/'
C=S+'Camps/CampState.cs';N=S+'Camps/CampNumbers.cs';G=S+'Loop/Stages/Camps/CampStage.cs';K=S+'Combat/CombatStage.cs'
B=[
('ring 4001',N,'LeashMm = 4_000','LeashMm = 4_001'),('patience 31',N,'PatienceTicks = Simulation.TicksPerSecond','PatienceTicks = Simulation.TicksPerSecond + 1'),
('calm down 59',N,'CalmDownTicks = 2 * Simulation.TicksPerSecond','CalmDownTicks = 2 * Simulation.TicksPerSecond - 1'),
('kneel 59',N,'KneelTicks = 2 * Simulation.TicksPerSecond','KneelTicks = 2 * Simulation.TicksPerSecond - 1'),('recover 14',N,'RecoverTicks = 15','RecoverTicks = 14'),
('fang lands 2801',N,'landMm: 2_800','landMm: 2_801'),('fang starts 2201',N,'60, 2_200','60, 2_201'),
('patience refills at once',C,'if (HeldTicks == CampNumbers.CalmDownTicks) Patience','Patience'),
('patience never refills',C,'            if (HeldTicks == CampNumbers.CalmDownTicks) Patience = CampNumbers.PatienceTicks;\n',''),
('held not reset',C,'                HeldTicks = 0;\n                Patience--;','                Patience--;'),
('patience runs on the knees',C,'                Forget(tick);\n                if (tick < UpTick) return null;','                Forget(tick);\n                if (tick < UpTick) { Patience = System.Math.Max(1, Patience - 1); return null; }'),
('break while telling keeps tell',C,'            next.Tell = null;\n            next.UpTick','            next.UpTick'),
('break extends',C,'if (Mode != CampMode.Fighting) return this;','if (Mode != CampMode.Fighting && Mode != CampMode.Kneeling) return this;'),
('break any mode',C,'if (Mode != CampMode.Fighting) return this;',''),
('ready not later',C,'next.ReadyTick = Math.Max(ReadyTick, next.UpTick.Value + CampNumbers.RecoverTicks);',''),
('ready always reset',C,'Math.Max(ReadyTick, next.UpTick.Value + CampNumbers.RecoverTicks)','next.UpTick.Value + CampNumbers.RecoverTicks'),
('tie to lowest id',C,'int right = hero.Id == TargetId ? 2 : IsIntruder(hero.Id) ? 1 : 0;','int right = 0;'),
('tie to the owner',C,'IsIntruder(hero.Id) ? 1 : 0','IsIntruder(hero.Id) ? 0 : 1'),
('tie forgets target',C,'hero.Id == TargetId ? 2 : ',''),
('tie favours blue',C,'Crossroads.TeamOf(heroId - EntityIds.FirstHero) == Team.Blue != Home.X < 0','heroId <= 3'),
('dead is bitten',C,'if (prey.Id != tell.HeroId || !prey.IsAlive) continue;','if (prey.Id != tell.HeroId) continue;'),
('bite at the new target',C,'if (prey.Id != tell.HeroId || !prey.IsAlive) continue;','if (prey.Id != TargetId || !prey.IsAlive) continue;'),
('bolt aims at the start',C,'Direction.TryFrom(prey.Place - place,','Direction.TryFrom(prey.Place - tell.Place,'),
('walks in the tell',C,'if (Tell.HasValue || !(target','if (!(target'),
('hurt on the way home',C,'CanBeHurt => Mode == CampMode.Calm','CanBeHurt => Mode == CampMode.Returning || Mode == CampMode.Calm'),
('hits from anywhere',K,'world.FindHero(hit.SourceId) is HeroState hero && camp.IsInRing(hero.Position);','world.FindHero(hit.SourceId) is HeroState;'),
('dead shooter does nothing',K,'HeroState hero && camp.IsInRing','HeroState hero && hero.IsAlive && camp.IsInRing'),
('ring around the camp',K,'camp.IsInRing(hero.Position);','Ranges.InRange(world.Camps[hit.TargetId - EntityIds.FirstCamp].Place, hero.Position, CampNumbers.LeashMm);'),
('share of the kill from outside',K,' || !HurtsCamp(world, dead.State, hit)) continue;',') continue;'),
('no double damage',K,'(int)((long)hit.CampBp * target.State.TakenBp / DamageFormula.FullBp)','hit.CampBp'),
('break before the hits',K,'            BreakCamps(world, tick);\n        }','        }'),
('archer shoots from outside',K,'.State.IsInRing(hero.Position)) inRange = false;','.State.IsInRing(hero.Position)) { }'),
('miss not told',G,'                    tick.AddEvent(world, SimEventKind.Miss, camp.CastId, camp.Id, what.HeroId);\n',''),
('stopped tell not told',G,'                case CampEventKind.TellStopped:\n                    StopTell(world, tick, camp, wasTelling);\n','                case CampEventKind.TellStopped:\n'),
('braum 140',S+'Heroes/Braum/BraumKit.cs','campBp: 18_000','campBp: 14_000'),
('kneeling not on the wire','Game/Packages/com.relay.protocol/Runtime/Protocol/Messages/UnitSnapshot.cs','ModeBits = 3','ModeBits = 2'),
('tell at whom not named','Server/Relay.Server/TeamView.cs','new UnitAttack(Name(tell.HeroId), tell.LandTick)','new UnitAttack(EntityIds.None, tell.LandTick)'),
]
for f in ('UpTick','Patience','HeldTicks'):
    B.append((f+' not in checksum',C,{'UpTick':'            WriteTo(hasher, UpTick);\n','Patience':'            hasher.Add(Patience);\n','HeldTicks':'            hasher.Add(HeldTicks);\n'}[f],''))
subprocess.run('dotnet build Tests/Relay.Sim.Tests && dotnet build Tests/Relay.Server.Tests && dotnet build Tests/Relay.Protocol.Tests',shell=True,capture_output=True)
for name,p,a,b in B:
    s=open(p,encoding='utf-8').read()
    if s.count(a)!=1: print('XX BAD PATCH',name,s.count(a),flush=True); continue
    open(p,'w',encoding='utf-8').write(s.replace(a,b))
    wire='protocol' in p or p.startswith('Server')
    cmd='dotnet test Tests/Relay.Protocol.Tests; dotnet test Tests/Relay.Server.Tests --filter "FullyQualifiedName~UnitVisib"' if wire else 'dotnet test Tests/Relay.Sim.Tests --filter "FullyQualifiedName~.Camps.|FullyQualifiedName~.Combat.|FullyQualifiedName~HeroRoute|FullyQualifiedName~Sweep_hurts"'
    o=subprocess.run(cmd,shell=True,capture_output=True,text=True).stdout
    f=sorted(set(re.findall(r'Failed Relay\.\w+\.Tests\.(?:\w+\.)*?(\w+\.\w+)[ (]',o)))
    print('XX',name,'->',', '.join(f) if f else ('COMPILE '+(re.findall(r'error.*',o) or ['?'])[0][:200] if ' error ' in o else 'SURVIVED'),flush=True)
    open(p,'w',encoding='utf-8').write(s)
PYEND
python3 /tmp/b.py
