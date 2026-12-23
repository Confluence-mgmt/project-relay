cat > bk.py <<'PYEND'
import subprocess,os,sys
L='Game/Assets/Relay/Runtime/Lobby/'; W=L+'LobbyWindow.cs'; T=L+'LobbyText.cs'; P=L+'LobbyPainter.cs'; D=L+'DuelScreenDoor.cs'; S='Game/Assets/Relay/Runtime/Duel/DuelSession.cs'
B=[
('hidden code drawn',P,'state.IsCodeHidden ? "•" : OneLetter(room.Code[i])','OneLetter(room.Code[i])'),
('words under hidden code',P,'if (!state.IsCodeHidden) Put(new Rect(box.x, box.yMax','if (box.x > 0f) Put(new Rect(box.x, box.yMax'),
('typed code shown',P,'state.IsCodeHidden ? "•" : OneLetter(state.Typed[i])','OneLetter(state.Typed[i])'),
('token in a log',D,'            hasNoWay = channel == null;','            hasNoWay = channel == null; UnityEngine.Debug.Log(BitConverter.ToString(pass.Token.ToArray()));'),
('code in a log',W,'            seen = room;\n','            seen = room; if (room != null) Debug.Log(room.Code);\n'),
('no words for wrong code',T,'            RoomOutcome.NoSuchCode => new Trouble("There is no room with this code.", "Check each letter with your friend. A room closes when everyone has left it."),\n',''),
('enum name',T,'"There is no free room right now."','"TooManyRooms: no session."'),
('line lost silent',W,'if (Rooms.Status == RoomClientStatus.LineLost) return','if (Rooms.Status == RoomClientStatus.LineLost && Level > 9) return'),
('note loses name',W,'room.Note == RoomNote.SomeoneLeft ? names[seat] : null','room.Note == RoomNote.None ? names[seat] : null'),
('retry never',S,'            IsLost = isOnce;\n','            IsLost = false;\n'),
('token not used',S,'isOnce ? new MatchClient(channel, matchId, seat, token, rules)','isOnce ? new MatchClient(channel, matchId, seat, rules)'),
('asks every frame',W,'askAt = now + AskAgainSeconds;','askAt = now;'),
('match stays after result',W,'(room != null || Rooms.Status == RoomClientStatus.Online)) door.Leave();','room == null && Level > 9) door.Leave();'),
('orders under menu',W,'orders = new DuelButtons { Mouse = orders.Mouse, HasCursor = orders.HasCursor, Cursor = orders.Cursor };','if (Level > 9) orders = default;'),
('escape greedy',W,'if (!orders.HasKeys || lobby.Screen','if (lobby.Screen'),
('take out at once',W,'if (isGrave && !spot.Is(armed, armedOf))','if (isGrave && Level > 9)'),
('leave line drops match',W,'(room != null || Rooms.Status == RoomClientStatus.Online)) door.Leave();\n                return;\n            }\n','(room != null || Rooms.Status == RoomClientStatus.Online)) door.Leave();\n                return;\n            }\n            if (Rooms.Status == RoomClientStatus.LineLost) { door.Leave(); return; }\n'),
('guest sees leader buttons',W,'            if (!room.IsYours) return;\n            int free','            int free'),
('outdated speaks',T,'            _ => default, // Done, and what','            RoomOutcome.Outdated => new Trouble("Something has changed.", "Look again at the room."),\n            _ => default, // Done, and what'),
('practice level lost',W,'Rooms.Levels.Count == 0 ? -1 : Level','Rooms.Levels.Count == 0 ? -1 : 0'),
('lobby waits for map',"Game/Assets/Relay/Runtime/Duel/DuelScreen.cs",'if (!loading.IsCompleted && !IsLed) return;','if (!loading.IsCompleted) return;'),
('unfocused window door failed',D,'screen.HasFailed ? NoMap : ',''),
]
B=[b for b in B if b[0] in ('token in a log','lobby waits for map','unfocused window door failed')]
part,of=int(sys.argv[1]),int(sys.argv[2])
for n,(name,f,a,b) in enumerate(B):
    if n%of!=part: continue
    s=open(f).read()
    if s.count(a)!=1: print('PATCH?',name,s.count(a)); continue
    open(f,'w').write(s.replace(a,b))
    r=subprocess.run('dotnet build Tests/Unity/Relay.Game.CloudTests --nologo -v quiet 2>&1 | grep -m1 "error" ; dotnet test Tests/Unity/Relay.Game.CloudTests --no-build --filter "FullyQualifiedName~LobbyTests|FullyQualifiedName~RealServiceTests" 2>&1 | grep -E "^  Failed "',shell=True,capture_output=True,text=True).stdout.strip().replace('\n',' ;')
    print(('CAUGHT ' if 'Failed' in r and 'error' not in r else 'MISSED ')+name+' :: '+r[:260],flush=True)
    open(f,'w').write(s)
PYEND
dotnet build Tests/Unity/Relay.Game.CloudTests --nologo -v quiet 2>&1 | tail -1
dotnet test Tests/Unity/Relay.Game.CloudTests --no-build | grep -E '^  Failed|Passed:'
python3 bk.py 0 1
