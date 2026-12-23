#!/usr/bin/env bash
rm -f Tests/Relay.Service.Tests/Attack.cs
cat > /tmp/m.py <<'PY'
import subprocess,re
S='Server/Relay.Service/'
M=[
('expiry off',S+'SeatGate.cs',' && _now < ticket.EndsAt',''),
('token reusable',S+'SeatGate.cs','_tickets.Remove(Secrets.HashOf(join.Token.Span), out var ticket)','_tickets.TryGetValue(Secrets.HashOf(join.Token.Span), out var ticket)'),
('old token stays',S+'SeatGate.cs','foreach (string old in _tickets','if (nowMs < 0) foreach (string old in _tickets'),
('client name',S+'SeatGate.cs','SeatToken.For(ticket.Seat), ticket.Name)','SeatToken.For(ticket.Seat), join.Name)'),
('old connection lives',S+'SeatGate.cs','before.CutOff();',''),
('does not wait',S+'SeatGate.cs','from.WaitsFor = before;',''),
('gate off',S+'MatchServer.cs','host.Add(gate.Guard(channel))','host.Add(channel)'),
('word after void counts',S+'Lobby.cs','                if (match.IsGone) return;\n                match.HeardAt','                match.HeardAt'),
('no ready limit',S+'Lobby.cs','match.Port == 0 && now - match.Since','match.Port == -1 && now - match.Since'),
('no silence limit',S+'Lobby.cs','else if (silent >= limit) End','else if (silent >= 9 * limit) End'),
('no goodbye kill',S+'Lobby.cs','if (at <= now) Remove(match);',''),
('starts unlimited',S+'Lobby.cs','if (isTooOften || _running','if (_running'),
('matches unlimited',S+'Lobby.cs','if (isTooOften || _running.Count >= _settings.MostMatches)','if (isTooOften)'),
('connect for strangers',S+'Lobby.cs','SeatIn(match.Plan, player) is not int his)','(SeatIn(match.Plan, player) ?? 0) is not int his)'),
('running result for strangers',S+'Lobby.cs','out var match) && SeatIn(match.Plan, player) != null','out var match)'),
('ended result for strangers',S+'Lobby.cs','return SeatIn(ended.Plan, player) == null ? null : new','return new'),
('host name',S+'ServiceHost.cs','if (!OwnNames.Contains(context.Request.Host.Host))','if (false)'),
('idle session',S+'Lobby.cs','session.UsedAt + _settings.IdleSession.TotalMilliseconds <= now || ',''),
('longest session',S+'Lobby.cs',' || session.Since + _settings.LongestSession.TotalMilliseconds <= now',''),
('connections unlimited',S+'ServiceHost.cs','if (count <= _settings.ConnectionsPerAddress)','if (true)'),
('one bucket for strangers',S+'ServiceHost.cs','$"address {AddressOf(context)}"','"address"'),
('one bucket for players',S+'ServiceHost.cs','$"player {player.Value}"','"player"'),
('old session lives',S+'Lobby.cs','if (_sessionOf.TryGetValue(id, out var before)) End(before);','_sessionOf.Remove(id);'),
('sessions per address',S+'Lobby.cs','if (here.Length >= _settings.SessionsPerAddress)','if (false)'),
('evicts any address',S+'Lobby.cs','_sessions.Values.Where(s => s.Address == address)','_sessions.Values.Where(s => s.Address != "")'),
('logs token',S+'Lobby.cs','                seat = his;','                seat = his; _log(token);'),
('logs code',S+'Lobby.cs','            if (_news.Remove(code','            _log(code); if (_news.Remove(code'),
('logs session',S+'Lobby.cs','            lock (_lock)\n            {\n                long now = Now;\n                if (_sessionOf','            _log(secret); lock (_lock)\n            {\n                long now = Now;\n                if (_sessionOf'),
('no void in the room',S+'Lobby.cs','                _book.Void(id, Now);\n                if (outcome','                if (outcome'),
('left while loading runs on',S+'Lobby.cs','if (match.KillAt == null && wanted.All','if (match.KillAt == -1 && wanted.All'),
('death unnoticed',S+'Lobby.cs','if (match.KillAt == null) End(match, MatchOutcome.Void, FinishReason.ServerFault, 0, "its server has ended','if (match.KillAt == -1) End(match, MatchOutcome.Void, FinishReason.ServerFault, 0, "its server has ended'),
('second question keeps first',S+'ServiceHost.cs','before?.Cancel();',''),
('no news on a press',S+'Lobby.cs','if (code != null) Tell(code);',''),
('ticket life 600 s',S+'ServiceSettings.cs','TicketLife { get; init; } = TimeSpan.FromSeconds(60)','TicketLife { get; init; } = TimeSpan.FromSeconds(600)'),
('void does not kill',S+'Lobby.cs','if (match.Server is IMatchServer server) _ = Task.Run(server.Kill);',''),
('late start not killed',S+'Lobby.cs','                if (!match.IsGone && !_isClosed) return;','                return;'),
('stop kills nobody',S+'Lobby.cs','foreach (var server in servers) server.Kill();',''),
('pipe closed ignored',S+'MatchServer.cs','Environment.Exit(ParentWatch.ExitCode);',''),
('early winner counts',S+'Lobby.cs','bool isOver = outcome != MatchOutcome.Void && _book.Ended(id, outcome == MatchOutcome.BlueWins ? RoomSide.West : outcome == MatchOutcome.RedWins ? RoomSide.East : null, Now);','bool isOver = outcome != MatchOutcome.Void; _book.Ended(id, outcome == MatchOutcome.BlueWins ? RoomSide.West : outcome == MatchOutcome.RedWins ? RoomSide.East : null, Now);'),
('ready before the ticket is known',S+'Lobby.cs','bool isDone = await Task.WhenAny(isKnown, Task.Delay(TimeSpan.FromSeconds(5))) == isKnown && await isKnown;','bool isDone = true; await Task.CompletedTask;'),
('sides swapped',S+'Lobby.cs','outcome == MatchOutcome.BlueWins ? RoomSide.West : outcome == MatchOutcome.RedWins ? RoomSide.East','outcome == MatchOutcome.BlueWins ? RoomSide.East : outcome == MatchOutcome.RedWins ? RoomSide.West'),
('sleeper can be taken out','Server/Relay.Rooms/Room.cs','if (_sleeper?.Id == gone) return RoomOutcome.NotNow;',''),
]
def run():
    b=subprocess.run('dotnet build Tests/Relay.Service.Tests --nologo -v quiet && dotnet build Tests/Relay.Rooms.Tests --nologo -v quiet',shell=True,capture_output=True,text=True)
    if b.returncode: return 'DOES NOT BUILD '+' '.join(re.findall(r'error [^\[]*',b.stdout)[:1])
    out=''
    for p in ('Service','Rooms'):
        try: r=subprocess.run(f'dotnet test Tests/Relay.{p}.Tests --no-build --nologo',shell=True,capture_output=True,text=True,timeout=400).stdout
        except subprocess.TimeoutExpired: out+=' TIMEOUT'; continue
        out+=' '+','.join(sorted(set(re.findall(r'(?:Failed) Relay\.\w+\.Tests\.\w+\.(\w+)',r))))
    return out.strip() or '***** SURVIVES'
print('REMOTE clean:',run(),flush=True)
for n,f,a,b in M[20:]:
    t=open(f).read()
    if a not in t: print(n,'NOT FOUND',flush=True); continue
    open(f,'w').write(t.replace(a,b,1))
    print(f'{n}: {run()}',flush=True)
    open(f,'w').write(t)
PY
python3 /tmp/m.py
echo; dotnet publish Server/Relay.Service -c Release -o /tmp/rel --nologo -v quiet; for a in "--identity stand-in" "" "--identity steam" match; do timeout 20 dotnet /tmp/rel/Relay.Service.dll $a </dev/null 2>&1 | head -1; echo "exit ${PIPESTATUS[0]}"; done
grep -c StandIn /tmp/rel/Relay.Service.dll; ls /tmp/rel | grep DevNet
