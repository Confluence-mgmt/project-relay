export PATH="$HOME/.dotnet:$PATH" DOTNET_NOLOGO=1
rm -f Tests/Unity/Relay.Game.CloudTests/Lobby/ReviewProbes.cs
cat > /tmp/m.py <<'P'
import subprocess,re
L="Game/Assets/Relay/Runtime/Lobby/";W=L+"LobbyWindow.cs";N=L+"LobbyPainter.cs";D="Game/Assets/Relay/Runtime/Duel/DuelSession.cs";O=L+"DuelScreenDoor.cs"
M=[("BASE",W,"","",),
("space presses",W,"if (isWriting && Keyboard.current[Key.Space].wasPressedThisFrame) return;",""),
("enter not only joins",W,"if (isWriting && (Typed.Length > 0 || Stray != null)) at =","if (isWriting && Typed.Length > 99) at ="),
("a stray letter is nothing typed",W,"(Typed.Length > 0 || Stray != null)","(Typed.Length > 0)"),
("way out missing",W,"Add(LobbyButton.Quit, LobbyPlaces.WayOut","if (now < 0f) Add(LobbyButton.Quit, LobbyPlaces.WayOut"),
("way out with one press",W,"|| spot.Button == LobbyButton.Quit && Screen != LobbyScreen.Start && Screen != LobbyScreen.Refused",""),
("way out also with a line",W,"room != null && !isOnline &&","room != null &&"),
("second press at once",W,"if (isGrave && now < armedAt + SettleSeconds) return;",""),
("no quiet after a page",W,"if (now < settledAt) buttons.Click = false;",""),
("ready under settings",W,"if (Screen == LobbyScreen.Ready && settings.IsShown) settings.Close();",""),
("trouble stays on the fight",W,"if (Screen == LobbyScreen.Match && now >= sayUntil) Trouble = default;",""),
("trouble not on the fight",W," || !Trouble.IsNone)\n",")\n"),
("menu closes at once",W,"                    isPractice = false;\n                    Do(","                    IsMenuOpen = isPractice = false;\n                    Do("),
("menu says nothing",N,"Look.Small, Look.Quiet);\n                    DrawSay(OfMatch(door));","Look.Small, Look.Quiet);"),
("result says nothing",N,"            DrawSay(First());\n            if (room.Phase != RoomPhase.Results) return;","            if (room.Phase != RoomPhase.Results) return;"),
("preparing says nothing",N,"Look.Heading, Look.Parchment);\n                    DrawSay(First());","Look.Heading, Look.Parchment);"),
("typed code not hidden",N,'state.IsCodeHidden ? "•" : OneLetter(state.Typed[i])','OneLetter(state.Typed[i])'),
("no hide button",W,'Foot(LobbyPlaces.Inset + 386f, 174f, LobbyButton.HideCode,','if (now < 0f) Foot(LobbyPlaces.Inset + 386f, 174f, LobbyButton.HideCode,'),
("bad token is hopeless",D," && !isOnce;",";"),
("tries for ever",O,"refused >= MostRefused - 1 && IsPassBad","refused >= 999 && IsPassBad"),
("bad passes add up",O,"IsPassBad ? refused + 1 : 0;","IsPassBad ? refused + 1 : refused;"),
("gives up although in",O,"MostRefused - 1 && IsPassBad","MostRefused - 1"),
("leaving does not start anew",O,"            refused = 0;\n",""),
("refused in a fight throws him out",W,"&& door.State != DoorState.Playing) return LobbyScreen.Refused",") return LobbyScreen.Refused"),
("practice goes on after a trouble",W,"            sayUntil = now + SaySeconds;\n            isPractice = false;","            sayUntil = now + SaySeconds;"),
("token session tries again",D,"if (IsHopeless || isOnce) return;","if (IsHopeless) return;"),
("http elsewhere","Game/Assets/Relay/Runtime/Boot/LaunchOptions.cs"," && service.IsLoopback",""),
]
for name,f,a,b in M:
    s=open(f).read()
    if a and s.count(a)!=1: print("NOT APPLIED",name,s.count(a),flush=True); continue
    if a: open(f,"w").write(s.replace(a,b))
    r=subprocess.run("cd Tests/Unity/Relay.Game.CloudTests && dotnet build -v q --nologo 2>&1 && timeout -k 5 240 dotnet test --no-build --nologo --filter 'FullyQualifiedName~LobbyTests|FullyQualifiedName~RealService' 2>&1",shell=True,capture_output=True,text=True)
    t=r.stdout; open(f,"w").write(s)
    bad=sorted(set(re.findall(r"^  Failed (\w+)",t,re.M)))
    kind="BUILD "+str(sorted(set(re.findall(r"error \w+: .{0,60}",t)))[:2]) if " error " in t and not bad else "caught" if r.returncode else "SURVIVED"
    print(kind,"|",name,"|",bad,flush=True)
P
python3 /tmp/m.py
