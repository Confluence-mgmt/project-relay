dotnet build Relay.slnx 2>&1 | grep -E "error|warn" | sort -u | head -30
for p in Tests/Relay.Protocol.Tests Tests/Relay.Server.Tests Tests/Relay.Client.Tests Tests/Relay.Tools.Tests Tests/Unity/Relay.Game.CloudTests; do dotnet test $p --no-build --logger "console;verbosity=normal" > o.txt 2>&1; grep -E "^\s+Failed |^Failed!|^Passed!|Error Message|Expected|Actual|But was|Assert|\.cs:line|without the table|hits, |Total tests|     Passed: |     Failed: " o.txt | grep -v "^\s*Passed [A-Z]" | head -60; done

cat > /tmp/b.py <<'E'
import subprocess,sys
def sh(c):
    p=subprocess.run(c,shell=True,stdin=subprocess.DEVNULL,stdout=subprocess.PIPE,stderr=subprocess.STDOUT,text=True); return p.returncode,p.stdout
G='Game/Assets/Relay/Runtime/'; P='Game/Packages/com.relay.protocol/Runtime/Protocol/Messages/'; C='Game/Packages/com.relay.client/Runtime/Client/'; S='Server/Relay.Server/'
U='Tests/Unity/Relay.Game.CloudTests'; SV='Tests/Relay.Server.Tests'; CL='Tests/Relay.Client.Tests'; PR='Tests/Relay.Protocol.Tests'
SF='--filter "FullyQualifiedName~ScoresTests|FullyQualifiedName~BountySecretTests"'
B=[
("every later one helps",S+'ScoreSheet.cs',"paidFor == said.OtherId ? _assists","paidFor != EntityIds.None ? _assists",SV,SF),
("rival forgotten",S+'ScoreSheet.cs',"if (EntityIds.IsHero(death.RivalId)) _lastHits[SeatOf(death.RivalId)]++;","",SV,SF),
("not shortened",G+'Interface/ScoreTable.cs',"pen.Shorten(name, Look.Body, NameWidth - Look.Gap)","name",U,''),
("kept at another size",G+'Interface/ScoreTable.cs',"if (unit != namesFor) System.Array.Clear(names, 0, names.Length);","",U,''),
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
for p in 0 1 2; do python3 /tmp/b.py $p; done
