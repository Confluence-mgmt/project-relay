export PATH="$HOME/.dotnet:/opt/dotnet:$PATH"
cat > /tmp/mut72.py <<'P'
import subprocess,re,shutil
D='Game/Packages/com.relay.client/Runtime/Client/'
O,S,N=D+'OwnHero.cs',D+'ShownUnits.cs',D+'NoOutcomes.cs'
M=[('none',O,'',''),
('server id used as is',S,'_minions.TryGetValue(shownId, out int id) ? id : Gone','_minions.ContainsKey(shownId) ? shownId : Gone'),
('fallen gate still stands',S,'structure.State = Fallen(structure.Kind);',''),
('small id told outside',O,'NameOf(w.TargetId), start','w.TargetId, start'),
('lost id not cleared',O,'            hero.LostTargetId = EntityIds.None;\n',''),
]
for name,f,a,b in M:
    src=open(f).read()
    if a and src.count(a)!=1: print('BAD',name,src.count(a)); continue
    open(f,'w').write(src.replace(a,b) if a else src)
    p=subprocess.run('dotnet test Tests/Relay.Client.Tests --nologo --filter "FullyQualifiedName~Prediction&FullyQualifiedName!~No_stutter"',shell=True,capture_output=True,text=True); r=p.stdout+p.stderr
    fails=sorted(set(re.findall(r'Relay\.Client\.Tests\.\w+\.(\w+)[^\n]*\[FAIL\]',r)))
    err=re.findall(r'error CS\d+[^\n]*',r)[:1]
    print(name,'->',fails or err or ('SURVIVED' if p.returncode==0 else 'exit %d %s'%(p.returncode,r[-300:])),flush=True)
    open(f,'w').write(src)
P
python3 -I /tmp/mut72.py
git rev-parse -q --verify HEAD >/dev/null
