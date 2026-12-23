python3 - <<'PY'
import subprocess,re
S='Game/Packages/com.relay.core/Runtime/Sim/';R=S+'Loop/Stages/Recall/RecallStage.cs';T='Server/Relay.Server/TeamView.cs';C='Game/Packages/com.relay.client/Runtime/Client/'
breaks=[
 ('buffered',R,'            hero.BufferedCast = null;\n',''),
 ('lost target',R,'            hero.LostTargetId = EntityIds.None;\n',''),
 ('facing',R,'                hero.Facing = Crossroads.StartFacingOf(hero.Seat);\n',''),
 ('client arrives',C+'NoOutcomes.cs','void IRecallStage.Arrive(WorldState world, TickData tick) { }','void IRecallStage.Arrive(WorldState world, TickData tick) => _recall.Arrive(world, tick);'),
]
def run(p,f):
    r=subprocess.run(f'timeout 300 dotnet test Tests/Relay.{p}.Tests --nologo -v q -p:TreatWarningsAsErrors=false --filter "{f}"',shell=True,capture_output=True,text=True); r=r.stdout+r.stderr
    return sorted(set(re.findall(r'Tests\.(?:\w+\.)*(\w+\.\w+)(?:\(.*\))? \[FAIL\]',r))) or ([] if 'Passed!' in r else ['BUILD/HANG '+r[-300:]])
for n,f,a,b in breaks:
    s=open(f).read(); assert s.count(a)==1,(n,s.count(a))
    open(f,'w').write(s.replace(a,b))
    out=run('Sim','FullyQualifiedName~Recall|FullyQualifiedName~WorldStateTests')+run('Client','FullyQualifiedName~Recall')
    print(n,'->',out or 'SURVIVED',flush=True)
    open(f,'w').write(s)

PY
