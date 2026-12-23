python3 - <<'PY'
import subprocess,re
f='Game/Packages/com.relay.core/Runtime/Sim/Loop/Stages/Recall/RecallStage.cs'
s=open(f).read(); a='            hero.LostTargetId = EntityIds.None;\n'; assert s.count(a)==1
open(f,'w').write(s.replace(a,''))
r=subprocess.run('dotnet test Tests/Relay.Sim.Tests --nologo -v q --filter FullyQualifiedName~Recall',shell=True,capture_output=True,text=True); print('lost target ->',re.findall(r'Tests\.(\S+) \[FAIL\]',r.stdout+r.stderr) or r.stdout[-200:])
PY
