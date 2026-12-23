export PATH="$HOME/.dotnet:/opt/dotnet:$PATH"
cat > /tmp/m.py <<'P'
import subprocess,re
R='Game/Assets/Relay/Runtime/'
M=[
('hidden hero keeps his body','Heroes/HeroStage.cs','if (actor.IsShown) Hide(actor);',''),
('hit without event: every release hits','Heroes/HeroStage.cs','case SimEventKind.Damage:\n','case SimEventKind.Miss:\n                case SimEventKind.Damage:\n'),
('any status stuns','Heroes/HeroStage.cs','if ((StatusKind)e.Amount == StatusKind.Stun) Stun','Stun'),
('one hit counted twice','Heroes/HeroStage.cs','if (e.CastId == lastHitCast && e.Tick == lastHitTick && e.TargetId == lastHitTarget) return;',''),
('others stunned twice as long','Heroes/HeroStage.cs','e.Tick + ShortestStun)','e.Tick + 2 * ShortestStun)'),
('dash not in the past','Heroes/HeroStage.cs','cast.Slot == AbilitySlot.E && !cast.IsOwn ? behind : 0','0'),
('winners: everybody','Heroes/HeroStage.cs','|| actor.Pose.Team != winner',''),
('power from buff not read','Heroes/HeroStage.cs','actor.GainPower(actor.FromServer(buff.EndTick','if (actor.Time < 0) actor.GainPower(actor.FromServer(buff.EndTick'),
('jump glides','Heroes/HeroActor.cs','if (isNew || hasJumped) pastCount = 0;','if (isNew) pastCount = 0;'),
('left-right turned round','Heroes/HeroActor.cs','Angle(act.Facing, way) / (Math.PI / 4)','-Angle(act.Facing, way) / (Math.PI / 4)'),
('lean the wrong way','Heroes/HeroFigure.cs','new Quaternion(leanTo.Y * sin, 0f, -leanTo.X * sin','new Quaternion(-leanTo.Y * sin, 0f, leanTo.X * sin'),
('ghost follows him','Heroes/HeroView.cs','var (place, facing) = actor.At(start);','var (place, facing) = actor.At(actor.Time);'),
('aura never set','Heroes/HeroView.cs','figures[seat].Light(actor.Aura(),','figures[seat].Light(0f,'),
('aura operations swapped','Heroes/HeroView.cs','aura.SetFloat(Operation, (float)UnityEngine.Rendering.BlendOp.Max)','aura.SetFloat(Operation, (float)UnityEngine.Rendering.BlendOp.Min)'),
('fault in Follow ends the match','Duel/DuelScreen.cs','                DropBodies(e);','                throw new Exception("x", e);'),
('bones not hung on him','Heroes/HeroBody.cs','Joints[i] * -1f','Joints[i]'),
('own stun read first','Heroes/HeroStage.cs','cues.Add(new HeroCue(CueKind.Stunned','_ = (new HeroCue(CueKind.Stunned'),
('guard fire on facing of now','Heroes/HeroFire.cs','row.Follow ? show.Of.Pose.Position','!row.Follow ? show.Of.Pose.Position'),
]
def t():
    p=subprocess.run(['dotnet','test','Tests/Unity/Relay.Game.CloudTests','--nologo','-v','q'],capture_output=True,text=True)
    o=p.stdout+p.stderr
    if 'error CS' in o: return 'BUILD '+re.search(r'error CS.*',o).group(0)[:150]
    return 'SURVIVED' if p.returncode==0 else 'killed '+' '.join(re.findall(r'Failed!.*',o)[:1])
print('base',t(),flush=True)
for n,f,a,b in M:
    s=open(R+f).read()
    if s.count(a)<1: print(n,'NOT FOUND');continue
    open(R+f,'w').write(s.replace(a,b,1)); print(n,'->',t(),flush=True); open(R+f,'w').write(s)
P
python3 /tmp/m.py
