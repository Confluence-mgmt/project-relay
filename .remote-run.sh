export PATH="$HOME/.dotnet:/opt/dotnet:$PATH"
cat > /tmp/m88.py <<'P'
import subprocess,re
R='Game/Assets/Relay/Runtime/'; H=R+'Heroes/'
DS=H+'DragonShape.cs'
A,S,F,V,B,J,P,D=H+'HeroActor.cs',H+'HeroStage.cs',H+'HeroFire.cs',H+'HeroView.cs',H+'HeroBody.cs',H+'JinwooMoves.cs',H+'BodyPose.cs',R+'Draw/DuelPainter.cs'
M=[('none',S,'',''),
('bit ignored on join',S,'if (isNew && actor.Pose.IsBlocking','if (isNew && actor == null && actor.Pose.IsBlocking'),
('bit always',S,'if (isNew && actor.Pose.IsBlocking','if (actor.Pose.IsBlocking'),
('bit does not end it',S,'act.CastId == 0 ? !actor.Pose.IsBlocking :','act.CastId == 0 ? false :'),
('bit lost on the way',R+'Duel/Interpolation.cs','isAlive, hero.IsBlocking)','isAlive)'),
('own bit lost',R+'Duel/DrawnHeroes.cs',', isAlive, behind.IsBlocking)',', isAlive)'),
('cancel ignored',S,': !act.IsFollowed || actor.Time',': actor.Time')]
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
