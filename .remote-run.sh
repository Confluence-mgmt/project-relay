mkdir -p /tmp/m; cat > /tmp/mut2.py <<'XEOF'
import os,subprocess,shutil,re,concurrent.futures as cf
C='Game/Packages/com.relay.core/Runtime/Sim/'
S=C+'Loop/Stages/Recall/RecallStage.cs';V='Server/Relay.Server/TeamView.cs';O='Game/Packages/com.relay.client/Runtime/Client/OwnHero.cs'
M=[('0 baseline',S,'',''),
('1a cast.HasValue again',S,'!Braces.MayAct(hero) ||','hero.Cast.HasValue ||'),
('1b brace not ended',S,'hero.Cast = null;',''),
('2 no Clear',V,'_seenBefore.Clear();',''),
('3 old client compare',O,'was.RecallStartTick != Told.RecallStartTick','!Told.RecallStartTick.HasValue'),
('4a waiting cast dropped',C+'Casting/CastingStage.cs',' || command.Verb == Verb.Recall) continue;',') continue;'),
('4b lost target dropped',C+'Combat/CombatStage.cs',' && stamped.Command.Verb != Verb.Recall',''),
('4c cleared before refusal',S,'if (hero.RecallStartTick.HasValue) return;','if (hero.RecallStartTick.HasValue) return; hero.LostTargetId = EntityIds.None; hero.BufferedCast = null;'),
('5a IsOwnHero back (equal?)',V,'? _seenBefore.Contains(e.UnitId) :','? _seenBefore.Contains(e.UnitId) || IsOwnHero(e.UnitId) :'),
('5b own not told',V,'? _seenBefore.Contains(e.UnitId) :','? _seenBefore.Contains(e.UnitId) && !IsOwnHero(e.UnitId) :'),
('5c seen after, not before',V,'? _seenBefore.Contains(e.UnitId) :','? Sees(e.UnitId) :')]
root=os.getcwd()
def run(m):
    n,f,a,b=m; d='/tmp/m/'+n.split()[0]
    shutil.copytree(root,d,ignore=shutil.ignore_patterns('.git','bin','obj'))
    s=open(f'{d}/{f}').read()
    if a and s.count(a)!=1: return f'{n}: NOT APPLIED {s.count(a)}'
    if a: open(f'{d}/{f}','w').write(s.replace(a,b))
    out=n
    for t in ('Sim','Client','Server'):
        r=subprocess.run(['dotnet','test',f'Tests/Relay.{t}.Tests','--filter','FullyQualifiedName~Recall&FullyQualifiedName!~Review'],cwd=d,capture_output=True,text=True,timeout=900); o=r.stdout
        if ' error ' in o: out+=f'\n   {t}: BUILD '+re.search(r' error .*',o)[0][:200]; continue
        out+=f'\n   {t}: '+('; '.join(x.strip() for x in re.findall(r'^  Failed (.*)$',o,re.M)) or 'pass '+' '.join(re.findall(r'Passed: +\d+',o)))
    shutil.rmtree(d); return out
with cf.ThreadPoolExecutor(3) as e:
    for r in e.map(run,M): print(r,flush=True)
XEOF
python3 /tmp/mut2.py
