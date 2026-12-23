cat > /tmp/b.py <<'E'
import subprocess,sys
def sh(c):
    p=subprocess.run(c,shell=True,stdin=subprocess.DEVNULL,stdout=subprocess.PIPE,stderr=subprocess.STDOUT,text=True); return p.returncode,p.stdout
G='Game/Assets/Relay/Runtime/'; P='Game/Packages/com.relay.protocol/Runtime/Protocol/Messages/'; C='Game/Packages/com.relay.client/Runtime/Client/'; S='Server/Relay.Server/'
U='Tests/Unity/Relay.Game.CloudTests'; SV='Tests/Relay.Server.Tests'; CL='Tests/Relay.Client.Tests'; PR='Tests/Relay.Protocol.Tests'
SF='--filter "FullyQualifiedName~ScoresTests|FullyQualifiedName~BountySecretTests"'
B=[
("button dead",G+'Duel/DuelScreen.cs',"MatchScreens.IsOnButton(picture","!MatchScreens.IsOnButton(picture",U,''),
("click plays again in the match",G+'Interface/MatchScreens.cs',"Mathf.Min(HudPen.ScaleOf(view), area.width / FitWidth)","HudPen.ScaleOf(view)",U,''),
("too wide",G+'Interface/ScoreTable.cs',"Row = 88f, Portrait = 64f, NameWidth = 176f","Row = 88f, Portrait = 64f, NameWidth = 176f + 0f * 1f",U,''),
]
B=B[:-1]+[("out of the window",G+'Interface/MatchScreens.cs',"float before = pen.Fit(FitWidth, area)","float before = pen.Fit(FitWidth * 0.8f, area)",U,'')]
import re
part=int(sys.argv[1])
rc,o=sh("dotnet build Relay.slnx"); assert rc==0,o[-3000:]
for i,(n,f,a,b,t,fl) in enumerate(B):
    if i%3!=part: continue
    s=open(f).read()
    if s.count(a)!=1: print("BAD PATCH",n,s.count(a)); continue
    open(f,'w').write(s.replace(a,b))
    rc,o=sh("dotnet test "+t+" "+fl)
    open(f,'w').write(s)
    fails=re.findall(r"^\s+Failed (\S+)",o,re.M)
    print("caught " if fails else ("NO BUILD" if "error CS" in o else "MISSED "),n,"|",", ".join(x.split('.')[-1] for x in fails)[:150]); 
    if not fails: print(o[-700:])
E
for p in 0 1 2; do python3 /tmp/b.py $p; done
