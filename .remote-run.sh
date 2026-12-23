#!/usr/bin/env bash
rm -f Tests/Relay.Service.Tests/Attack.cs
cat > /tmp/m.py <<'PY'
import subprocess,re
S='Server/Relay.Service/'
M=[
('expiry off',S+'SeatGate.cs',' || nowMs >= ticket.EndsAt',''),
('token reusable',S+'SeatGate.cs','!_tickets.Remove(Secrets.HashOf(join.Token.Span), out var ticket)','!_tickets.TryGetValue(Secrets.HashOf(join.Token.Span), out var ticket)'),
('client name',S+'SeatGate.cs','SeatToken.For(ticket.Seat), ticket.Name)','SeatToken.For(ticket.Seat), join.Name)'),
('old connection lives',S+'SeatGate.cs','before?.CutOff();',''),
('does not wait',S+'SeatGate.cs','_next.Where(h => h.After is not { IsGone: false })','_next'),
('no Unseated',S+'MatchServer.cs','new[] { false, true }','new[] { true }'),
('no Started',S+'MatchServer.cs','                    Say(new MatchLine(MatchWord.Started));',''),
('no 60 s limit',S+'Lobby.cs','!match.HasStarted && now - match.Since','!match.HasStarted && now < 0 && now - match.Since'),
('60 s limit also after the start',S+'Lobby.cs','else if (!match.HasStarted && now','else if (now'),
('lost seat not told',S+'Lobby.cs','if (!match.HasStarted) _book.NotLoaded(match.Plan.MatchId, gone, match.HeardAt);',''),
('leave does not empty',S+'Lobby.cs','foreach (var match in _running.Values) match.There.Remove(player);','{ }'),
('lost line does not empty',S+'Lobby.cs','match.There.Remove(gone);',''),
('ends matches with people',S+'Lobby.cs',' && m.There.Count == 0',''),
('ends matches that load',S+'Lobby.cs','mine(m) && m.HasStarted && ','mine(m) && '),
('no share per player',S+'Lobby.cs','(_settings.MatchesPerPlayer,','(99,'),
('no share per address',S+'Lobby.cs','(_settings.MatchesPerAddress,','(99,'),
('no most matches',S+'Lobby.cs','(_settings.MostMatches,','(99,'),
('no blame',S+'Lobby.cs','if (who.Count == 0) return;','if (who.Count >= 0) return;'),
('blames all',S+'Lobby.cs','leaver is PlayerId he ? new[] { he } : PeopleOf(match.Plan).Where(p => !match.There.Contains(p)).ToArray()','PeopleOf(match.Plan).ToArray()'),
('blame without leaver',S+'Lobby.cs','leaver is PlayerId he ? new[] { he } : ',''),
('pile of tickets',S+'Lobby.cs',' || match.Tickets.ContainsKey(his)',' || match.Tickets.Remove(his) && his < 0'),
('throws out who is in a room',S+'Lobby.cs',' && !_book.IsInRoom(s.Player.Id)',''),
('throws out who asks',S+'Lobby.cs','s.UsedAt + _settings.UnusedSession.TotalMilliseconds <= now && ',''),
('one count for sign-in',S+'ServiceHost.cs','(context.Request.Path == SignInPath ? "sign-in" : "address")','(context.Request.Path == "/x" ? "sign-in" : "address")'),
('notes unlimited',S+'MatchServer.cs','if (_left == 0)','if (_left == -1)'),
('stop kills nobody',S+'Lobby.cs','foreach (var server in servers) server.Kill();','if (servers.Length > 999) servers[0].Kill();'),
('pipe closed ignored',S+'MatchServer.cs','Environment.Exit(ParentWatch.ExitCode);',''),
('results never go',S+'Lobby.cs','while (_oldResults.Count > MostResults)','while (_oldResults.Count > 999999)'),
('ticket life 600',S+'ServiceSettings.cs','TicketLife { get; init; } = TimeSpan.FromSeconds(60)','TicketLife { get; init; } = TimeSpan.FromSeconds(600)'),
('ready before the ticket is known',S+'Lobby.cs','== waiting.Task && await waiting.Task','== waiting.Task || seat >= 0'),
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
for n,f,a,b in M[:15]:
    t=open(f).read()
    if a not in t: print(n,'NOT FOUND',flush=True); continue
    open(f,'w').write(t.replace(a,b,1))
    print(f'{n}: {run()}',flush=True)
    open(f,'w').write(t)
PY
python3 /tmp/m.py
echo; dotnet publish Server/Relay.Service -c Release -o /tmp/rel --nologo -v quiet; for a in "--identity stand-in" "" "--identity steam" match; do timeout 20 dotnet /tmp/rel/Relay.Service.dll $a </dev/null 2>&1 | head -1; echo "exit ${PIPESTATUS[0]}"; done
grep -c StandIn /tmp/rel/Relay.Service.dll; ls /tmp/rel | grep DevNet
