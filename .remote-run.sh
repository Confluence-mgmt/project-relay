cat > /tmp/b.py <<'E'
import subprocess,sys
def sh(c):
    p=subprocess.run(c,shell=True,stdin=subprocess.DEVNULL,stdout=subprocess.PIPE,stderr=subprocess.STDOUT,text=True); return p.returncode,p.stdout
G='Game/Assets/Relay/Runtime/'; P='Game/Packages/com.relay.protocol/Runtime/Protocol/Messages/'; C='Game/Packages/com.relay.client/Runtime/Client/'; S='Server/Relay.Server/'
U='Tests/Unity/Relay.Game.CloudTests'; SV='Tests/Relay.Server.Tests'; CL='Tests/Relay.Client.Tests'; PR='Tests/Relay.Protocol.Tests'
SF='--filter "FullyQualifiedName~ScoresTests|FullyQualifiedName~BountySecretTests"'
B=[
("keys swapped",G+'Specs/SpecWindow.cs',"key == 0 ? ChoiceSide.Left : ChoiceSide.Right","key != 0 ? ChoiceSide.Left : ChoiceSide.Right",U,'--filter "FullyQualifiedName~SpecWindowTests"'),
("not deaf",G+'Specs/SpecWindow.cs',"now - changedAt >= DeafSeconds","true",U,'--filter "FullyQualifiedName~SpecWindowTests"'),
("deaf only at first",G+'Specs/SpecWindow.cs',"if (isNew || isSmall != IsSmall) changedAt = now;","if (isNew) changedAt = now;",U,'--filter "FullyQualifiedName~SpecWindowTests"'),
("key left for the game",G+'Specs/SpecWindow.cs',"                pressed.Seat = null;\n","",U,'--filter "FullyQualifiedName~SpecWindowTests"'),
("keys taken from the rams",G+'Specs/SpecWindow.cs',"if (!specs.AreKeysTaken)\n","if (true)\n",U,'--filter "FullyQualifiedName~SpecWindowTests"'),
("right click swallowed",G+'Specs/SpecWindow.cs',"if (Pointed != null) pressed.LeftClick = false;","if (Pointed != null) pressed.LeftClick = pressed.RightClick = false;",U,'--filter "FullyQualifiedName~SpecWindowTests"'),
("too low",G+'Specs/SpecWindow.cs',"Top = ScoreBar.Height + 10f","Top = ScoreBar.Height + 20f",U,'--filter "FullyQualifiedName~SpecWindowTests"'),
("over the seconds when dead",G+'Specs/SpecWindow.cs',"DeadGap = 396f","DeadGap = 360f",U,'--filter "FullyQualifiedName~SpecWindowTests"'),
("never small",G+'Specs/SpecWindow.cs',"now - foughtAt < CalmSeconds","false && now - foughtAt < CalmSeconds",U,'--filter "FullyQualifiedName~SpecWindowTests"'),
("jumps back at once",G+'Specs/SpecWindow.cs',"CalmSeconds = 1.5f","CalmSeconds = 0.1f",U,'--filter "FullyQualifiedName~SpecWindowTests"'),
("asks again after the choice",G+'Specs/SpecWindow.cs',"specs.Offer is SpecOffer offer && offer.Picked == null &&","specs.Offer is SpecOffer offer &&",U,'--filter "FullyQualifiedName~SpecWindowTests"'),
("late is not red",G+'Specs/SpecWindow.cs',"ticksLeft <= LateTicks ? Look.Red","ticksLeft < 0 ? Look.Red",U,'--filter "FullyQualifiedName~SpecWindowTests"'),
("upgrade missing in the table",G+'Specs/SpecWindow.cs',"if (isTable && known.Upgrade","if (!isTable && known.Upgrade",U,'--filter "FullyQualifiedName~SpecWindowTests"'),
("sign over the letter",G+'Interface/ScoreBar.cs',"Face - Mark / 2f, Mark, Mark)","Face - Mark, Mark, Mark)",U,'--filter "FullyQualifiedName~SpecWindowTests"'),
("wrong number on a card",G+'Specs/SpecCard.cs',"the last punch does 150%","the last punch does 250%",U,'--filter "FullyQualifiedName~SpecWindowTests"'),
("wrong hero's upgrade",G+'Specs/SpecCard.cs',"UpgradeId.Nail, \"Nail\"","UpgradeId.Nail, \"Reversal\"",U,'--filter "FullyQualifiedName~SpecWindowTests"'),
("marks not passed on",G+'Duel/DuelScreen.cs',"Session.Client.HeroId, Marks);","Session.Client.HeroId);",U,'--filter "FullyQualifiedName~SpecWindowTests"'),
("new object on a frame",G+'Specs/SpecWindow.cs',"SpecSign.OfSpec(known), Look.Brass","SpecSign.Of(new HeroSpec(known.Spec)), Look.Brass",U,'--filter "FullyQualifiedName~SpecWindowTests"'),
]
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
for p in 1; do python3 /tmp/b.py $p; done
