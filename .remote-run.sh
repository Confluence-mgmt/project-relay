cat > /tmp/m.py <<'P'
import subprocess,re
R='Server/Relay.Service/'
M=[
('lost seat not told','MatchServer.cs','MatchWord.Seated : MatchWord.Unseated','MatchWord.Seated : MatchWord.Beat'),
('lost seat not heard','Lobby.cs','if (!match.HasStarted) _book.NotLoaded(','if (match.Port < 0) _book.NotLoaded('),
('started not told','MatchServer.cs','Say(new MatchLine(MatchWord.Started));',''),
('no limit for the begin','Lobby.cs','else if (!match.HasStarted && now - match.Since >=','else if (!match.HasStarted && now - 100 * match.Since >='),
('refused has a result','Lobby.cs','                    _book.Void(plan.MatchId, Now);\n                    continue;','                    _results[plan.MatchId] = new Ended(plan, MatchOutcome.Void, FinishReason.ServerFault, 0, Now);\n                    _book.Void(plan.MatchId, Now);\n                    continue;'),
('refusals fill the log','Lobby.cs','(_refusedLogAt, _refused) = (Now + 10_000, 0)','(_refusedLogAt, _refused) = (Now, 0)'),
('writing waits','MatchServers.cs','public void Tell(MatchLine line) => _lines.Writer.TryWrite(line);','public void Tell(MatchLine line) { try { _process.StandardInput.WriteLine(line); _process.StandardInput.Flush(); } catch (Exception) { } }'),
('many tickets for a seat','Lobby.cs','|| match.Tickets.ContainsKey(his)) return','|| match.Tickets.Remove(his) && his < 0) return'),
('answer before the ticket is known','Lobby.cs','bool isDone = await Task','waiting.TrySetResult(true); bool isDone = await Task'),
('coming back is not told','SeatGate.cs','holder ? holder.Number : 0','holder ? 1 : 0'),
('idle ones go to the match','SeatGate.cs','_strangers.Add(new Stranger(channel, nowMs, false));','_next.Add(new Holder(this, channel, 0, 0, null, new ChannelMessage(ChannelLane.Reliable, new byte[] { 1 })));'),
('gate without a limit','SeatGate.cs','if (_strangers.Count <= MostWaiting) return;','if (_strangers.Count >= 0) return;'),
('gate for ever','SeatGate.cs','IsRefused ? GoodbyeMs : SilentMs','IsRefused ? GoodbyeMs : 100 * SilentMs'),
('notes without a limit','MatchServer.cs','if (_left == 0)','if (_left < -1_000_000)'),
('leader pays','Lobby.cs','if (who.Count == 0) return;','if (who.Count >= 0) return;'),
('nobody pays','Lobby.cs','foreach (var player in who) _starts.Add((player, match.Since));',''),
('no share of an address','Lobby.cs','(_settings.MatchesPerAddress,','(99,'),
('empty ones keep the place','Lobby.cs','m.HasStarted && m.There.Count == 0','m.HasStarted && m.There.Count < 0'),
('running ones make place','Lobby.cs','m.HasStarted && m.There.Count == 0','m.HasStarted'),
('leaving counts as being there','Lobby.cs','foreach (var match in _running.Values) match.There.Remove(player);','_ = player;'),
('oldest session goes','Lobby.cs','s.UsedAt + _settings.UnusedSession.TotalMilliseconds <= now && !_book.IsInRoom(s.Player.Id)','s.UsedAt >= 0'),
('session in a room goes','Lobby.cs',' && !_book.IsInRoom(s.Player.Id)',''),
('nonsense counts as sign-in','ServiceHost.cs','(context.Request.Path == SignInPath ? "sign-in" : "address")','"address"'),
('ticket life ten minutes','ServiceSettings.cs','TicketLife { get; init; } = TimeSpan.FromSeconds(60)','TicketLife { get; init; } = TimeSpan.FromSeconds(600)'),
('stop ends no match server','Lobby.cs','foreach (var server in servers) server.Kill();','_ = servers;'),
('closed pipe is ignored','MatchServer.cs','Environment.Exit(ParentWatch.ExitCode);',''),
]
Q='Server/Relay.Rooms/Room.cs'
N=[
('not loaded does nothing','SeatOf(guest).IsLoaded = false;',''),
]
def t(proj):
    p=subprocess.run(['timeout','300','dotnet','test',proj,'--nologo','-v','q'],capture_output=True,text=True)
    o=p.stdout+p.stderr
    if 'error ' in o and ': error' in o: return 'BUILD '+re.search(r'error .*',o).group(0)[:140]
    return 'SURVIVED' if p.returncode==0 else 'killed '+' '.join(sorted(set(re.findall(r'\.(\w+) \[FAIL\]',o)))[:4])
print('base',t('Tests/Relay.Service.Tests'),flush=True)
for n,f,a,b in [m for m in M if any(m[0].startswith(k) for k in ['started not told', 'no limit for the begin', 'refused has a result', 'coming back is not told', 'nonsense counts'])]:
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
