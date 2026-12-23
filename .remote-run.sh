export PATH="$HOME/.dotnet:/opt/dotnet:$PATH"
cat > /tmp/m88.py <<'P'
import subprocess,re
R='Game/Assets/Relay/Runtime/'; H=R+'Heroes/'
DS=H+'DragonShape.cs'
A,S,F,V,B,J,P,D=H+'HeroActor.cs',H+'HeroStage.cs',H+'HeroFire.cs',H+'HeroView.cs',H+'HeroBody.cs',H+'JinwooMoves.cs',H+'BodyPose.cs',R+'Draw/DuelPainter.cs'
M=[('none',S,'',''),
('parry shown on cast',S,'act.IsFollowed = true;\n                act.Facing = cast.Facing;','act.IsFollowed = true; if (act.Move == Move.W && act.Parries == 0) actor.Shake(act, act.Start);\n                act.Facing = cast.Facing;'),
('guard never comes down',S,'actor.Release(act, actor.Time);','{ }'),
('guard ends with a parry',S,'            actor.Shake(held, start);','            actor.Shake(held, start); actor.Release(held, start);'),
('joined behind his arms not seen',S,'held ??= actor.Begin(Move.W, start - Moves.Of(Move.W).Ticks,','held ??= actor.Begin(Move.W, start,'),
('second parry as large',S,'IsAgain = held.Parries > 1','IsAgain = held.Parries > 9'),
('no shake',A,'into.Turns[i] = into.Turns[i] * (Quaternion.Inverse(other.Turns[i]) * fourth.Turns[i]);','{ }'),
('arms do not go down',A,'if (over < 0 || move.Lower == null) return;','return;'),
('walks behind arms the wrong way',A,'MixWay(move.Walk, act, 0','MixWay(move.Ways ?? move.Walk, act, 9'),
('no step under a punch',A,'act.Stepped = act.LastMetres < 0 ? walks','act.Stepped = act.LastMetres < 0 ? 0f * walks'),
('step guessed too far',A,'metresPerTick * (float)Math.Max(0, left)','metresPerTick * 3f * (float)Math.Max(0, left)'),
('steady arc goes out',F,'row.Life && !row.Held ||','row.Life ||'),
('shadow flies',F,'if (high < 0.05f) return;','return;'),
('no flames on the dragon',F,'                Burn(dragons[seat]);',''),
('dragon flies on a guess',DS,'if (shot != null && free >= 0f)\n            {','if (free >= -1f)\n            {'),
('dragon forever',DS,'JinwooEffects.DragonFree + LongestWait','JinwooEffects.DragonFree + 900'),
('dragon at the wrong place',DS,'* JinwooEffects.DragonAhead;','* 3f;'),
('coil too wide',DS,'JinwooEffects.DragonCoil + 0.05f','JinwooEffects.DragonCoil + 5f'),
('covers him',DS,'(shot == null ? 1f / 3f','(shot == null ? 1f'),
('head turned round',DS,'right = Unit(Vector3.Cross(Sky - bend * 1.6f, ahead)','right = Unit(Vector3.Cross(ahead, Sky - bend * 1.6f)'),
('comes back',F,'if (shot == null && kick != null && kick.HasLet) kick = null;',''),
('burnt out dragon hangs on',DS,'(float)Math.Max(0, age - flight) / JinwooEffects.DragonFade','0f'),
('plain dragon too',D,'!bodies.HasDragon(casts.Shots[i].SourceId)','true'),
('no dragon without a shader',V,'Fire.HasDragon = scales != null;',''),
('dragon memory',DS,'            count = 0;\n            float free','            count = 0; var _ = new int[3];\n            float free')]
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
