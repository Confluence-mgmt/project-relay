export PATH="$HOME/.dotnet:/opt/dotnet:$PATH"
cat > /tmp/m73.py <<'P'
import subprocess,re
R='Game/Assets/Relay/Runtime/'
V,F,P,U,H,D,I,S=R+'Match/MatchView.cs',R+'Match/UnitFights.cs',R+'Match/MatchPanel.cs',R+'Match/UnitPose.cs',R+'Draw/MatchHud.cs',R+'Draw/UnitPainter.cs',R+'Duel/DuelInput.cs',R+'Duel/DuelScreen.cs'
M=[('none',V,'',''),
('fallen gate stops shots',V,'shapes.Fall(structure);',''),
('timers on the wrong side',H,'bool isOurs = camp < Camps / 2','bool isOurs = camp >= Camps / 2'),
('text made anew',R+'Match/MatchText.cs','if (number == key) return text;','')]
for name,f,a,b in M:
    src=open(f).read()
    if a and src.count(a)!=1: print('BAD',name,src.count(a)); continue
    open(f,'w').write(src.replace(a,b) if a else src)
    p=subprocess.run('dotnet test Tests/Unity/Relay.Game.CloudTests --nologo --logger "console;verbosity=normal"',shell=True,capture_output=True,text=True); r=p.stdout+p.stderr
    fails=sorted(set(re.findall(r'^\s+Failed (\w+)',r,re.M)))
    print(name,'->',fails or re.findall(r'error CS\d+[^\n]*',r)[:1] or ('SURVIVED' if p.returncode==0 else r[-200:]),flush=True)
    if name=='none': print(re.findall(r'no minions:[^\n]*',r)[:1])
    open(f,'w').write(src)
P
python3 -I /tmp/m73.py
