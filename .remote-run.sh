cat > /tmp/b.py <<'P'
import subprocess
B=[('client keeps its guess', 'Game/Packages/com.relay.client/Runtime/Client/MatchClient.cs', 'Own!.Play(Heroes!);', ';'), ('unknown hero kept', 'Game/Packages/com.relay.client/Runtime/Client/MatchClient.cs', 'if (_rules != null && Heroes == null)', 'if (_rules != null && Heroes == null && unknown == 77)'), ('line-up of other heroes taken', 'Game/Packages/com.relay.client/Runtime/Client/ClientState.cs', ' || !LineUp.HasSameHeroes(change.LineUp)', ''), ('practice ignored', 'Game/Packages/com.relay.protocol/Runtime/Protocol/Messages/LineUp.cs', 'HeroKinds.DefOf(_seats[seat].Hero, IsPractice)', 'HeroKinds.DefOf(_seats[seat].Hero, false)'), ('dirty names', 'Game/Packages/com.relay.protocol/Runtime/Protocol/Messages/LineUp.cs', "c != '<' && ", ''), ('names not checked in the join', 'Game/Packages/com.relay.protocol/Runtime/Protocol/Messages/JoinMessage.cs', 'PlayerName.IsFine(Name) ? MessageRefusal.None : MessageRefusal.OutOfRange', 'MessageRefusal.None'), ('changes not told', 'Server/Relay.Server/MatchHost.cs', 'to.Told!.IsSame(now)', 'true'), ('told on every tick', 'Server/Relay.Server/MatchHost.cs', 'to.Told!.IsSame(now)', 'false')]
sh=lambda c:subprocess.run(c,shell=True,stdin=subprocess.DEVNULL,stdout=subprocess.PIPE,stderr=subprocess.STDOUT,text=True).stdout
print(sh('dotnet build Relay.slnx --nologo -v quiet -p:Optimize=true -clp:ErrorsOnly')[-120:],flush=True)
T=['Tests/Relay.Client.Tests','Tests/Relay.Protocol.Tests','Tests/Relay.Server.Tests','Tests/Unity/Relay.Game.CloudTests']
for name,f,a,b in B:
    s=open(f).read(); open(f,'w').write(s.replace(a,b))
    out=''.join(sh('dotnet build '+t+' --nologo -v quiet -p:Optimize=true -clp:ErrorsOnly') for t in T)
    if 'error CS' in out: print('NOT BUILT',name,[l for l in out.split('\n') if 'error' in l][0][-200:],flush=True); open(f,'w').write(s); continue
    out=''.join(sh('timeout 200 dotnet test '+t+' --no-build --nologo --filter "'+q+'"') for t,q in zip(T,['FullyQualifiedName~LineUp','FullyQualifiedName~Messages','FullyQualifiedName~BotSeat.Heroes','FullyQualifiedName~Window|FullyQualifiedName~ProjectTests']))
    fails=sorted({l.strip().split(' [')[0].split('Tests.')[-1].replace('Failed ','') for l in out.split('\n') if l.strip().startswith('Failed ') or '[FAIL]' in l})
    print('caught' if fails else 'MISSED',name,'->',fails[:4],flush=True)
    if not fails: print(out[-300:])
    open(f,'w').write(s)
P
python3 /tmp/b.py
