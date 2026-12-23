cat > /tmp/m.py <<'P'
import subprocess,re
P='Game/Packages/com.relay.steam/Runtime/Steam/';D='Server/Relay.Steam/'
M=[
('anybody with the token','Server/Relay.Service/SeatGate.cs',' || ticket.Steam != from.Steam',''),
('a wrong one uses it up','Server/Relay.Service/SeatGate.cs','!_tickets.TryGetValue(hash, out var ticket)','!_tickets.Remove(hash, out var ticket)'),
('used twice','Server/Relay.Service/SeatGate.cs','            _tickets.Remove(hash);\n',''),
('everybody may come',D+'SteamDoor.cs','set => _hub.MayCome = value;','set { }'),
('door open at once',D+'SteamDoor.cs','if (Steam == 0) return false;',''),
('account not sent','Server/Relay.Service/Lobby.cs','Steam: match.Steam != 0 ? known?.Steam ?? 0 : 0','Steam: 0'),
('always an address','Server/Relay.Service/Lobby.cs','match.Steam != 0 ? $"steam:{match.Steam}" : "127.0.0.1"','"127.0.0.1"'),
('identity without number',D+'SteamIdentity.cs','request.Name, steamId)','request.Name)'),
('waits for ever','Server/Relay.Service/MatchServer.cs','!door.IsOpen && !Volatile.Read(ref isOver)','!door.IsOpen'),
('goes on alone','Server/Relay.Service/MatchServer.cs','host.State != HostState.Done && !Volatile.Read(ref isOver)','host.State != HostState.Done'),
('number not passed to the gate','Server/Relay.Service/MatchServer.cs','gate.Add(channel, now, who)','gate.Add(channel, now)'),
('wrong host is fine','Game/Packages/com.relay.client/Runtime/Rooms/RoomPress.cs',' || steam == 0',''),
('steam sent without Steam','Server/Relay.Service/Lobby.cs','match.Steam != 0 ? known?.Steam ?? 0 : 0','known?.Steam ?? 0'),
]
def t():
    p=subprocess.run('timeout 250 dotnet test Tests/Relay.Steam.Tests --nologo -v q && timeout 200 dotnet test Tests/Relay.Service.Tests --nologo -v q --filter "FullyQualifiedName~Tokens|FullyQualifiedName~late_copy"',shell=True,capture_output=True,text=True)
    o=p.stdout+p.stderr
    if ': error' in o: return 'BUILD '+re.search(r'error .*',o).group(0)[:140]
    return 'SURVIVED' if p.returncode==0 else 'killed '+' '.join(sorted(set(re.findall(r'\.(\w+)(?:\([^)]*\))? \[FAIL\]',o)))[:3])
print('base',t(),flush=True)
for n,f,a,b in M:
    s=open(f).read()
    if s.count(a)<1: print(n,'NOT FOUND'); continue
    open(f,'w').write(s.replace(a,b,1)); print(n,'->',t(),flush=True); open(f,'w').write(s)
P
python3 /tmp/m.py
