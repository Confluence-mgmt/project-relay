export DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1
python3 - <<'P'
import subprocess,re
C='Game/Packages/com.relay.core/Runtime/Sim/';D='Game/Packages/com.relay.client/Runtime/Client/';S='Server/Relay.Server/'
sm=C+'Loop/Stages/Smith/SmithStage.cs'
sv='Relay.Server.Tests';cl='Relay.Client.Tests';si='Relay.Sim.Tests'
B=[
('late: numbers skip','%s'%(S+'TeamView.cs'),'SmithEventMessage.From(tick, ++_lastSmithEvent, said)','SmithEventMessage.From(tick, _lastSmithEvent = Math.Max(1, _lastSmithEvent), said)',sv,'Who_comes_late'),
('late: does not see him',S+'TeamView.cs','SmithSnapshot.From(world.SmithMemory, world.Tick)','(seat == 1 ? null : SmithSnapshot.From(world.SmithMemory, world.Tick))',sv,'Who_comes_late'),
('late: hears nothing after',S+'MatchHost.cs','if (hero.Team == view.Team && _seats[hero.Seat] is Connection to) Send(to, ChannelLane.Reliable, length);\n                }\n            }\n\n            foreach (var announcement','if (hero.Team == view.Team && _seats[hero.Seat] is Connection to && to.FirstSequence + hero.Seat != 1) Send(to, ChannelLane.Reliable, length);\n                }\n            }\n\n            foreach (var announcement',sv,'Who_comes_late'),
('waits 5 ticks',sm,'pressed.Tick < CastingStage.BufferTicks','pressed.Tick <= CastingStage.BufferTicks',cl,'Held_early_counts'),
('waits 3 ticks',sm,'pressed.Tick < CastingStage.BufferTicks','pressed.Tick < CastingStage.BufferTicks - 1',cl,'Held_early_counts'),
('waits for ever, sim',sm,'if (world.Tick - pressed.Tick < CastingStage.BufferTicks) hero','hero',si,'F_makes_him_stand_still'),
('nothing replaces it',sm,': IsReplaced(tick, hero, pressed.Sequence)) continue;',': false) continue;',si,'An_early_F'),
('a walk replaces it',sm,' || later.Verb == Verb.Move || later.Verb == Verb.AttackTarget) continue;',') continue;',si,'An_early_F'),
('a refused button replaces it',sm,'if (!tick.CastRefusals.Exists(r => r.Seat == later.Seat && r.Sequence == later.Sequence)) return true;','return true;',si,'An_early_F'),
('letting go keeps it',sm,'if (order is SmithOrder now) waited =','if (order is SmithOrder now && now.Kind == SmithOrderKind.Claim) waited =',si,'An_early_F'),
('not in the checksum',C+'World/HeroState.cs','            WaitingClaim?.WriteTo(hasher);\n','',si,'WorldState'),
('not cleared when he dies',sm,'                hero.WaitingClaim = null;\n                if (!world.SmithMemory.IsHere || !hero.IsAlive) continue;','                if (!world.SmithMemory.IsHere || !hero.IsAlive) continue;\n                hero.WaitingClaim = null;',si,'An_early_F'),
('client asks again',D+'MatchClient.cs','                    if (State.Seat is int seat) Own?.Take(State.Newest!, seat);\n','                    if (State.Seat is int seat) Own?.Take(State.Newest!, seat);\n                    if (State.Newest!.Smith?.IsKneeling == true) SayF(Verb.Claim);\n',cl,'Nobody_asks_again'),
('client keeps the skill',D+'OwnHero.cs',' || IsTakenByF(_kept, snapshot)','',cl,'F_takes_away'),
('without the numbers',D+'OwnHero.cs','_pressedF.Sequence > kept.Order.Sequence && ','',cl,'F_takes_away'),
('before it was read',D+'OwnHero.cs',' && _pressedF.Sequence <= snapshot.LastSequence','',cl,'F_takes_away'),
('without a claim',D+'OwnHero.cs',' && snapshot.Smith?.Claims.Any(c => c.HeroId == _seat + 1) == true','',cl,'F_takes_away'),
('F has a count of its own',C+'Intake/CommandIntake.cs','new SmithOrder(command.Seat, command.Sequence, kind)','new SmithOrder(command.Seat, tick.SmithOrders.Count + 1, kind)',si,'F_counts_with'),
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
