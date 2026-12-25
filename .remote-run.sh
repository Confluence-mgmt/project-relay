cat > /tmp/b.py <<'E'
import subprocess
P='Game/Packages/com.relay.core/Runtime/Sim/'; Q='Game/Packages/com.relay.protocol/Runtime/Protocol/Messages/'; C='Game/Packages/com.relay.client/Runtime/Client/'
S='Tests/Relay.Sim.Tests'; F='Sable|AreaAndShield|GroundAnswer|WorldStateTests'
A=P+'World/GroundArea.cs'; G=P+'Casting/GroundAreas.cs'; W=P+'World/WorldState.cs'; K=P+'Heroes/Sable/SableKit.cs'
CL=('Tests/Relay.Client.Tests','PredictionTests'); SV=('Tests/Relay.Server.Tests','VisibilityTests'); PR=('Tests/Relay.Protocol.Tests','MessageTests'); SI=(S,F)
M=[
('client: never lets go',G,'Release(world, hero, cast.CastId);\n            foreach','{ }\n            foreach',CL),
('friends are filled too','Game/Assets/Relay/Runtime/Ground/GroundPainter.cs','if (isHostile) Fill(','Fill(',('Tests/Unity/Relay.Game.CloudTests','LineUpWindow')),
('no second edge','Game/Assets/Relay/Runtime/Ground/GroundPainter.cs','if (isHostile) Lay(ring','if (isHostile && size < 0) Lay(ring',('Tests/Unity/Relay.Game.CloudTests','LineUpWindow')),
('the window forgets the ground','Game/Assets/Relay/Runtime/Duel/DuelScreen.cs','if (Session.Client.Own != null) ground.Draw(','if (Session.Client.Own == null) ground.Draw(',('Tests/Unity/Relay.Game.CloudTests','LineUpWindow')),
]
for name,f,a,b,(proj,flt) in M:
    s=open(f).read()
    if s.count(a)<1: print('NOT FOUND',name,flush=True); continue
    open(f,'w').write(s.replace(a,b,1))
    r=subprocess.run(['dotnet','test',proj,'--filter','|'.join('FullyQualifiedName~'+x for x in flt.split('|'))],capture_output=True,text=True)
    out=r.stdout+r.stderr
    fails=[l.strip().split(' [')[0].split('.')[-1] for l in out.split('\n') if l.strip().startswith('Failed ')]
    if 'error CS' in out: print('NO BUILD',name,[l for l in out.split('\n') if 'error CS' in l][0][:200],flush=True)
    else: print('SURVIVED' if not fails else 'caught',name,fails[:4],flush=True)
    open(f,'w').write(s)
E
python3 /tmp/b.py
