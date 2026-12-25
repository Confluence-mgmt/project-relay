export PATH="$HOME/.dotnet:$PATH"
dotnet test Tests/Relay.Steam.Tests --nologo --filter "FullyQualifiedName~Probe146" --logger "console;verbosity=detailed" 2>&1 | grep -vE "xUnit|VSTest|^\s*$|dll$|->|Restored|Determining|Standard Output" | cut -c1-900 | awk '!/error/||!s[$0]++' | head -120
rm Tests/Relay.Steam.Tests/Probe146.cs
echo "== release"; dotnet publish Server/Relay.Steam -c Release -r linux-x64 --self-contained false -o /tmp/rel --nologo -v quiet 2>&1 | tail -3; ls /tmp/rel | tr '\n' ' '; echo; grep -c StandInIdentity /tmp/rel/Relay.Service.dll; grep -c LocalDoor /tmp/rel/Relay.Service.dll; for w in "serve" "serve --identity stand-in" "try" "match"; do echo '{"Word":"Play","Order":{"MatchId":1,"Seed":1,"Heroes":["kite","braum","jinwoo","kite","braum","jinwoo"],"People":1,"Bots":"beginner"}}' | timeout 60 dotnet /tmp/rel/Relay.Steam.Server.dll $w 2>&1 | cut -c1-300 | head -4; echo "[$w] code ${PIPESTATUS[1]}"; done
cat > /tmp/m.py <<'P'
import subprocess
S='Server/Relay.Service/';T='Server/Relay.Steam/';H='Game/Packages/com.relay.steam/Runtime/Steam/SteamHub.cs'
M=[('nothing changed',None,'',''),
('any account',S+'SeatGate.cs',' || ticket.Steam != from.Steam',''),
('used up by another',S+'SeatGate.cs','if (!_tickets.TryGetValue(hash, out var ticket) || ticket.Steam','if (!_tickets.Remove(hash, out var ticket) || ticket.Steam'),
('token stays good',S+'SeatGate.cs','            _tickets.Remove(hash);\n',''),
('everybody expected',S+'SeatGate.cs','_expected.Contains(steam)','true'),
('0 counts as anybody',S+'SeatGate.cs','ticket.Steam != from.Steam','ticket.Steam != 0 && ticket.Steam != from.Steam'),
('door asks nobody',S+'MatchServer.cs','door.MayCome = gate.IsExpected;',''),
('account not told',S+'Lobby.cs','match.Steam != 0 ? known?.Steam ?? 0 : 0','0'),
('account told without Steam',S+'Lobby.cs','match.Steam != 0 ? known?.Steam ?? 0 : 0','known?.Steam ?? 0'),
('address instead of the number',S+'Lobby.cs','match.Steam != 0 ? $"steam:{match.Steam}" : "127.0.0.1"','"127.0.0.1"'),
('ready too early',S+'MatchServer.cs','while (!door.IsOpen && !Volatile','while (!door.IsOpen && false && !Volatile'),
('never ends without Steam',S+'MatchServer.cs','while (!door.IsOpen && !Volatile.Read(ref isOver)) Thread','while (!door.IsOpen) Thread'),
('says who it is not',T+'SteamDoor.cs','(found, found?.Other ?? 0)','(found, 0)'),
('number in the log',S+'Lobby.cs','_log($"match {match.Plan.MatchId:x}: ready after','_log($"{string.Join(",", _sessions.Values.Select(s => s.Player.Steam))} match {match.Plan.MatchId:x}: ready after'),
('identity without number',T+'SteamIdentity.cs','request.Name, steamId)','request.Name)'),
('client takes any number','Game/Packages/com.relay.client/Runtime/Rooms/RoomPress.cs',' || steam == 0))','))'),
('never closes the door',S+'MatchServer.cs','using var door = open();','var door = open();')]
for name,f,a,b in M:
    if f:
        s=open(f).read()
        if s.count(a)!=1: print('NOT FOUND',s.count(a),name,flush=True); continue
        open(f,'w').write(s.replace(a,b))
    try: r=subprocess.run('dotnet test Tests/Relay.Steam.Tests --nologo --filter "FullyQualifiedName~SteamRoomTests|FullyQualifiedName~SteamIdentityTests"',shell=True,capture_output=True,text=True,timeout=400).stdout
    except subprocess.TimeoutExpired: r='Failed! hang'
    fails=sorted({l.split('.')[-1].split(' [')[0].split('(')[0] for l in r.splitlines() if l.strip().startswith('Failed Relay')})
    print('##',name,'|','BUILD ERROR' if 'error CS' in r else 'failed '+', '.join(fails) if 'Failed!' in r else 'green' if 'Passed!' in r else 'nothing ran',flush=True)
    if f: open(f,'w').write(s)
P
python3 /tmp/m.py
