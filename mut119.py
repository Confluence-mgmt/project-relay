import subprocess,sys
S='Server/Relay.Server/';C='Game/Packages/com.relay.core/Runtime/Sim/';P='Game/Packages/com.relay.protocol/Runtime/Protocol/Messages/';K='Game/Packages/com.relay.client/Runtime/Client/MatchClient.cs'
SV='Tests/Relay.Server.Tests';SI='Tests/Relay.Sim.Tests';CL='Tests/Relay.Client.Tests';PR='Tests/Relay.Protocol.Tests'
sv='ServerSmith|ServerNews|UnitVisibility';si='Smith|ReplayTests|CommandTests|IntakeTests';cl='SmithClient|MatchClient|Prediction';pr='Messages'
M=[
('late: no events',S+'MatchHost.cs','_seats[hero.Seat] is Connection to) Send(to, ChannelLane.Reliable, length);\n                }\n            }\n\n            foreach (var announcement','_seats[hero.Seat] is Connection to && to.Since < 1000) Send(to, ChannelLane.Reliable, length);\n                }\n            }\n\n            foreach (var announcement',SV,sv),
('late: not in snapshot',S+'MatchHost.cs','if (!isLast) view = to.Baselines','if (to.Since > 1000) view = new SnapshotMessage(view.Tick, view.LastSequence, view.Heroes, view.Own!, view.Match, view.Ramparts);\n                if (!isLast) view = to.Baselines',SV,sv),
('delta drops him',P+'SnapshotMessage.cs','MatchChange.Between(baseline.Match, Match), Ramparts, Smith)','MatchChange.Between(baseline.Match, Match), Ramparts, null)',PR,pr),
('hero hidden in event',S+'TeamView.cs','SmithEventKind.Expired: return SmithEventMessage.From(tick, ++_lastSmithEvent, said);','SmithEventKind.Expired: return !EntityIds.IsHero(said.HeroId) || Sees(said.HeroId) ? SmithEventMessage.From(tick, ++_lastSmithEvent, said) : null;',SV,sv),
('Smith unseen source',S+'TeamView.cs','entityId == EntityIds.Smith || _seen','_seen',SV,sv),
('taker via sight',S+'TeamView.cs','(e.Kind == MatchEventKind.GoldEarned || e.Kind == MatchEventKind.HeroFell) ? e','(e.Kind == MatchEventKind.GoldEarned) ? e',SV,sv),
('event tick off',S+'MatchHost.cs','view.Tell(said, World.Tick - 1)','view.Tell(said, World.Tick)',SV,sv),
('not recorded',C+'Replay/ReplayRecorder.cs','foreach (var accepted in tick.SmithCommands) _commands.Add(new ReplayCommand(_tick, accepted));','',SI,si),
('wall does not break',C+'Loop/Stages/Smith/SmithStage.cs',' || tick.PutAside.Contains(hero.EntityId)','',SI,si),
('number lost',C+'Intake/CommandIntake.cs','new SmithOrder(command.Seat, command.Sequence, kind)','new SmithOrder(command.Seat, 0, kind)',SI,si),
('any lane',C+'Intake/CommandIntake.cs','(RejectReason?)null : RejectReason.UnknownLane','(RejectReason?)null : (RejectReason?)null',SV,sv),
('late F dropped',K,'if (_late is Verb late) SayF(late);','',CL,cl),
('F replaced',K,'AbilitySlots.Of(verb) == null && !IsForSmith(verb)','AbilitySlots.Of(verb) == null',CL,cl),
('F predicted',K,'if (!IsForSmith(verb)) Own?','Own?',CL,cl),
('asks every time',K,'kneels && !_kneeled && _holdsF','kneels && _holdsF',CL,cl),
('LetGo keeps holding',K,'_holdsF = false;','',CL,cl),
('rams one tick short',P+'SmithSnapshot.cs','r.WaveTick >= tick ? new','r.WaveTick > tick ? new',SV,sv),
('rams stay for ever',P+'SmithSnapshot.cs','ram is SmithRam r && r.WaveTick >= tick','ram is SmithRam r',SV,sv),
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
