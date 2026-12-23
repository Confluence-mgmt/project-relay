export PATH="$HOME/.dotnet:/opt/dotnet:$PATH"
cat > /tmp/m88.py <<'P'
import subprocess,re
R='Game/Assets/Relay/Runtime/'; H=R+'Heroes/'
DS=H+'DragonShape.cs'
A,S,F,V,B,J,P,D=H+'HeroActor.cs',H+'HeroStage.cs',H+'HeroFire.cs',H+'HeroView.cs',H+'HeroBody.cs',H+'JinwooMoves.cs',H+'BodyPose.cs',R+'Draw/DuelPainter.cs'
M=[('none',S,'',''),
('aura not stretched',A,'moves.Of(acts[i].Move).ToClip(Time - acts[i].Start)','Time - acts[i].Start'),
('dragon not stretched',DS,'(float)move.ToClip(actor.Time - kick.Start)','(float)(actor.Time - kick.Start)'),
('coil at the wrong time',DS,'move.ToRule(q * JinwooEffects.DragonFree / Strike)','q'),
('trail not stretched',F,'move.ToRule(move.Def.Feet[i].From)','move.Def.Feet[i].From'),
('trail end not stretched',F,'move.ToRule(move.Def.Feet[i].To)','move.Def.Feet[i].To'),
('joined not stretched',S,'Moves.Of(Move.R).ToRule(JinwooEffects.DragonFree)','JinwooEffects.DragonFree'),
('sweep',S,'Moves.Of(act.Move).ToRule(row.At)','row.At'),
('walk by the clock',A,'clip.MetresPerTick > 0f ? (walked','clip.MetresPerTick > 9f ? (walked'),
('legs stop',A,'into.Mix(other, lowered * (1f - Smooth(walking)), moves.LowerBody, needed);','into.Mix(other, lowered, moves.LowerBody, needed);')]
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
