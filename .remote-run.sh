export PATH="$HOME/.dotnet:$PATH"
python3 -m pip install --break-system-packages -q numpy==2.5.3 pillow scipy 2>&1 | tail -1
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
cat > /tmp/m2.py <<'P'
import subprocess,re
exec(open('/tmp/m.py').read().split('def t():')[0].split('M=[')[0]); src=open('/tmp/m.py').read(); exec('def t():'+src.split('def t():')[1].split("print('base'")[0])
M=[('own copies: no copy of skin','Heroes/HeroView.cs','skin = new Material(skin) { renderQueue = SkinQueue };',''),
('copy without queue','Heroes/HeroView.cs','hair = new Material(hair) { renderQueue = HairQueue };','hair = new Material(hair);'),
('own not destroyed','Heroes/HeroView.cs','foreach (Material material in own) UnityEngine.Object.Destroy(material);',''),
('read own before follow','Heroes/HeroView.cs','            Stage.Follow(poses, units, session.Casts, session.Picture.Now, session.Clock.Shown);\n            Stage.ReadOwn(state.Newest, session.Client.HeroId);','            Stage.ReadOwn(state.Newest, session.Client.HeroId);\n            Stage.Follow(poses, units, session.Casts, session.Picture.Now, session.Clock.Shown);')]
for n,f,a,b in M:
    s=open(R+f).read()
    if a not in s: print(n,'NOT FOUND'); continue
    open(R+f,'w').write(s.replace(a,b,1)); print(n,'->',t(),flush=True); open(R+f,'w').write(s)
P
python3 /tmp/m2.py
cat > /tmp/m3.py <<'P'
import subprocess,struct,json
from pathlib import Path
import sys; sys.path.insert(0,'Tools/unity'); import bake
O=Path('Game/Assets/Relay/Resources/Heroes/Jinwoo'); N=Path('Tools/unity/made-from.json'); RIG=Path('Tools/animation/rigs/jinwoo.json')
def t():
    r=subprocess.run([sys.executable,'-B','-m','unittest','discover','Tools/effects/tests'],capture_output=True,text=True); return ','.join(x.split()[1] for x in r.stderr.splitlines() if x.startswith(('FAIL:','ERROR:'))) or 'SURVIVED'
print('py base',t())
def go(n,files,f):
    old={p:p.read_bytes() for p in files}; f(); print(n,'->',t(),flush=True); [p.write_bytes(b) for p,b in old.items()]
for p in ('Colour','Relief','Metal','HairColour'):
    go(p+' one byte',[O/f'{p}.png'],lambda: (O/f'{p}.png').write_bytes((O/f'{p}.png').read_bytes()+b'x'))
def rig(i,d):
    j=json.loads(RIG.read_text()); j['bones'][i]['head'][2]+=d; RIG.write_text(json.dumps(j))
go('rig joint 1 mm',[RIG],lambda: rig(14,.001))
def par():
    j=json.loads(RIG.read_text()); j['bones'][16]['parent']='chest'; RIG.write_text(json.dumps(j))
go('rig other parent',[RIG],par)
def body():
    b=bytearray((O/'body.bytes').read_bytes()); at=12
    for _ in range(14): at+=b[at]+1+14
    q=at+b[at]+1+2; struct.pack_into('<f',b,q+4,struct.unpack_from('<f',b,q+4)[0]+.01); (O/'body.bytes').write_bytes(b); n=json.loads(N.read_text()); n['body']=bake.digest(O/'body.bytes'); N.write_text(json.dumps(n))
go('body joint moved, hash renewed',[O/'body.bytes',N],body)
P
python3 -B /tmp/m3.py
