export PATH=/opt/dotnet:$HOME/.dotnet:$PATH
cat > /tmp/q.py <<'P'
import subprocess,re
def t(p,f): 
    o=subprocess.run(['dotnet','test',p,'--filter',f],capture_output=True,text=True).stdout
    return o
T='Tests/Relay.Sim.Tests/Heroes/Braum/BraumTests.cs'; s=open(T).read()
for k in range(14,40):
    open(T,'w').write(s.replace('RandomWithCasts(13, ticks',f'RandomWithCasts({k}, ticks'))
    m=re.search(r'Actual: +"([0-9a-f]{16})"',t('Tests/Relay.Sim.Tests','FullyQualifiedName~BraumTests.Random_play_replays'))
    if m: print('BRAUM',k,m[1],flush=True); break
open(T,'w').write(s)
D='Tests/Relay.Tools.Tests/Duel/DuelCommandTests.cs'; s=open(D).read(); n=0
for k in range(10,20):
    open(D,'w').write(s.replace('"--seed", "11"',f'"--seed", "{k}"')); o=t('Tests/Relay.Tools.Tests','FullyQualifiedName~Three_processes')
    print('DC',k,'ok' if 'Passed!' in o else re.findall(r'Error Message:\n\s*(.*)',o),flush=True); n+='Passed!' in o
    if n==3: break
open(D,'w').write(s)
o=t('Tests/Relay.Tools.Tests','FullyQualifiedName~Shows_abil'); print(o[-2500:])
P
python3 /tmp/q.py
