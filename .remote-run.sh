cat > /tmp/m.py <<'P'
import subprocess,re
R='Server/Relay.Service/'
M=[
('ticket works twice','SeatGate.cs','if (_tickets.Remove(Secrets.HashOf(join.Token.Span), out var ticket)','if (_tickets.TryGetValue(Secrets.HashOf(join.Token.Span), out var ticket)'),
('ticket lives for ever','SeatGate.cs',' && _now < ticket.EndsAt',''),
('older tickets stay good','SeatGate.cs','_tickets.Remove(old);','_ = old;'),
('gate lets a bad token through','SeatGate.cs','byte[] seatToken = Array.Empty<byte>();','byte[] seatToken = join.Token.ToArray();'),
('client says its name','SeatGate.cs','(SeatToken.For(ticket.Seat), ticket.Name)','(SeatToken.For(ticket.Seat), join.Name)'),
('old connection stays','SeatGate.cs','before.CutOff();','_ = before;'),
('new one does not wait for the old','SeatGate.cs','from.WaitsFor = before;',''),
('anyone gets a token','Lobby.cs','|| SeatIn(match.Plan, player) is not int his) return','|| (SeatIn(match.Plan, player) ?? 0) is not int his) return'),
('anyone sees a result','Lobby.cs','return SeatIn(ended.Plan, player) == null ? null : new','return new'),
('second result wins','Lobby.cs','if (_results.TryGetValue(id, out var known))','if (_results.Remove(id, out var known) && false)'),
('void match is still heard','Lobby.cs','if (match.IsGone) return;\n                match.HeardAt','match.HeardAt'),
('no ready limit','Lobby.cs','match.Port == 0 && now - match.Since','match.Port == 0 && now + match.Since < 0 && now - match.Since'),
('no heartbeat limit','Lobby.cs','else if (silent >= limit) End','else if (silent >= 100 * limit) End'),
('dead server not noticed','Lobby.cs','if (match.KillAt == null) End(match, MatchOutcome.Void, FinishReason.ServerFault, 0, "its server has ended','if (match.Port < 0) End(match, MatchOutcome.Void, FinishReason.ServerFault, 0, "its server has ended'),
('left room keeps its server','Lobby.cs','if (match.KillAt == null && wanted.All','if (match.Port < 0 && wanted.All'),
('no end for a server with a result','Lobby.cs','if (at <= now) Remove(match);','_ = at;'),
('start limit off','Lobby.cs','if (isTooOften || _running','if (_running'),
('match limit off','Lobby.cs','if (isTooOften || _running.Count >= _settings.MostMatches)','if (isTooOften)'),
('blue and red turned round','Lobby.cs','outcome == MatchOutcome.BlueWins ? RoomSide.West','outcome == MatchOutcome.BlueWins ? RoomSide.East'),
('old session stays','Lobby.cs','if (_sessionOf.TryGetValue(id, out var before)) End(before);','if (_sessionOf.Remove(id, out var before)) _ = before;'),
('idle session stays','Lobby.cs','session.UsedAt + _settings.IdleSession.TotalMilliseconds <= now ||',''),
('session for ever','Lobby.cs','|| session.Since + _settings.LongestSession.TotalMilliseconds <= now',''),
('sessions of an address without limit','Lobby.cs','if (here.Length >= _settings.SessionsPerAddress) End','if (here.Length < 0) End'),
('any host name','ServiceHost.cs','if (!OwnNames.Contains(context.Request.Host.Host))','if (context.Request.Host.Host == "")'),
('no limit of connections','ServiceHost.cs','if (count <= _settings.ConnectionsPerAddress) await','if (count >= 0) await'),
('limit of rate is for all together','ServiceHost.cs','Bucket($"player {player.Value}"','Bucket("all"'),
('strangers share the rate','ServiceHost.cs','Bucket($"address {AddressOf(context)}"','Bucket("address"'),
('no body limit','ServiceHost.cs','kestrel.Limits.MaxRequestBodySize = MostBodyBytes;',''),
('unknown fields are fine','ServiceHost.cs','json.UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow;',''),
('numbers for actions','ServiceHost.cs','allowIntegerValues: false','allowIntegerValues: true'),
('no session needed','ServiceHost.cs','PlayerOf(context.HttpContext) == null ? No','PlayerOf(context.HttpContext) == null && context.HttpContext.Request.Path == "/" ? No'),
('versions not compared','ServiceHost.cs','if (request.Protocol != MessageCodec.ProtocolVersion || request.Build != GameVersion.Build || request.Rules != RulesText)','if (request.Protocol != MessageCodec.ProtocolVersion)'),
('second question does not end the first','ServiceHost.cs','try { before?.Cancel(); }','try { _ = before; }'),
('news only by the clock','Lobby.cs','if (code != null) Tell(code);','_ = code;'),
('token in the log','Lobby.cs','            Task<bool> isKnown;','            _log(token);\n            Task<bool> isKnown;'),
('session in the log','Lobby.cs','            return secret;\n','            _log(secret);\n            return secret;\n'),
('listens everywhere','ServiceHost.cs','kestrel.Listen(IPAddress.Loopback,','kestrel.Listen(IPAddress.Any,'),
]
Q='Server/Relay.Rooms/Room.cs'
N=[
('loan is for good','(_leader, _sleeper) = (_sleeper, null);','_sleeper = null;'),
('sleeper can be taken out','if (_sleeper?.Id == gone) return RoomOutcome.NotNow;',''),
('only the last one sleeps','_sleeper ??= _leader;','_sleeper = _leader;'),
('loan goes to the oldest','_sleeper ?? Guests()','Guests()'),
('sleeper who left comes back as leader','if (_sleeper == guest) _sleeper = null;',''),
('first friend passes the lead','if (Guests().Count() == 2) LeaderPressed();',''),
('press does not keep the room','if (outcome == RoomOutcome.Done) _pressedAt = _now;',''),
('old take out counts','RoomAction.TakeOut or RoomAction.LetBackIn => _doorSince','RoomAction.TakeOut or RoomAction.LetBackIn => 0'),
('next leader inherits the time','null, _now, false);','null, _leaderPressedAt, false);'),
('preview order goes on','=> (HasSaidYes, HasLocked, IsLoaded, Hero, PreviewOrder) = (false, false, false, null, -1)','=> (HasSaidYes, HasLocked, IsLoaded, Hero) = (false, false, false, null)'),
]
def t(proj):
    p=subprocess.run(['timeout','300','dotnet','test',proj,'--nologo','-v','q'],capture_output=True,text=True)
    o=p.stdout+p.stderr
    if 'error ' in o and ': error' in o: return 'BUILD '+re.search(r'error .*',o).group(0)[:140]
    return 'SURVIVED' if p.returncode==0 else 'killed '+' '.join(sorted(set(re.findall(r'\.(\w+) \[FAIL\]',o)))[:4])
print('base',t('Tests/Relay.Service.Tests'),flush=True)
for n,f,a,b in M:
    f=R+f; s=open(f).read()
    if s.count(a)<1: print(n,'-> NOT FOUND');continue
    open(f,'w').write(s.replace(a,b,1)); print(n,'->',t('Tests/Relay.Service.Tests'),flush=True); open(f,'w').write(s)
print('base rooms',t('Tests/Relay.Rooms.Tests'),flush=True)
for n,a,b in N:
    s=open(Q).read()
    if s.count(a)<1: print(n,'-> NOT FOUND');continue
    open(Q,'w').write(s.replace(a,b,1)); print(n,'->',t('Tests/Relay.Rooms.Tests'),flush=True); open(Q,'w').write(s)
P
python3 /tmp/m.py
