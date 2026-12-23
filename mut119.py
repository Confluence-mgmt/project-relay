import subprocess,sys
S='Server/Relay.Server/';C='Game/Packages/com.relay.core/Runtime/Sim/';P='Game/Packages/com.relay.protocol/Runtime/Protocol/Messages/';K='Game/Packages/com.relay.client/Runtime/Client/MatchClient.cs'
SV='Tests/Relay.Server.Tests';SI='Tests/Relay.Sim.Tests';CL='Tests/Relay.Client.Tests';PR='Tests/Relay.Protocol.Tests'
sv='ServerSmith|ServerNews|UnitVisibility';si='Smith|ReplayTests|CommandTests|IntakeTests';cl='SmithClient|MatchClient|Prediction';pr='Messages'
O='Game/Packages/com.relay.client/Runtime/Client/OwnHero.cs';H=C+'Loop/Stages/Smith/SmithStage.cs'
M=[
('ping translated again',S+'MatchHost.cs','intent.Verb == Verb.PingLane ? intent.TargetId : ','',SV,sv),
('five ticks',H,'pressed.Tick < CastingStage','pressed.Tick <= CastingStage',SI,si),
('three ticks',H,'pressed.Tick < CastingStage.BufferTicks','pressed.Tick < CastingStage.BufferTicks - 1',SI,si),
('dead keeps',H,'!world.SmithMemory.IsHere || !hero.IsAlive) continue;','!world.SmithMemory.IsHere) continue;\n                if (!hero.IsAlive) { hero.WaitingClaim = waited; continue; }',SI,si),
('refused takes place',H,'if (!tick.CastRefusals.Exists(r => r.Seat == later.Seat && r.Sequence == later.Sequence)) return true;','return true;',SI,si),
('walk takes place',H,' || later.Verb == Verb.Move || later.Verb == Verb.AttackTarget) continue',') continue',SI,si),
('LetGo ignored waiting',H,': (ClaimPress?)null;\n                if (!(waited',': waited;\n                if (!(waited',SI,si),
('not in hash',C+'World/HeroState.cs','            hasher.Add(WaitingClaim.HasValue);\n            WaitingClaim?.WriteTo(hasher);\n','',SI,'Heroes|SimulationTests|HeroState|Hash|Checksum'),
('only the bool in hash',C+'World/HeroState.cs','            WaitingClaim?.WriteTo(hasher);\n','',SI,'Heroes|SimulationTests|HeroState|Hash|Checksum|Smith|Replay'),
('client: order ignored',O,'_pressedF.Sequence > kept.Order.Sequence && ','',CL,cl),
('client: read ignored',O,'_pressedF.Sequence <= snapshot.LastSequence && ','',CL,cl),
('client: claim ignored',O,' && snapshot.Smith?.Claims.Any(c => c.HeroId == _seat + 1) == true','',CL,cl),
('client: never taken',O,' || IsTakenByF(_kept, snapshot)','',CL,cl),
]
for n,f,a,b,t,flt in M:
    s=open(f).read()
    if s.count(a)!=1: print('BAD',n,s.count(a),flush=True); continue
    open(f,'w').write(s.replace(a,b))
    e='|'.join('FullyQualifiedName~'+x for x in flt.split('|'))
    r=subprocess.run(['dotnet','test',t,'-p:Optimize=true','--nologo','-v','q','--filter','('+e+')&FullyQualifiedName!~ZReview'],capture_output=True,text=True)
    o=r.stdout+r.stderr
    fails=sorted({l.strip().split(' [')[0] for l in o.splitlines() if l.strip().endswith('[FAIL]')or'[FAIL]' in l})
    print(n,'->', 'BUILD ERROR '+[l for l in o.splitlines() if 'error' in l][0][:300] if 'error CS' in o else ('CAUGHT' if r.returncode else 'SURVIVED'),fails[:4],flush=True)
    open(f,'w').write(s)
