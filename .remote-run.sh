cat > /tmp/b.py <<'P'
import subprocess
B=[('recalls at a gate', 'Game/Packages/com.relay.core/Runtime/Sim/Bots/Whole/BotModes.cs', ' || scene.DangerAt(scene.Me.Place, minionsHelp: false, moreMm: 1_000).HasValue', ''), ('no margin at a gate', 'Game/Packages/com.relay.core/Runtime/Sim/Bots/Whole/BotModes.cs', 'minionsHelp: false, moreMm: 1_000).HasValue) return false;', 'minionsHelp: false).HasValue) return false;'), ('recalls at a camp', 'Game/Packages/com.relay.core/Runtime/Sim/Bots/Whole/BotModes.cs', 'camp.Hp > 0 && scene.DistanceTo(camp.Place)', 'camp.Hp < 0 && scene.DistanceTo(camp.Place)'), ('keeps the old press', 'Game/Packages/com.relay.core/Runtime/Sim/Bots/Whole/BotPlayer.cs', 'if (!isAlive || isRecalling) _reflex.Forget();', 'if (!isAlive) _reflex.Forget();'), ('one bot stops the rest', 'Game/Packages/com.relay.core/Runtime/Sim/Bots/Whole/MatchBots.cs', '                    failed(bot, e);\n', '                    failed(bot, e);\n                    break;\n'), ('said each time', 'Server/Relay.Server/BotSeats.cs', '                _isFaultLogged[bot.Seat] = true;\n', ''), ('nothing to throw to', 'Game/Packages/com.relay.core/Runtime/Sim/Bots/Whole/MatchBots.cs', 'catch (Exception e) when (failed != null)\n                {\n                    failed(', 'catch (Exception e)\n                {\n                    failed?.Invoke('), ('warm-up never joins', 'Server/Relay.Server/WarmStart.cs', 'if (!hasJoined && client', 'if (hasJoined && client')]
sh=lambda c:subprocess.run(c,shell=True,stdin=subprocess.DEVNULL,stdout=subprocess.PIPE,stderr=subprocess.STDOUT,text=True).stdout
print(sh('dotnet build Relay.slnx --nologo -v quiet -p:Optimize=true -clp:ErrorsOnly')[-120:],flush=True)
T=['Tests/Relay.Sim.Tests','Tests/Relay.Server.Tests']
for name,f,a,b in B:
    s=open(f).read(); open(f,'w').write(s.replace(a,b))
    out=''.join(sh('dotnet build '+t+' --nologo -v quiet -p:Optimize=true -clp:ErrorsOnly') for t in T)
    if 'error CS' in out: print('NOT BUILT',name,[l for l in out.split('\n') if 'error' in l][0][-200:],flush=True); open(f,'w').write(s); continue
    out=''.join(sh('timeout 200 dotnet test '+t+' --no-build --nologo --filter "'+q+'"') for t,q in zip(T,['FullyQualifiedName~BotRecall','FullyQualifiedName~BotSeat']))
    fails=sorted({l.strip().split(' [')[0].split('Tests.')[-1].replace('Failed ','') for l in out.split('\n') if l.strip().startswith('Failed ') or '[FAIL]' in l})
    print('caught' if fails else 'MISSED',name,'->',fails[:4],flush=True)
    if not fails: print(out[-300:])
    open(f,'w').write(s)
P
python3 /tmp/b.py
