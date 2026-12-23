cat > /tmp/mm.py <<'X'
import subprocess,re
D='Game/Packages/com.relay.core/Runtime/Sim/Items/'
B,M,R,A,F,T=[D+x for x in('HeroBag.cs','PassiveMemory.cs','PassiveRules.cs','ShopAdvice.cs','ItemDef.cs','ItemTable.cs')]
L=[(None,B,'',''),
('moment at once',M,'_last < now ? _last : _earlier','_last <= now ? _last : _earlier'),
('moment forgets older',M,'_last < now ? _last : _earlier','_last < now ? _last : LongAgo'),
('moment same tick',M,'now == _last ? this : new','new'),
('answer spent at once',M,'AnsweredTick > blocked && AnsweredTick < now','AnsweredTick > blocked && AnsweredTick <= now'),
('answer given forever',M,'AnsweredTick > blocked && AnsweredTick < now','AnsweredTick < now && AnsweredTick > 0'),
('answer never given',M,'return !isGiven && now','return now'),
('may ignored',R,'hit.MayAnswer && hit.Kind','hit.Kind'),
('may by seat',R,'return (long)a.Health * b.MaxHealth < (long)b.Health * a.MaxHealth;','return a.TargetId < b.TargetId;'),
('may by health',R,'return (long)a.Health * b.MaxHealth < (long)b.Health * a.MaxHealth;','return a.Health < b.Health;'),
('may no cast',R,'            if (a.TargetId == b.TargetId) return a.CastId < b.CastId;\n',''),
('hash answered',M,'            hasher.Add(AnsweredTick);\n',''),
('hash earlier',M,'                hasher.Add(_earlier);\n',''),
('hash hush cast',M,'            hasher.Add(HushCastId);\n',''),
('hash undo gold',B,'Write(hasher, before.Slots, before.SpentGold)','Write(hasher, before.Slots, 0)'),
('build order',T,'NettleMail, UnfallenSash, Hushcloak, Slowheart)','UnfallenSash, NettleMail, Hushcloak, Slowheart)'),
('hush order',R,'hit.Tick == target.HushTick || ',''),
('burn order',M,'else if (_lastTick == now) sourceId = Math.Min(sourceId, SourceId);',''),
]
for m in L:
    n,f,a,b=m; o=open(f).read()
    if n:
        if o.count(a)!=1: print('MUT',n,'NOT APPLIED',o.count(a),flush=True); continue
        open(f,'w').write(o.replace(a,b))
    out=subprocess.run(['timeout','120','dotnet','test','Tests/Relay.Sim.Tests','--filter','FullyQualifiedName~.Items.'],capture_output=True,text=True).stdout
    red=sorted(set(re.findall(r'Failed Relay\S*?Items\.(\S+?)[ (]',out)))
    err=re.findall(r'error \w+: .{0,80}',out)[:1]
    print('MUT',n,'COMPILE '+err[0] if err else ('CAUGHT' if red else 'SURVIVED'),red[:3],flush=True)
    open(f,'w').write(o)
X
sed -i "s/^('advice ignores owned parts',A,'            foreach.*\$/('advice ignores owned parts',A,'foreach (var owned in bag.Slots) missing.Remove(owned);',''),/; /^ 'advice ignores owned parts',A/d" /tmp/mm.py
python3 /tmp/mm.py
