export PATH="$HOME/.dotnet:$PATH" DOTNET_NOLOGO=1
rm -f Tests/Unity/Relay.Game.CloudTests/Lobby/ReviewProbes.cs
cat > /tmp/m.py <<'P'
import subprocess,re
L="Game/Assets/Relay/Runtime/Lobby/";W=L+"LobbyWindow.cs";P=L+"LobbyPainter.cs";D=L+"DuelScreenDoor.cs";S="Game/Assets/Relay/Runtime/Duel/DuelSession.cs";R="Tests/Unity/Relay.Game.CloudTests/Lobby/LobbyRig.cs"
one=lambda n,f,a,b:(n,[(f,a,b)])
M=[
("NOT A BREAK: no settling, and Click does not wait",[(W,"SettleSeconds = 0.5f","SettleSeconds = 0f"),(R,"Frames(35);","")]),
("NOT A BREAK: Click waits 70 frames",[(R,"Frames(35);","Frames(70);")]),
one("a new page takes clicks at once",W,"if (now < settledAt) buttons.Click = false;",""),
one("the second press at once",W,"if (isGrave && now < armedAt + SettleSeconds) return;",""),
one("space presses",W,"if (isWriting && Keyboard.current[Key.Space].wasPressedThisFrame) return;",""),
one("Enter does not go to Join",W,"if (isWriting && (Typed.Length > 0 || Stray != null)) at","if (false && isWriting) at"),
one("a stray letter does not count",W,"(Typed.Length > 0 || Stray != null)","(Typed.Length > 0)"),
one("Enter takes the first button",W,"&& (spots[at].IsMain || IsFocus(spots[at]))",""),
one("no way out",W,"if (room != null && !isOnline && Screen","if (false && !isOnline && Screen"),
one("close the game with one press",W,"|| spot.Button == LobbyButton.Quit && Screen != LobbyScreen.Start && Screen != LobbyScreen.Refused",""),
one("way out also with a line",W,"room != null && !isOnline &&","room != null &&"),
one("menu closes on leave",W,"isPractice = false;\n                    Do(spot.Button, RoomAction.Leave);","IsMenuOpen = isPractice = false;\n                    Do(spot.Button, RoomAction.Leave);"),
one("trouble stays on the fight",W,"if (Screen == LobbyScreen.Match && now >= sayUntil) Trouble = default;",""),
one("trouble not drawn on the fight",W," || !Trouble.IsNone)",")"),
one("nothing said in the menu",P,"Look.Small, Look.Quiet);\n                    DrawSay(OfMatch(door));","Look.Small, Look.Quiet);"),
one("nothing said on the result",P,"DrawSay(First());\n            if (room.Phase != RoomPhase.Results) return;","if (room.Phase != RoomPhase.Results) return;"),
one("settings stay over the ready check",W,"if (Screen == LobbyScreen.Ready && settings.IsShown) settings.Close();",""),
one("BadToken is hopeless again",S,"why == JoinRefusal.BadToken && !isOnce","why == JoinRefusal.BadToken"),
one("BadToken for ever",D,"MostRefused = 5","MostRefused = 500"),
one("bad passes never forgotten",D,"refused = IsPassBad ? refused + 1 : 0;","refused = IsPassBad ? refused + 1 : refused;"),
one("refused in a fight throws him out",W,"&& door.State != DoorState.Playing) return LobbyScreen.Refused",") return LobbyScreen.Refused"),
one("practice goes on after a trouble",W,"sayUntil = now + SaySeconds;\n            isPractice = false;","sayUntil = now + SaySeconds;"),
one("a token session tries again",S,"if (IsHopeless || isOnce) return;","if (IsHopeless) return;"),
one("http elsewhere","Game/Assets/Relay/Runtime/Boot/LaunchOptions.cs","service.Scheme == Uri.UriSchemeHttp && service.IsLoopback","service.Scheme == Uri.UriSchemeHttp"),
]
F='--filter "FullyQualifiedName~LobbyTests|FullyQualifiedName~RealServiceTests"'
def run():
    b=subprocess.run("cd Tests/Unity/Relay.Game.CloudTests && dotnet build -v q --nologo",shell=True,capture_output=True,text=True)
    if b.returncode: return "BUILD",re.findall(r"error [^\[]*",b.stdout)[:2]
    t=subprocess.run("cd Tests/Unity/Relay.Game.CloudTests && timeout 400 dotnet test --no-build --nologo",shell=True,capture_output=True,text=True)
    return ("green" if t.returncode==0 else "caught"),sorted(set(re.findall(r"^\s+Failed (\S+)",t.stdout,re.M)))[:12] or t.stdout[-130:].strip()
print("BASE",*run(),flush=True)
for n,edits in M:
    old={}; ok=True
    for f,a,b in edits:
        s=open(f,encoding="utf-8").read(); old.setdefault(f,s); ok&=a in s; open(f,"w",encoding="utf-8").write(s.replace(a,b,1))
    r=run() if ok else ("NOT FOUND",""); print("SURVIVED" if r[0]=="green" else r[0],"|",n,"|",r[1] if r[0]!="green" else "",flush=True)
    for f,s in old.items(): open(f,"w",encoding="utf-8").write(s)
P
python3 /tmp/m.py; exit 0
