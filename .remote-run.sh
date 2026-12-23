cat > /tmp/mm.py <<'X'
import subprocess,re
S='Game/Packages/com.relay.core/Runtime/Sim/';K=S+'Casting/KeptCasts.cs';C=S+'Casting/CastingStage.cs';M=S+'Loop/Stages/Smith/SmithStage.cs';R=S+'Loop/Stages/Recall/RecallStage.cs'
L=[('press five early',K,'if (heldUntil <= now && now < free - CastingStage.BufferTicks)','if (heldUntil <= now && now < free - CastingStage.BufferTicks - 1)'),
('press three',K,'if (heldUntil <= now && now < free - CastingStage.BufferTicks)','if (heldUntil <= now && now < free - CastingStage.BufferTicks + 1)'),
('kept as new',C,'isKept ? order : new BufferedCast','new BufferedCast'),
('block waits on',K,'heldUntil <= now && now < FreeAt(heldUntil, disabledUntil, state) - CastingStage.BufferTicks ? ','false ? '),
('block five',K,'FreeAt(heldUntil, disabledUntil, state) - CastingStage.BufferTicks ?','FreeAt(heldUntil, disabledUntil, state) - CastingStage.BufferTicks - 1 ?'),
('block three',K,'FreeAt(heldUntil, disabledUntil, state) - CastingStage.BufferTicks ?','FreeAt(heldUntil, disabledUntil, state) - CastingStage.BufferTicks + 1 ?'),
('dropped while held',K,'return heldUntil <= now && now < FreeAt','return now < FreeAt'),
('claim takes newer',M,'if (!(hero.BufferedCast?.Sequence > pressed.Sequence)) hero','hero'),
('claim takes none',M,'if (!(hero.BufferedCast?.Sequence > pressed.Sequence)) hero.BufferedCast = null;',''),
('recall takes newer',R,'if (!(hero.BufferedCast?.Sequence > sequence)) hero','hero'),
('recall takes none',R,'if (!(hero.BufferedCast?.Sequence > sequence)) hero.BufferedCast = null;',''),]
for n,f,a,b in L:
    o=open(f).read()
    if o.count(a)!=1: print('MUT',n,'NOT APPLIED',o.count(a)); continue
    open(f,'w').write(o.replace(a,b))
    t=subprocess.run(['timeout','300','dotnet','test','Tests/Relay.Sim.Tests','--filter','FullyQualifiedName~Tests.Casting|FullyQualifiedName~BraumTests|FullyQualifiedName~SmithAlive.F_|FullyQualifiedName~SmithAliveTests.F_|FullyQualifiedName~RecallTests'],capture_output=True,text=True).stdout
    e=re.findall(r'error \w+: .{0,80}',t)[:1]; r=sorted(set(re.findall(r'Failed Relay\S*\.(\w+)[ (]',t)))
    print('MUT',n,e or ('CAUGHT' if r else 'SURVIVED'),r[:4],flush=True); open(f,'w').write(o)
X
python3 /tmp/mm.py
