cat > /tmp/b.py <<'P'
import subprocess
B=[('no arrows', 'Game/Assets/Relay/Runtime/Duel/CastBook.cs', 'arrows.Enqueue(', ';_ = ('), ('piercing shot ends', 'Game/Assets/Relay/Runtime/Duel/CastBook.cs', '!shot.Def.Pierces && ', ''), ('unknown hero tried for ever', 'Game/Assets/Relay/Runtime/Duel/DuelSession.cs', 'Client.State.UnknownHero != null || why', 'why'), ('bots are news', 'Game/Assets/Relay/Runtime/Duel/WhoIsWho.cs', 'entry.Holder == SeatHolder.Bot && left[seat] != null', 'entry.Holder == SeatHolder.Bot'), ('list always there', 'Game/Assets/Relay/Runtime/Match/MatchView.cs', 'DuelControls.IsLineUpHeld() || session.Client.State.Newest.Tick == 0', 'true'), ('name not sent', 'Game/Assets/Relay/Runtime/Duel/DuelScreen.cs', 'rules, options.Name)', 'rules)'), ('brace not shown', 'Game/Assets/Relay/Runtime/Duel/CastBook.cs', 'guard.WindowTicks + guard.Brace.Value.Ticks : guard.WindowTicks', 'guard.WindowTicks : guard.WindowTicks')]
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
