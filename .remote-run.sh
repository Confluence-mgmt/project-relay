rm -f Tests/Relay.Sim.Tests/Heroes/Braum/ReviewTests.cs
cat > /tmp/mut086.py <<'P'
import subprocess,re
C='Game/Packages/com.relay.core/Runtime/Sim/'
M=[
('own-team-check-always',C+'World/TeamSight.cs','if (rampart.Team == team) return true;','return true;'),
('server-sends-all','Server/Relay.Server/TeamView.cs','world.Ramparts.Where(r => TeamSight.Sees(world, _sight, Team, r))','world.Ramparts.Where(r => true)'),
('fallen-see-through','Server/Relay.Server/TeamView.cs','if (TeamSight.CanSee(world, _sight, viewer, place, isRevealed)) return true;','if (_sight.CanSee(viewer, place, isRevealed)) return true;'),
('all-know-walls',C+'Navigation/RampartTerrain.cs','if ((team == Team.Blue ? _blueSees : _redSees)[i]) known','known'),
('owner-death-ignored',C+'World/WorldState.cs','|| owner?.IsAlive == false) return false','&& true) return false'),
('later-hits-whole',C+'Casting/Blocks.cs','(open.HasBlocked || !hit.CanBeBlocked)','(!hit.CanBeBlocked)'),
('unblockable-whole',C+'Casting/Blocks.cs','(open.HasBlocked || !hit.CanBeBlocked)','(open.HasBlocked)'),
('smith-always-blocked',C+'Combat/CombatStage.cs','if ((open.HasBlocked && guard.LaterTakenBp > 0)','if ((open.HasBlocked && hit.Wave != WaveKind.Strike && guard.LaterTakenBp > 0)'),
('no-patience',C+'Movement/MovementStage.cs','RestartPatience(hero, world.Tick); // it will fall soon',''),
('taken-ignored',C+'Casting/Ramparts.cs','out Vec2 place, IsTaken)','out Vec2 place)'),
('camps-not-moved',C+'Casting/Ramparts.cs','if (!world.Camps[i].IsAlive ||','if (true ||'),
('fountain-allowed',C+'Casting/Ramparts.cs','Covers(field.Fountain(Team.Blue), FountainRules.RadiusMm) ||',''),
('middle-in-forest',C+'Casting/Ramparts.cs','while (far > NearestMm && tick','while (false && tick'),
('wall-hides-nothing',C+'World/TeamSight.cs','if (rampart.IsUp(world.Tick) && rampart','if (false && rampart'),
('clone-forgets',C+'World/WorldState.cs','clone.Ramparts = (Rampart[])Ramparts.Clone();',''),
('minion-any-way',C+'Loop/Stages/Lanes/LaneMarch.cs','p => LaneGround.Allows(field, road, p)','p => true'),
]
F='RampartTests|BraumTests|VisibilityTests|SmithAlive|WorldStateTests'
T0=__import__('time').time()
ORDER=['server-sends-all','fallen-see-through','all-know-walls','no-patience','smith-always-blocked','taken-ignored','later-hits-whole','clone-forgets','owner-death-ignored','minion-any-way','unblockable-whole','fountain-allowed','camps-not-moved','middle-in-forest','wall-hides-nothing','own-team-check-always']
M.sort(key=lambda m:ORDER.index(m[0]))
for n,f,a,b in M:
    if __import__('time').time()-T0>330: print('NOT RUN',n); continue
    s=open(f).read()
    if s.count(a)!=1: print('SKIP',n,s.count(a),flush=True); continue
    open(f,'w').write(s.replace(a,b))
    out=''
    for p in (['Server'] if f.startswith('Server') else ['Sim']):
        r=subprocess.run(['dotnet','test',f'Tests/Relay.{p}.Tests','--nologo','--filter','|'.join('FullyQualifiedName~'+x for x in F.split('|'))],capture_output=True,text=True)
        out+=r.stdout
    fails=sorted(set(re.findall(r'^\s*(?:Failed|\[xUnit.*\])\s+([\w.]+)',out,re.M)))
    err=re.findall(r'error CS\d+[^\n]*',out)[:1]
    print('CAUGHT' if fails else ('BUILD '+err[0] if err else 'SURVIVED'),n,[x.split('.')[-1] for x in fails][:4],flush=True)
    open(f,'w').write(s)
P
python3 /tmp/mut086.py
