export PATH="$HOME/.dotnet:$PATH"
cat > /tmp/m.py <<'P'
import subprocess
R='Server/Relay.Rooms/Room.cs';L='Server/Relay.Service/Lobby.cs';C='Game/Packages/com.relay.client/Runtime/Rooms/RoomClient.cs'
M=[('nothing changed',None,'',''),
('anybody may',R,'<= RoomAction.StillHere when me != _leader','<= RoomAction.StillHere when me != _leader && request.Action != RoomAction.SetBotLevel'),
('at any time',R,'<= RoomAction.StillHere when !isOpen','<= RoomAction.StillHere when !isOpen && request.Action != RoomAction.SetBotLevel'),
('any word',R,'if (request.BotLevel == null || !_settings.BotLevels.Contains(request.BotLevel)) return','if (request.BotLevel == null) return'),
('case does not matter',R,'!_settings.BotLevels.Contains(request.BotLevel)','!_settings.BotLevels.Contains(request.BotLevel.ToLowerInvariant())'),
('nobody is told',R,'_botLevel = request.BotLevel;\n                    Changed();','_botLevel = request.BotLevel;'),
('plan has the default',R,'_leader!.Id, _botLevel)','_leader!.Id, _settings.BotLevel)'),
('view has the default',R,'Array.Empty<int>(), _botLevel)','Array.Empty<int>(), _settings.BotLevel)'),
('gone after a match',R,'case RoomAction.PlayAgain:\n','case RoomAction.PlayAgain:\n                    _botLevel = _settings.BotLevel;\n'),
('gone with the leader',R,'if (_sleeper == guest) _sleeper = null;','if (_sleeper == guest) _sleeper = null; if (_leader == guest) _botLevel = _settings.BotLevel;'),
('match gets the level of the service',L,'match.Plan.BotLevel','_settings.Bots'),
('room ignores --bots',L,'settings.Rooms with { BotLevel = settings.Bots }','settings.Rooms'),
('match server ignores it','Server/Relay.Service/MatchServer.cs','Bots = BotSkill.Find(order.Bots) ??','Bots = BotSkill.Find("regular") ??'),
('client does not send it',C,',\n                ("botLevel", botLevel));',');'),
('client shows a fixed one',C,'n.Text("botLevel"))','n.Text("botLevel") == "" ? "" : "strong")'),
('a level nobody can play','Server/Relay.Rooms/RoomTypes.cs','"regular", "strong" };','"regular", "strong", "unfair" };')]
T=['Rooms','Service','Client']
for name,f,a,b in M:
    if f:
        s=open(f).read()
        if s.count(a)!=1: print('NOT FOUND',s.count(a),name,flush=True); continue
        open(f,'w').write(s.replace(a,b))
    out=[]
    for t in T:
        r=subprocess.run(f'dotnet test Tests/Relay.{t}.Tests --nologo --filter "FullyQualifiedName~RoomBotLevelTests"',shell=True,capture_output=True,text=True).stdout
        fails=[l.split()[1].split('.')[-1] for l in r.splitlines() if l.strip().startswith('Failed Relay')]
        out.append(f'{t}: '+('BUILD ERROR' if 'error CS' in r else 'failed '+','.join(fails) if 'Failed!' in r else 'green' if 'Passed!' in r else 'nothing ran'))
    print('##',name,'|',' | '.join(out),flush=True)
    if f: open(f,'w').write(s)
P
for t in Service Client; do dotnet test Tests/Relay.$t.Tests --nologo --filter "FullyQualifiedName~Probe143" --logger "console;verbosity=detailed" 2>&1 | grep -vE "xUnit|VSTest|^\s*$|dll$|->" | cut -c1-420 | tail -45; done
python3 /tmp/m.py
