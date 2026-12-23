export PATH="$HOME/.dotnet:$PATH" DOTNET_NOLOGO=1
rm -f Tests/Unity/Relay.Game.CloudTests/Lobby/ReviewProbes.cs
cat > /tmp/m.py <<'P'
import subprocess,re
L="Game/Assets/Relay/Runtime/Lobby/";D="Game/Assets/Relay/Runtime/Duel/"
M=[
("hide code does not hide letters",L+"LobbyPainter.cs",'state.IsCodeHidden ? "•" : OneLetter(room.Code[i])','OneLetter(room.Code[i])'),
("hide code leaves the words",L+"LobbyPainter.cs",'if (!state.IsCodeHidden) Put(','Put('),
("typed code seen while hidden",L+"LobbyPainter.cs",'state.IsCodeHidden ? "•" : OneLetter(state.Typed[i])','OneLetter(state.Typed[i])'),
("token in the log",L+"DuelScreenDoor.cs",'hasNoWay = channel == null;','hasNoWay = channel == null; UnityEngine.Debug.Log(System.Convert.ToBase64String(pass.Token.ToArray()));'),
("code in the log",L+"LobbyWindow.cs",'GUIUtility.systemCopyBuffer = room.Code;','GUIUtility.systemCopyBuffer = room.Code; Debug.Log(room.Code);'),
("orders go through the menu",L+"LobbyWindow.cs",'orders = new DuelButtons { Mouse = orders.Mouse, HasCursor = orders.HasCursor, Cursor = orders.Cursor };',''),
("leave match with one press",L+"LobbyWindow.cs",'spot.Button == LobbyButton.TakeOut || spot.Button == LobbyButton.LeaveMatch ||','spot.Button == LobbyButton.TakeOut ||'),
("take out with one press",L+"LobbyWindow.cs",'spot.Button == LobbyButton.TakeOut || ',''),
("match line lost says nothing",L+"LobbyWindow.cs",'Screen != LobbyScreen.Match || door.State == DoorState.Lost','Screen != LobbyScreen.Match'),
("a lost room line ends the fight",L+"LobbyWindow.cs",'(room != null || Rooms.Status == RoomClientStatus.Online)) door.Leave()','true) door.Leave()'),
("no wait between passes",L+"LobbyWindow.cs",'askAt = now + AskAgainSeconds;','askAt = now;'),
("old match stays after the room opens",L+"LobbyWindow.cs",') door.Leave();\n                return;',') { }\n                return;'),
("refused in a fight throws him out",L+"LobbyWindow.cs",'&& door.State != DoorState.Playing) return LobbyScreen.Refused',') return LobbyScreen.Refused'),
("try again keeps the old line",L+"LobbyWindow.cs",'Rooms.Dispose();\n                    Rooms = connect();','Rooms = connect();'),
("practice goes on after a trouble",L+"LobbyWindow.cs",'Trouble = why;\n            isPractice = false;','Trouble = why;'),
("a session with a token tries again by itself",D+"DuelSession.cs",'if (IsHopeless || isOnce) return;','if (IsHopeless) return;'),
("led window takes seat keys",D+"DuelScreen.cs",'if (!IsLed && MatchNetwork','if (MatchNetwork'),
("Enter plays again under the lobby",D+"DuelScreen.cs",'=> !IsLed && (pressed.Again','=> (pressed.Again'),
("old way: no title",D+"DuelScreen.cs",'if (!IsLed) hud.DrawTitle','if (IsLed) hud.DrawTitle'),
("old way: no Play again",D+"DuelScreen.cs",'DuelControls.At(), Marks, !IsLed)','DuelControls.At(), Marks, false)'),
("service on http elsewhere","Game/Assets/Relay/Runtime/Boot/LaunchOptions.cs",'service.Scheme == Uri.UriSchemeHttp && service.IsLoopback','service.Scheme == Uri.UriSchemeHttp'),
("service option ignored in boot","Game/Assets/Relay/Runtime/Boot/BootScene.cs",'if (options.Service != null) lobby','if (false) lobby'),
]
def run():
    b=subprocess.run("cd Tests/Unity/Relay.Game.CloudTests && dotnet build -v q --nologo",shell=True,capture_output=True,text=True)
    if b.returncode: return "BUILD",re.findall(r"error [^\[]*",b.stdout)[:2]
    t=subprocess.run("cd Tests/Unity/Relay.Game.CloudTests && timeout 400 dotnet test --no-build --nologo",shell=True,capture_output=True,text=True)
    return ("green" if t.returncode==0 else "caught"),sorted(set(re.findall(r"^\s+Failed (\S+)",t.stdout,re.M)))[:5] or t.stdout[-200:]
print("BASE",*run(),flush=True)
for n,f,a,b in M:
    s=open(f,encoding="utf-8").read(); s0=s
    if a not in s: print("NOT FOUND",n,flush=True); continue
    open(f,"w",encoding="utf-8").write(s.replace(a,b,1)); r=run(); print("SURVIVED" if r[0]=="green" else r[0],"|",n,"|",r[1] if r[0]!="green" else "",flush=True); open(f,"w",encoding="utf-8").write(s0)
P
python3 /tmp/m.py; exit 0
