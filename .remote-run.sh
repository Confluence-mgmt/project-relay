cat > /tmp/mm.py <<'X'
import subprocess,re
D='Game/Packages/com.relay.client/Runtime/Client/';K=D+'LeadClock.cs';M=D+'MatchClient.cs';O=D+'OwnHero.cs'
L=[(None,K,'',''),
('join frame',K,' - 0.75 * _frame',''),
('no frame',K,'ArrivalOf(quickest) - 0.5 + _frame / 2','ArrivalOf(quickest) - 0.5'),
]
for n,f,a,b in L:
    o=open(f).read()
    if n:
        if o.count(a)!=1: print('MUT',n,'NOT APPLIED',o.count(a),flush=True); continue
        open(f,'w').write(o.replace(a,b))
    t=subprocess.run(['timeout','300','dotnet','test','Tests/Relay.Client.Tests','--filter','FullyQualifiedName~PredictionTests|FullyQualifiedName~MatchClientTests|FullyQualifiedName~NewCastRules'],capture_output=True,text=True).stdout
    e=re.findall(r'error \w+: .{0,80}',t)[:1]; r=sorted(set(re.findall(r'Failed Relay\S*\.(\w+)[ (]',t)))
    print('MUT',n,e or ('CAUGHT' if r else 'SURVIVED'),r[:4],flush=True); open(f,'w').write(o)
X
python3 /tmp/mm.py
