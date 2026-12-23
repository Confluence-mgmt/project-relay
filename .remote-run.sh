export DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1
python3 - <<'P'
import subprocess,re
C='Game/Packages/com.relay.core/Runtime/Sim/';D='Game/Packages/com.relay.client/Runtime/Client/';S='Server/Relay.Server/'
sm=C+'Loop/Stages/Smith/SmithStage.cs'
sv='Relay.Server.Tests';cl='Relay.Client.Tests';si='Relay.Sim.Tests'
B=[
('not cleared when he dies',sm,'                hero.WaitingClaim = null;\n                if (!world.SmithMemory.IsHere || !hero.IsAlive) continue;','                if (!world.SmithMemory.IsHere || !hero.IsAlive) continue;\n                hero.WaitingClaim = null;',si,'An_early_F'),
('rams gone a tick early','Game/Packages/com.relay.protocol/Runtime/Protocol/Messages/SmithSnapshot.cs','r.WaveTick >= tick ?','r.WaveTick > tick ?',sv,'Claims_travel'),
('rams a tick too long','Game/Packages/com.relay.protocol/Runtime/Protocol/Messages/SmithSnapshot.cs','r.WaveTick >= tick ?','r.WaveTick >= tick - 1 ?',sv,'Claims_travel'),
]
for name,f,a,b,t,flt in B:
    s=open(f).read()
    if s.count(a)!=1: print('BAD PATTERN',name,s.count(a)); continue
    open(f,'w').write(s.replace(a,b))
    r=subprocess.run(['timeout','120','dotnet','test','Tests/'+t,'--nologo','--filter','FullyQualifiedName~'+flt],capture_output=True,text=True).stdout
    v='caught' if 'Failed!' in r else 'DOES NOT BUILD '+''.join(re.findall(r'error.*',r)[:1]) if 'error' in r else 'SURVIVED' if 'Passed!' in r else 'NO TEST '+r[-200:]
    print(v,'|',name,flush=True)
    open(f,'w').write(s)
P
