export PATH="$HOME/.dotnet:/opt/dotnet:$PATH"
cat > /tmp/m88.py <<'P'
import subprocess,re
R='Game/Assets/Relay/Runtime/'; H=R+'Heroes/'
DS=H+'DragonShape.cs'
A,S,F,V,B,J,P,D=H+'HeroActor.cs',H+'HeroStage.cs',H+'HeroFire.cs',H+'HeroView.cs',H+'HeroBody.cs',H+'JinwooMoves.cs',H+'BodyPose.cs',R+'Draw/DuelPainter.cs'
M=[('none',S,'',''),
('pose not stretched',A,'double tick = move.ToClip(time - act.Start)','double tick = time - act.Start'),
('end not stretched',A,'start + clips.ToRule(clips.Ticks)','start + clips.Ticks'),
('aura not stretched',A,'moves.Of(acts[i].Move).ToClip(Time - acts[i].Start)','Time - acts[i].Start'),
('dragon not stretched',DS,'(float)move.ToClip(actor.Time - kick.Start)','(float)(actor.Time - kick.Start)'),
('coil at the wrong time',DS,'move.ToRule(q * JinwooEffects.DragonFree / Strike)','q'),
('dies not stretched',DS,'move.ToRule(JinwooEffects.DragonFree) + LongestWait','JinwooEffects.DragonFree + LongestWait'),
('rows not stretched',F,'stage.Moves.Of(show.Act.Move).ToRule(row.At)','row.At'),
('trail not stretched',F,'move.ToRule(move.Def.Feet[i].From)','move.Def.Feet[i].From'),
('trail end not stretched',F,'move.ToRule(move.Def.Feet[i].To)','move.Def.Feet[i].To'),
('joined not stretched',S,'Moves.Of(Move.R).ToRule(JinwooEffects.DragonFree)','JinwooEffects.DragonFree'),
('end 406',S,'act.Start + move.ToRule(move.Ticks)','act.Start + move.Ticks'),
('sweep',S,'Moves.Of(act.Move).ToRule(row.At)','row.At'),
('always 2.5 m',F,', stage.Moves.Kit.R.Shot.Value.WidthMm / 1000f',''),
('walk by the clock',A,'clip.MetresPerTick > 0f ? (walked','clip.MetresPerTick > 9f ? (walked'),
('shake on all of him',A,'if (moves.UpperBody[i] && (needed','if ((needed'),
('no shake',A,'into.Turns[i] = into.Turns[i] * (Quaternion.Inverse(other.Turns[i]) * fourth.Turns[i]);','{ }'),
('stand-in old',R+'Draw/StandIn.cs','kick.Dash.Value.FirstTick','40')]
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
