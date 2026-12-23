export A0=0
export DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1
python3 - <<'P'
import subprocess,re
C='Game/Packages/com.relay.core/Runtime/Sim/';P='Game/Packages/com.relay.protocol/Runtime/Protocol/Messages/';D='Game/Packages/com.relay.client/Runtime/Client/';S='Server/Relay.Server/'
sv='Relay.Server.Tests';cl='Relay.Client.Tests';si='Relay.Sim.Tests';pr='Relay.Protocol.Tests'
B=[
('lane 3 let through',C+'Intake/CommandIntake.cs','(RejectReason?)null : RejectReason.UnknownLane','(RejectReason?)null : (RejectReason?)null',sv,'Claims_travel'),
('lanes swapped',C+'Intake/CommandIntake.cs','? SmithOrderKind.PingUpper : SmithOrderKind.PingLower','? SmithOrderKind.PingLower : SmithOrderKind.PingUpper',sv,'Claims_travel'),
('let go is claim',C+'Intake/CommandIntake.cs','Verb.LetGo => SmithOrderKind.LetGo','Verb.LetGo => SmithOrderKind.Claim',sv,'Claims_travel'),
('duel takes ping',C+'Intake/CommandIntake.cs','if (tick.Field == null) return RejectReason.UnknownVerb;','',sv,'A_duel_has_no_Smith'),
('not recorded',C+'Replay/ReplayRecorder.cs','foreach (var accepted in tick.SmithCommands) _commands.Add(new ReplayCommand(_tick, accepted));','',si,'Claims_are_recorded'),
('taker not said',C+'Loop/Stages/Economy/EconomyStage.cs','victim.EntityId, taker, amount','victim.EntityId, amount',sv,'The_taker_has_a_name'),
('wall breaks no claim',C+'Casting/Ramparts.cs','tick.PutAside.Add(hero.EntityId);','',si,'What_ends_a_claim'),
('bodies break it',C+'Movement/MovementStage.cs','bodies[i].Position = places[i];','if (bodies[i].Position != places[i]) tick.PutAside.Add(bodies[i].EntityId); bodies[i].Position = places[i];',si,'What_ends_a_claim'),
('red not told of seals',S+'TeamView.cs','                case SmithEventKind.SealBroken:\n','                case SmithEventKind.SealBroken when Team == Team.Blue:\n',sv,'Both_teams_see_the_same'),
('Smith nameless',S+'TeamView.cs','entityId == EntityIds.Smith || ','',sv,'Both_teams_see_the_same'),
('wrong tick',S+'MatchHost.cs','view.Tell(said, World.Tick - 1)','view.Tell(said, World.Tick)',sv,'Both_teams_see_the_same'),
('snapshot without him',S+'TeamView.cs','ramparts, smith);','ramparts);',sv,'Who_comes_late'),
('late one hears old numbers',S+'TeamView.cs','++_lastSmithEvent','_lastSmithEvent = 1',sv,'Who_comes_late'),
('rams for ever',P+'SmithSnapshot.cs','r.WaveTick >= tick ?','r.WaveTick >= 0 ?',sv,'Claims_travel'),
('client does not ask again',D+'MatchClient.cs','WatchSmith(State.Newest!.Smith);','',cl,'Held_early_counts'),
('asks on every snapshot',D+'MatchClient.cs','kneels && !_kneeled && ','kneels && ',cl,'Held_early_counts'),
('asks without F',D+'MatchClient.cs','_holdsF = false;','',cl,'Only_who_holds'),
('asks though claiming',D+'MatchClient.cs',' && !smith!.Claims.Any(c => c.HeroId == HeroId)','',cl,'Only_who_holds'),
('let go lost',D+'MatchClient.cs','if (_late is Verb late) SayF(late);','',cl,'Nothing_of_F'),
('F replaces a walk',D+'MatchClient.cs','AbilitySlots.Of(verb) == null && !IsForSmith(verb);','AbilitySlots.Of(verb) == null;',cl,'F_takes_no_order'),
('copies come out',D+'ClientState.cs','if (said.Number <= _lastSmithNumber) return false;','',cl,'What_he_did'),
('delta forgets him',P+'SnapshotMessage.cs','own ?? baseline.Own!'.replace('own','Own',1)+', match, Ramparts, Smith)','Own ?? baseline.Own!, match, Ramparts, null)',pr,'All_of_him'),
('two claims of one',P+'SmithSnapshot.cs','Claims[j].HeroId == Claims[i].HeroId || ','',pr,'What_cannot_be'),
('any field goes',P+'SmithEventMessage.cs','Lane.HasValue == (Kind == SmithEventKind.Claimed)','true',pr,'Every_kind_of_event'),
('client predicts a stop',D+'MatchClient.cs','if (!IsForSmith(verb)) Own?.Give(order);','Own?.Give(IsForSmith(verb) ? new OwnOrder(Verb.Stop, 0, default) : order);',cl,'The_client_predicts_nothing'),
]
import os
for name,f,a,b,t,flt in B[int(os.environ.get('A0','0'))::3]:
    s=open(f).read()
    if s.count(a)!=1: print('BAD PATTERN',name,s.count(a)); continue
    open(f,'w').write(s.replace(a,b))
    r=subprocess.run(['timeout','100']+['dotnet','test','Tests/'+t,'--nologo','--filter','FullyQualifiedName~'+flt],capture_output=True,text=True).stdout
    v='caught' if 'Failed!' in r else 'DOES NOT BUILD '+''.join(re.findall(r'error.*',r)[:1]) if 'error' in r else 'SURVIVED' if 'Passed!' in r else 'NO TEST '+r[-200:]
    print(v,'|',name,flush=True)
    open(f,'w').write(s)
P
