cat > /tmp/mm.py <<'X'
import subprocess,re
D='Game/Packages/com.relay.client/Runtime/Client/';K=D+'LeadClock.cs';O=D+'OwnHero.cs';C='Game/Packages/com.relay.core/Runtime/Sim/Casting/KeptCasts.cs'
L=[(None,K,'',''),('block holds (client side)',O,'KeptCasts.HeldUntil(hero, cast.Slot, cast.StartTick)','cast.StartTick + hero.Ability(cast.Slot)!.ControlTick'),
('recall clears always',O,'order.Verb != Verb.Recall || Told.RecallStartTick >= readFrom','true'),
('recall never clears',O,' || Told.RecallStartTick >= readFrom',''),
('recall running clears',O,'Told.RecallStartTick >= readFrom','Told.RecallStartTick.HasValue'),
('taken by F gone',O,' || IsTakenByF(_kept, snapshot)',''),
('no cap',K,'Math.Min(passed, LongestFrame)','passed'),
('no uneven',K,'UnevenTicks = 0.75','UnevenTicks = 0'),
('uneven 1.5',K,'UnevenTicks = 0.75','UnevenTicks = 1.5'),
('clear only down to uneven',K,'while (Contradiction() > 0)','while (Contradiction() > UnevenTicks)'),
('never drop',K,'while (Contradiction() > 0) _orders.Dequeue();','')]
for n,f,a,b in L:
    o=open(f).read()
    if n:
        if o.count(a)!=1: print('MUT',n,'NOT APPLIED',o.count(a),flush=True); continue
        open(f,'w').write(o.replace(a,b))
    t=subprocess.run(['timeout','400','dotnet','test','Tests/Relay.Client.Tests'],capture_output=True,text=True).stdout
    e=re.findall(r'error \w+: .{0,80}',t)[:1]; r=sorted(set(re.findall(r'Failed Relay\S*\.(\w+)[ (]',t)))
    print('MUT',n,e or ('CAUGHT' if r else 'SURVIVED'),r[:4],flush=True); open(f,'w').write(o)
X
python3 /tmp/mm.py
