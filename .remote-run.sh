export PATH="$HOME/.dotnet:$PATH" DOTNET_NOLOGO=1
rm -f Tests/Unity/Relay.Game.CloudTests/Lobby/ReviewProbes.cs
cat > /tmp/m.py <<'P'
import subprocess,re
L="Game/Assets/Relay/Runtime/Lobby/";W=L+"LobbyWindow.cs";N=L+"LobbyPainter.cs";D="Game/Assets/Relay/Runtime/Duel/DuelSession.cs";O=L+"DuelScreenDoor.cs"
M=[("BASE",W,"","",),
("gives up although in",O,"MostRefused - 1 && IsPassBad","MostRefused - 1"),
("never forgets",O,"IsPassBad ? refused + 1 : 0;","IsPassBad ? refused + 1 : refused;"),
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
