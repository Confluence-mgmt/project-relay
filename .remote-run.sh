export PATH="$HOME/.dotnet:/opt/dotnet:$PATH"
cat > /tmp/m88.py <<'P'
import subprocess,re
R='Game/Assets/Relay/Runtime/'; H=R+'Heroes/'
A,S,F,V,B,J,P,D=H+'HeroActor.cs',H+'HeroStage.cs',H+'HeroFire.cs',H+'HeroView.cs',H+'HeroBody.cs',H+'JinwooMoves.cs',H+'BodyPose.cs',R+'Draw/DuelPainter.cs'
M=[('none',S,'',''),
('T-090: 2.35 m must pass',H+'JinwooEffects.cs','LungeFar = 4f','LungeFar = 2.35f'),
('hit shown on release',S,'note.LastRelease = e.Tick;\n','note.LastRelease = e.Tick; Hit(e);\n'),
('block for the attacker',S,'HeroActor actor = Actor(e.TargetId);\n            if (actor == null || !actor.IsShown || !actor.Pose.IsAlive) return;\n            double start','HeroActor actor = Actor(e.SourceId);\n            if (actor == null || !actor.IsShown || !actor.Pose.IsAlive) return;\n            double start'),
('guard gives power without a block',S,'act.IsFollowed = true;\n                act.Facing = cast.Facing;','act.IsFollowed = true; if (act.Move == Move.W) actor.GainPower(act.Start);\n                act.Facing = cast.Facing;'),
('any status stuns',S,'if ((StatusKind)e.Amount == StatusKind.Stun) Stun','Stun'),
('one hit counts twice',S,'if (e.CastId == lastHitCast && e.Tick == lastHitTick && e.TargetId == lastHitTarget) return;',''),
('heavy is light',S,'EffectRow[] rows = isLast ? clips.Def.Last','EffectRow[] rows = isLast && Now < 0 ? clips.Def.Last'),
('cast starts when first seen',S,'double start = actor.Time - (time - cast.StartTick);','double start = actor.Time;'),
('windup starts when first seen',S,'double start = actor.Time - (casts.TimeOf(id, now) - (windup.ReleaseTick - hit));','double start = actor.Time;'),
('blows of a part tell nothing',S,'if (cast.IsPart) FindPlace(actor, act, cast, time);',''),
('dragon alone shows no kick',S,'- CastBook.Kit.R.Shot.Value.ReleaseTick;',';'),
('cancel not seen',S,'casts.LastPunch(id) >= act.ReleaseTick - 1)) BreakOff(actor, act);','casts.LastPunch(id) >= act.ReleaseTick - 1)) { }'),
('stun has no end',S,'if (act.Move == Move.Stun) act.End = actor','if (act.Move == Move.Stun) act.End = 100 + actor'),
('own stun ends with the guess',S,'stunnedUntil[heroId - EntityIds.FirstHero] = end;\n','stunnedUntil[heroId - EntityIds.FirstHero] = Math.Min(end, newest.Tick);\n'),
('fire stays in the fog',S,'if (shows[i].Of == actor) shows[i] = default;',''),
('losers celebrate',S,'|| actor.Pose.Team != winner',''),
('another match keeps fire',S,'Array.Clear(shows, 0, shows.Length);',''),
('everybody has a body',S,'if (isHis(seat)) actors','actors'),
('rows play after a cut',F,'|| show.Act != null && start > show.Act.Cut',''),
('streak ahead of him',F,'if (row.Span) width = Math.Max(0.05f,','if (row.Span) width = Math.Max(4.5f,'),
('fire stops short of him',F,'if (row.Bridge && metres > 0f)','if (row.Bridge && metres > 99f)'),
('memory on every frame',F,'Vector3 middle = Base','var _ = new int[4]; Vector3 middle = Base'),
('pose never waits',A,'if (since >= 0 && since < ticks) return at + since * 0.1;',''),
('pose waits long after',A,'if (at - (act.Start + landed) > LatestPause) return;',''),
('walk does not free him',A,'metresPerTick < 0.4f) act.End = Time;','metresPerTick < 0.4f) { }'),
('lunge ignores distance',A,'act.Metres = act.LastMetres < 0 ? then','act.Metres = act.LastMetres < 0 ? 2f'),
('always the right fist',A,'isNextLeft = !isNextLeft;',''),
('q faces where he walks',A,'MapPoint to = isAimed ? newest.Facing : Pose.Facing;','MapPoint to = Pose.Facing;'),
('q walks to the wrong side',A,': Angle(act.Facing, way) /',': -Angle(act.Facing, way) /'),
('dead burn on',A,'PowerFrom = LongAgo;\n                foreach (Act act in acts) CutOff(act);',''),
('found dead falls first',A,'isNew ? time + LongAgo : time','time'),
('back to life with old moves',A,'else if (pose.IsAlive && !wasAlive && !isNew) Forget(EntityId, pose);',''),
('step beyond the end',A,'if (tick < points[0] || tick > points[points.Length - 2]) return 0f;',''),
('legs of the arms only',P,'if ((only == null || only[i]) && (needed','if ((needed'),
('no hair part',B,'mesh.subMeshCount = 5;','mesh.subMeshCount = 6;'),
('rings gone',D,'if (poses[i].IsAlive) DrawRings','if (!poses[i].IsAlive) DrawRings'),
('stand in and body',D,'if (bodies == null || !bodies.Has(poses[i].EntityId)) DrawHero','DrawHero'),
('plain dragon too',D,'if (!IsReal(casts.Shots[i].SourceId)) DrawDragon','DrawDragon'),
('ghosts stay',V,'part <= 0f || part >= 1f','part <= 0f'),
('skin after the glow',V,'SkinQueue = 2350','SkinQueue = 2305'),
('guard never comes down',S,'actor.Release(act, actor.Time);','{ }'),
('held guard opens the arms',S,'if (isUp && Moves.Of(guard.Move).Hold != null)','if (isUp && Moves.Of(guard.Move).Hold == null && Now < 0)'),
('no shake',A,'act.Shaken = at;','act.Released = act.Released;'),
('held fire goes out',F,'row.Life && !row.Held ||','row.Life ||'),
('legs stand under a punch',H+'JinwooEffects.cs','rows: BasicR, hit: BasicHit, free: 7f, legs: true','rows: BasicR, hit: BasicHit, free: 7f'),
('no end to a sound',S,'cues.Add(new HeroCue(CueKind.BrokenOff','_ = (new HeroCue(CueKind.BrokenOff'),
('cues heard again',S,'            cues.Clear();','')]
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
