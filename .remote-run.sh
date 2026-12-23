cat > /tmp/m.py <<'P'
import subprocess,re
R='Server/Relay.Service/'
M=[
('results not asked','Lobby.cs',' && !_results.ContainsKey(p.MatchId) && tried',' && tried'),
('tried not asked','Lobby.cs','tried.Add(p.MatchId)) is','(tried.Add(p.MatchId) || true)) is'),
('list read once','Lobby.cs','while (!_isClosed && _book.Matches.FirstOrDefault(','var once = _book.Matches; while (!_isClosed && once.FirstOrDefault('),
('list read once, results not asked','Lobby.cs','while (!_isClosed && _book.Matches.FirstOrDefault(p => !_running.ContainsKey(p.MatchId) && !_results.ContainsKey(p.MatchId) &&','var once = _book.Matches; while (!_isClosed && once.FirstOrDefault(p => !_running.ContainsKey(p.MatchId) &&'),
('remove by number','Lobby.cs',' && known == match) _running',') _running'),
('a lost line is a left match','Lobby.cs','at + _settings.EmptyFor.TotalMilliseconds <= Now);','at <= Now);'),
('lost ones never make room','Lobby.cs',' || match.LostAt.TryGetValue(p, out long at) && at + _settings.EmptyFor.TotalMilliseconds <= Now);',');'),
('not started counts as empty','Lobby.cs','IsEmpty(Running match) => match.HasStarted\n            && ','IsEmpty(Running match) => '),
('any is enough','Lobby.cs','PeopleOf(match.Plan).All(p => match.Leavers','PeopleOf(match.Plan).Any(p => match.Leavers'),
('seated is still lost','Lobby.cs','                        match.LostAt.Remove(player);\n',''),
('seated has still left','Lobby.cs','                        match.Leavers.Remove(player);\n',''),
('unseated not noted','Lobby.cs','                        match.LostAt[gone] = match.HeardAt;\n',''),
('begin does not reset','Lobby.cs','foreach (var missing in match.LostAt.Keys.ToArray()) match.LostAt[missing] = match.HeardAt;',''),
('late leave counts','Lobby.cs','isLeaving && IsThere(before) && !IsThere(answer.Room)','isLeaving'),
('late leave counts 2','Lobby.cs','isLeaving && IsThere(before) && !IsThere(answer.Room)','isLeaving && IsThere(before)'),
('code does not bring back','Lobby.cs','match.Leavers.Remove(player); // also','_ = player; // also'),
('old session ends first','Lobby.cs','_sessionOf.TryGetValue(id, out var before);','if (_sessionOf.TryGetValue(id, out var before)) { End(before); before = null; }'),
('own old session counts','Lobby.cs','s.Address == address && s != before)','s.Address == address)'),
('no cap of results','Lobby.cs','while (_oldResults.Count > _settings.MostResults)','while (_oldResults.Count > 9999)'),
('goodbye counts as undecided','Lobby.cs',' && match.KillAt == null && SeatIn',' && SeatIn'),
('end said twice','Lobby.cs','            if (match.KillAt != null) return; // its result','            // its result'),
('ending refuses no match','Lobby.cs','if (_isEnding) return "the service is ending";',''),
('ending tells nobody','Lobby.cs','                _isEnding = true;\n                TellAll();','                _isEnding = true;'),
('ending opens rooms','ServiceHost.cs','_lobby.IsEnding ? Ending() : _lobby.Open','_lobby.Open'),
('ending begins the check','ServiceHost.cs','request.Action == RoomAction.StartCheck && _lobby.IsEnding ? Ending() : ',''),
('ending refuses every press','ServiceHost.cs','request.Action == RoomAction.StartCheck && _lobby','_lobby'),
('ending does not wait','ServiceHost.cs','while (_lobby.Undecided > 0) await','if (_lobby.Undecided < 0) await'),
('no time to fetch','ServiceHost.cs','await Task.Delay(_settings.FetchTime, atOnce);',''),
('second signal does nothing','Program.cs','if (!stopped.TrySetResult()) atOnce.Cancel();','stopped.TrySetResult();'),
('idle waits too','ServiceHost.cs','if (left == 0) return;',''),
('name cut at the dot','MatchServers.cs','Path.GetFileName(program) is var file','Path.GetFileNameWithoutExtension(program) is var file'),
('blame nobody lost','Lobby.cs',': match.LostAt.Keys.ToArray());',': Array.Empty<PlayerId>());'),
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
for n,f,a,b in [m for m in M if any(m[0].startswith(k) for k in ['any is enough', 'seated has still left', 'not started counts', 'seated is still lost', 'blame nobody lost', 'remove by number'])]:
    f=R+f; s=open(f).read()
    if s.count(a)<1: print(n,'-> NOT FOUND');continue
    open(f,'w').write(s.replace(a,b,1)); print(n,'->',t('Tests/Relay.Service.Tests'),flush=True); open(f,'w').write(s)
Q='Game/Packages/com.relay.devnet/Runtime/DevNet/UdpDevListener.cs'
for n,a,b in [('pump without limit','i < DatagramsPerCall && ',''),('accept without limit','_taken < MostNew && ',''),('new ones without limit','if (_new.Count >= MostNew) continue;',''),('both pump and accept','i < DatagramsPerCall && ','')]:
    s=open(Q).read(); assert a in s,n
    u=s.replace(a,b,1)
    if n.startswith('both'): u=u.replace('_taken < MostNew && ','',1)
    open(Q,'w').write(u); print(n,'->',t('Tests/Relay.Protocol.Tests'),flush=True); open(Q,'w').write(s)
P
python3 /tmp/m.py
