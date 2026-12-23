export PATH="$HOME/.dotnet:/opt/dotnet:$PATH"
cat > /tmp/m88.py <<'P'
import subprocess,re
R='Game/Assets/Relay/Runtime/'; H=R+'Heroes/'
A,S,F,V,B,J,P,D=H+'HeroActor.cs',H+'HeroStage.cs',H+'HeroFire.cs',H+'HeroView.cs',H+'HeroBody.cs',H+'JinwooMoves.cs',H+'BodyPose.cs',R+'Draw/DuelPainter.cs'
M=[('none',S,'',''),
('T-090: 2.35 m must pass',H+'JinwooEffects.cs','LungeFar = 4f','LungeFar = 2.35f'),
('stun has no end',S,'if (act.Move == Move.Stun) act.End = actor','if (act.Move == Move.Stun) act.End = 100 + actor'),
('own stun ends with the guess',S,'stunnedUntil[heroId - EntityIds.FirstHero] = end;\n',''),
('fire stops short of him',F,'if (row.Bridge && metres > 0f)','if (row.Bridge && metres > 99f)'),
('aura gone at the end',A,'if (tick < points[0]) return 0f;','if (tick < points[0] || tick > points[points.Length - 2]) return 0f;'),
('forgotten fire stays',S,'if (show.Act != null && show.Act.Serial != show.Serial || time','if (time')]
for name,f,a,b in M:
    src=open(f).read()
    if a and src.count(a)!=1: print('BAD',name,src.count(a),flush=True); continue
    open(f,'w').write(src.replace(a,b) if a else src)
    p=subprocess.run('dotnet test Tests/Unity/Relay.Game.CloudTests --nologo --logger "console;verbosity=normal"',shell=True,capture_output=True,text=True); r=p.stdout+p.stderr
    fails=sorted(set(re.findall(r'^\s+Failed (\w+)',r,re.M)))
    print(name,'->',fails and (fails, re.findall(r'no minions: [^\n]*',r)[:1] if any('Eighty' in x for x in fails) else '') or re.findall(r'error CS\d+[^\n]*',r)[:1] or ('SURVIVED' if p.returncode==0 else r[-200:]),flush=True)
    if name=='none': print(re.findall(r'six Jin[^\n]*',r)[:1])
    open(f,'w').write(src)
P
python3 -I /tmp/m88.py
