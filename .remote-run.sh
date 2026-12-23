dotnet test Tests/Unity/Relay.Game.CloudTests --nologo 2>&1 | grep -A14 "\[FAIL\]\|^  Failed \|error\|^Passed!\|^Failed!\|minions:" | head -90
dotnet build Relay.slnx --nologo -v q 2>&1 | grep -E "error|warn|Elapsed" | sort -u | head -20
python3 - <<"X"
import subprocess,re
G='Game/Assets/Relay/Runtime/'
B=[
('life',G+'Duel/Interpolation.cs','if (hero.Hp > 0 != next.Hp > 0) return false;',''),
]
for name,f,a,b in B:
    s=open(f,newline='').read()
    if s.count(a)!=1: print('NOT FOUND',name,s.count(a)); continue
    open(f,'w',newline='').write(s.replace(a,b))
    r=subprocess.run('dotnet test Tests/Unity/Relay.Game.CloudTests --nologo',shell=True,capture_output=True,text=True).stdout
    open(f,'w',newline='').write(s)
    fails=re.findall(r'^  Failed (.+?) \[',r,re.M)
    print(('CAUGHT ' if fails else 'BUILD? ' if 'Passed!' not in r else 'SURVIVED ')+name,fails[:4],flush=True)
X
