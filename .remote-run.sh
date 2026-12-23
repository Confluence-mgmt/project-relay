python3 - <<'PY'
import subprocess,re
S='Game/Packages/com.relay.core/Runtime/Sim/';R=S+'Loop/Stages/Recall/RecallStage.cs'
breaks=[('Sim','brace','!Braces.MayAct(hero) || HasCast','hero.Cast.HasValue || HasCast',R),
('Sim','brace stays','            hero.Cast = null; // only the rest of a brace after a block, which ends when he starts something (ruling R72)\n','',R),
('Server','never cleared','                _seenBefore.Clear();\n','','Server/Relay.Server/TeamView.cs'),
('Client','mash','was.RecallStartTick != Told.RecallStartTick','!Told.RecallStartTick.HasValue','Game/Packages/com.relay.client/Runtime/Client/OwnHero.cs'),
('Sim','waiting cast',' || command.Verb == Verb.Recall) continue;',') continue;',S+'Casting/CastingStage.cs'),
('Sim','lost target',' && stamped.Command.Verb != Verb.Recall) return true;',') return true;',S+'Combat/CombatStage.cs')]
for p,n,a,b,f in breaks:
    s=open(f).read(); assert s.count(a)==1,n
    open(f,'w').write(s.replace(a,b))
    r=subprocess.run(f'dotnet test Tests/Relay.{p}.Tests --nologo -v q -p:TreatWarningsAsErrors=false --filter FullyQualifiedName~Recall',shell=True,capture_output=True,text=True); r=r.stdout+r.stderr
    print(n,'->',sorted(set(re.findall(r'Tests\.(\S+?)(?:\(.*\))? \[FAIL\]',r))) or r[-200:],flush=True); open(f,'w').write(s)
PY
