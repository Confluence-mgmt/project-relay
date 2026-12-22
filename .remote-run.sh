python3 - <<'PY'
import subprocess,re
T='Server/Relay.Server/TeamView.cs';C='Game/Packages/com.relay.core/Runtime/Sim/Camps/CampState.cs';H='Server/Relay.Server/MatchHost.cs'
breaks=[('NONE',T,'c.State.TimerFor(Team)','c.State.TimerFor(Team)'),
 ('look as before',C,'sight.SeesHome && known.Kind','sight.SeesHome && !IsHere && known.Kind'),
 ('IdOf',T,'return Sees(id) ? id : EntityIds.None;','return id;'),
 ('IsHere',T,'if (unit.Kind == UnitKind.Camp && !world.Camps[unit.Id - EntityIds.FirstCamp].State.IsHere) return false;',''),
 ('returns own only','Server/Relay.Server/MatchBooks.cs','.Where(h => !h.IsAlive','.Where(h => h.Team == Team.Blue && !h.IsAlive'),
 ('returns stay','Server/Relay.Server/MatchBooks.cs','!h.IsAlive && world.EconomyMemory.ReturnTickOf(h.Seat) > 0','!h.IsAlive'),
 ('lane filter',T,'if (IsLaneUnit(e.SourceId) && (IsLaneUnit(e.TargetId) || e.TargetId == EntityIds.None)) return null;',''),
 ('last sight',T,'if (LaneNumbers.IsMinion(death.Kind)) _fallenViewers','if (false) _fallenViewers'),
 ('empty seat',H,'if (!(_views[(int)hero.Team].Tell(announcement, hero.Seat) is AnnouncementMessage told)) continue;','if (_seats[hero.Seat] == null || !(_views[(int)hero.Team].Tell(announcement, hero.Seat) is AnnouncementMessage told)) continue;'),
 ('source sight',T,'                : seesTarget;','                : seesSource;'),
]
def run(p,f=''): 
    r=subprocess.run(f'timeout 240 dotnet test Tests/{p} --nologo -v q -p:TreatWarningsAsErrors=false {f}',shell=True,capture_output=True,text=True); r=r.stdout+r.stderr
    return sorted(set(re.findall(r'Tests\.(?:\w+\.)*(\w+\.\w+)(?:\(.*\))? \[FAIL\]',r))) or ('SURVIVED' if 'Passed!' in r else 'HANG OR BUILD '+r[-500:])
for n,f,a,b in breaks:
    s=open(f).read(); assert s.count(a)==1,(n,s.count(a))
    open(f,'w').write(s.replace(a,b))
    print(n,'->',run('Relay.Server.Tests'),flush=True)
    if f==C or n=='NONE': print('   sim camps',run('Relay.Sim.Tests','--filter "FullyQualifiedName~Camp|FullyQualifiedName~SimulationTests|FullyQualifiedName~JinwooTests"'),flush=True)
    open(f,'w').write(s)

PY
