cat > /tmp/b.py <<'P'
import subprocess
W='Game/Packages/com.relay.core/Runtime/Sim/Bots/Whole/'
B=[
('BotSmith.cs','if (smith.ClaimOf(foe.Id).HasValue) return Fight(scene, foe);','{ }','hits the nearer one'),
('BotSmith.cs',"age < -SmithClock.WarnTicks || ",'','before the warning'),
('MatchBots.cs','','','CONTROL'),
]
for f,a,b,name in B:
    p=W+f; s=open(p).read()
    if a:
        assert s.count(a)==1,(name,s.count(a)); open(p,'w').write(s.replace(a,b))
    r=subprocess.run('dotnet test Tests/Relay.Sim.Tests -c Release --nologo --filter "FullyQualifiedName~BotSmithTests|FullyQualifiedName~Goes_along"',shell=True,capture_output=True,text=True).stdout
    open(p,'w').write(s)
    bad=sorted({l.split('Tests.')[-1].split(' [')[0] for l in r.splitlines() if l.startswith('  Failed ')})
    print(name,'->','COMPILE' if 'error CS' in r else bad or 'SURVIVED',flush=True)
P
python3 /tmp/b.py
