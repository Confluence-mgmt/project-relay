export PATH="$HOME/.dotnet:/opt/dotnet:$PATH"
cat > /tmp/mut72.py <<'P'
import subprocess,re,shutil
D='Game/Packages/com.relay.client/Runtime/Client/'
O,S,N=D+'OwnHero.cs',D+'ShownUnits.cs',D+'NoOutcomes.cs'
M=[('none',O,'',''),
('camp never away',S,'camp.State = _away[i];',''),
('dead camp is here',S,' || seen.Hp == 0) continue;\n                camp.State',') continue;\n                camp.State'),
('raw windup target',O,'IdOf(windup.TargetId)','windup.TargetId'),
('units not loaded',O,'_units.Load(snapshot.Match)','_units.Load(null)')]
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
