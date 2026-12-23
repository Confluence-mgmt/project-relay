cat > /tmp/b.py <<'P'
import subprocess
B=[('bots are players', 'Server/Relay.Server/MatchHost.cs', 'bots[seat] ? SeatHolder.Bot : SeatHolder.Nobody', 'SeatHolder.Nobody'), ('no name for the nameless', 'Server/Relay.Server/MatchHost.cs', '$"Player {seat + 1}"', '"Player"'), ('practice not said', 'Server/Relay.Server/MatchHost.cs', '_isPractice = Array.Exists', '_isPractice = false && Array.Exists'), ('same body for all', 'Game/Assets/Relay/Runtime/Draw/DuelPainter.cs', 'standIns[(int)HeroKit.KindOf(casts.KitOf(hero.EntityId))]', 'standIns[1]'), ('own buttons of jinwoo', 'Game/Assets/Relay/Runtime/Duel/DuelSession.cs', 'new OwnPanel(() => HeroKit.Of(client, client.HeroId))', 'new OwnPanel()'), ('casts of jinwoo', 'Game/Assets/Relay/Runtime/Duel/DuelSession.cs', 'new CastBook(isOpen, id => HeroKit.Of(client, id))', 'new CastBook(isOpen)'), ('waiting of jinwoo', 'Game/Assets/Relay/Runtime/Duel/DuelSession.cs', 'new WaitingSkill(() => HeroKit.Of(client, client.HeroId))', 'new WaitingSkill()')]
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
