rm -f Tests/Relay.Sim.Tests/Heroes/Braum/ReviewTests.cs
cat > /tmp/m3.py <<'P'
import subprocess,re
C='Game/Packages/com.relay.core/Runtime/Sim/'
M=[
('smith-again-blocked',C+'Combat/CombatStage.cs','if ((open.HasBlocked && guard.LaterTakenBp > 0)','if ((open.HasBlocked && hit.Wave != WaveKind.Strike && guard.LaterTakenBp > 0)'),
('throw-far',C+'Casting/Ramparts.cs',' && Ranges.InRange(hero.Position, place, AcrossMm)',''),
('hidden-wall-counts',C+'Casting/Ramparts.cs','ramparts.IsSeenAt(hero.Team, at)','ramparts.StopsShot(at, at, out _)'),
('forget-on-turn',C+'Movement/MovementStage.cs',' && ground.FitsAlong(hero.Position, route[resume], hero.Def.RadiusMm)',''),
('dead-see-through','Server/Relay.Server/TeamView.cs','if (TeamSight.CanSee(world, _sight, viewer, place, isRevealed)) return true;','if (_sight.CanSee(viewer, place, isRevealed)) return true;'),
('dead-see-no-wall','Server/Relay.Server/TeamView.cs',' || _fallenViewers.Exists(v => TeamSight.CanSee(world, _sight, v, rampart))',''),
('seen-behind-wall',C+'World/TeamSight.cs','true, EntityIds.None, others)','true, EntityIds.None, System.Array.Empty<Rampart>())'),
]
for n,f,a,b in M:
    s=open(f).read()
    if s.count(a)!=1: print('SKIP',n,s.count(a)); continue
    open(f,'w').write(s.replace(a,b))
    p='Server' if f.startswith('Server') else 'Sim'
    o=subprocess.run(['dotnet','test',f'Tests/Relay.{p}.Tests','--nologo','--filter','FullyQualifiedName~RampartTests|FullyQualifiedName~SmithAlive|FullyQualifiedName~VisibilityTests'],capture_output=True,text=True).stdout
    fails=sorted(set(re.findall(r'^\s*Failed\s+([\w.]+)',o,re.M))); err=re.findall(r'error CS\d+[^\n]{0,90}',o)[:1]
    print('CAUGHT' if fails else 'BUILD '+err[0] if err else 'SURVIVED',n,[x.split('.')[-1] for x in fails],flush=True)
    open(f,'w').write(s)
P
python3 /tmp/m3.py
