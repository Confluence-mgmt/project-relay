cat > /tmp/m.py <<'P'
import subprocess,re
P='Game/Packages/com.relay.steam/Runtime/Steam/';D='Server/Relay.Steam/'
M=[
('steam sent without Steam','Server/Relay.Service/Lobby.cs','match.Steam != 0 ? known?.Steam ?? 0 : 0','known?.Steam ?? 0'),
]
def t():
    p=subprocess.run('timeout 250 dotnet test Tests/Relay.Steam.Tests --nologo -v q && timeout 200 dotnet test Tests/Relay.Service.Tests --nologo -v q --filter "FullyQualifiedName~Tokens|FullyQualifiedName~late_copy"',shell=True,capture_output=True,text=True)
    o=p.stdout+p.stderr
    if ': error' in o: return 'BUILD '+re.search(r'error .*',o).group(0)[:140]
    return 'SURVIVED' if p.returncode==0 else 'killed '+' '.join(sorted(set(re.findall(r'\.(\w+)(?:\([^)]*\))? \[FAIL\]',o)))[:3])
print('base',t(),flush=True)
for n,f,a,b in M:
    s=open(f).read()
    if s.count(a)<1: print(n,'NOT FOUND'); continue
    open(f,'w').write(s.replace(a,b,1)); print(n,'->',t(),flush=True); open(f,'w').write(s)
P
python3 /tmp/m.py
dotnet build Tests/Relay.Steam.Tests --nologo -v q | grep error
pids=; for i in $(seq $(( $(nproc) * 2 ))); do ( while :; do :; done ) & pids="$pids $!"; done
ok=0; for i in $(seq 25); do timeout 300 dotnet test Tests/Relay.Steam.Tests --no-build --nologo > /tmp/o 2>&1 && ok=$((ok+1)) || grep -E "\[FAIL|cs:line|Waited|FAIL" /tmp/o | head -8 | cut -c1-250; done
kill $pids; echo "under load: $ok of 25"
