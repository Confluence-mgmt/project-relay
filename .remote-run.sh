export PATH="$HOME/.dotnet:/opt/dotnet:$PATH"; rm -f Tests/Relay.Server.Tests/ZReview081.cs; rm -rf Tools/TickProbe; git checkout HEAD -- Server 2>/dev/null
cat > /tmp/b.py <<'P'
import subprocess
B='Game/Packages/com.relay.core/Runtime/Sim/Bots/Whole/'; S='Server/Relay.Server/'
br=[
('never recalls',B+'BotModes.cs','return BotWish.Recall();','return BotWish.Walk(home);'),
('friend casts never remembered',B+'BotMemory.cs','if (friend.Cast is SeenCast seenCast) _castAt','if (friend.Cast is SeenCast seenCast && view.Tick < 0) _castAt'),
('sees camps hp unseen',B+'TeamView.cs','bool isSeen = camp.IsAlive && TeamSight.Sees(world, sight, team, camp.Place);','bool isSeen = camp.IsAlive;'),
('timers of the other team',B+'TeamView.cs','camp.State.TimerFor(team)','camp.State.TimerFor(Other(team))'),
('reflex not forgotten in recall',B+'BotPlayer.cs','if (!isAlive || isRecalling) _reflex.Forget();','if (!isAlive) _reflex.Forget();'),
('recall under a gate',B+'BotModes.cs',' || scene.DangerAt(scene.Me.Place, minionsHelp: false, moreMm: 1_000).HasValue',''),
('recall beside a camp',B+'BotModes.cs','if (camp.Hp > 0 && scene.DistanceTo(camp.Place) <= CalmMm) return false;',';'),
('empty match goes on with bots',S+'MatchHost.cs','_emptyTicks = _seats.All(s => s == null)','_emptyTicks = _bots == null && _seats.All(s => s == null)'),
('all bots get one random stream',S+'BotSeats.cs','$"seat-{seat}-{turn}"','"seat"'),
('second bot is the first again',S+'BotSeats.cs','$"seat-{seat}-{turn}"','$"seat-{seat}"'),
('strength ignored',S+'BotSeats.cs','NewBot(seat, _skill, _seed','NewBot(seat, BotSkill.Regular, _seed'),
('fault logged every time',S+'BotSeats.cs','if (!_isFaultLogged) ',''),
('takes over after 10 s',S+'BotSeats.cs','TakeOverTicks = 5 *','TakeOverTicks = 10 *'),
]
sh=lambda c:subprocess.run(c,shell=True,stdin=subprocess.DEVNULL,stdout=subprocess.PIPE,stderr=subprocess.STDOUT,text=True).stdout
for n,f,a,b in br:
    s=open(f).read()
    if s.count(a)!=1: print('BAD',n,s.count(a)); continue
    open(f,'w').write(s.replace(a,b))
    o=sh('for p in Server Sim; do dotnet build Tests/Relay.$p.Tests --nologo -v quiet -p:Optimize=true -clp:ErrorsOnly; done')
    if 'error CS' in o: print('NOT BUILT',n,o[:300]); open(f,'w').write(s); continue
    o=sh('dotnet test Tests/Relay.Server.Tests --no-build --nologo --filter BotSeatTests; dotnet test Tests/Relay.Sim.Tests --no-build --nologo --filter "FullyQualifiedName~Bots"')
    fails=sorted({l.split('[FAIL]')[0].split('Tests.')[-1].strip() for l in o.split('\n') if '[FAIL]' in l})
    print('caught' if fails else 'MISSED',n,fails[:4], '' if fails else o[-250:],flush=True); open(f,'w').write(s)
P
dotnet build Relay.slnx --nologo -v quiet -p:Optimize=true -clp:ErrorsOnly | tail -3; python3 /tmp/b.py
