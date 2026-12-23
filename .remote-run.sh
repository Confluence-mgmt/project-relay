cat > /tmp/m.py <<'X'
import subprocess,re
P='Tools/Relay.Tools/Playtest/'
M=[
('always something to do','FeelMatch.cs','_map.Sight, hero.Team, unit)) return true;\n            }\n            return false;','_map.Sight, hero.Team, unit)) return true;\n            }\n            return true;'),
('dead presses not counted','FeelMatch.cs','else if (Record.DeadPresses[refusal.Seat]++ == 0)','else if (Record.DeadPresses[refusal.Seat] == 1)'),
('person sees through fog','Person.cs','if (!isOwn && !TeamSight.Sees(world, map.Sight, me.Team, unit)) continue;',''),
]
for n,f,a,b in M:
    s=open(P+f).read()
    if s.count(a)!=1: print('MUT',n,'NOT APPLIED',s.count(a)); continue
    open(P+f,'w').write(s.replace(a,b))
    o=subprocess.run(['dotnet','test','Tests/Relay.Tools.Tests','--filter','FullyQualifiedName~Playtests'],capture_output=True,text=True).stdout
    x=[l.strip()[:100] for l in o.splitlines() if l.strip().startswith('Failed ') or 'error CS' in l][:3]
    print('MUT',n,'CAUGHT' if x else 'SURVIVED',x,flush=True); open(P+f,'w').write(s)
X
python3 /tmp/m.py