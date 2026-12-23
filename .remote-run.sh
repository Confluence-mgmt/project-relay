export PATH=$PATH
cat > /tmp/m.py <<'X'
import subprocess
P='Game/Packages/com.relay.core/Runtime/Sim/Bots/Whole/'
M=[('BASE','BotKit.cs','namespace Relay.Sim','namespace  Relay.Sim'),
('not brave','BotScene.cs',' + Skill.BravePercent',''),
]
for n,f,a,b in M:
    s=open(P+f).read()
    if s.count(a)!=1: print('MUT',n,'NOT APPLIED',s.count(a)); continue
    open(P+f,'w').write(s.replace(a,b))
    o=subprocess.run(['dotnet','test','Tests/Relay.Sim.Tests','-p:Optimize=true','--filter','FullyQualifiedName~Bots'],capture_output=True,text=True).stdout
    x=sorted({l.strip().split('Bots.')[-1][:60] for l in o.splitlines() if l.strip().startswith('Failed Relay')} | {l[-90:] for l in o.splitlines() if 'error CS' in l})[:4]
    print('MUT',n,'CAUGHT' if x else 'SURVIVED',x,flush=True); open(P+f,'w').write(s)
X
python3 /tmp/m.py