cat > /tmp/b.py <<'P'
import subprocess,sys
B='Game/Packages/com.relay.core/Runtime/Sim/Bots/Whole/'; S='Server/Relay.Server/'
breaks=[
('own cooldowns of friends',B+'BotScene.cs','Memory.IsFriendReady(friend.Index, slot, friend.Def.Ability(slot)!, Tick, Skill.ReactionTicks)','View.Own[friend.Index].Ability(slot).Charges > 0'),
('sees hidden heroes',B+'TeamView.cs','if (!hero.IsAlive || !isOwn && !Sees(world.UnitAt(hero.Seat))) continue;','if (!hero.IsAlive) continue;'),
('sees hidden minions',B+'TeamView.cs','if (!Sees(world.UnitAt(first + i))) continue;',''),
('knows casts it did not see begin',B+'BotMemory.cs','_seenSince[foe] >= 0 && _seenSince[foe] <= cast.StartTick + 1','true'),
('never recalls',B+'BotModes.cs','if (!IsWorthRecalling(scene, home))','if (true)'),
('recalls always',B+'BotModes.cs','if (!IsWorthRecalling(scene, home))','if (scene.Tick < 0)'),
('orders during recall',B+'BotPlayer.cs','if (isRecalling)\n','if (isRecalling && tick < 0)\n'),
('no pause after a failed recall',B+'BotModes.cs','scene.Tick < scene.Memory.NextRecallTick || ',''),
('forgets who has gone',B+'BotModes.cs','scene.Tick - seen <= LostTicks','scene.Tick - seen < 0'),
('ignores minions',B+'BotModes.cs','scene.CountMinions(false, scene.Me.Place, CalmMm) > 0 || ',''),
('recalls when near',B+'BotModes.cs','if (scene.WalkTicks(home) < RecallStage.ChannelTicks + RecallGainTicks) return false;',''),
('recalls while rooted',B+'BotModes.cs','scene.Own.IsRooted || ',''),
('bot takes over at once',S+'BotSeats.cs','++_goneTicks[seat] > TakeOverTicks','true'),
('bot never takes over',S+'BotSeats.cs','++_goneTicks[seat] > TakeOverTicks','false'),
('bot stays when he is back',S+'BotSeats.cs','                    _bots[seat] = null;\n',''),
('gone ticks add up',S+'BotSeats.cs','                    _goneTicks[seat] = 0;\n',''),
('sequence not counted on',S+'MatchHost.cs','                    _lastSequence[order.Command.Seat] = order.Command.Sequence;\n',''),
('bots not in the queue',S+'MatchHost.cs','                    arrived.Add(order);\n',''),
('bot fault goes through',S+'BotSeats.cs','                return Array.Empty<StampedCommand>();\n','                throw;\n'),
('duel with bots',S+'MatchHost.cs','settings.Bots != null && settings.Map?.Map.Field == null','false'),
('needs two players',S+'DevServer.cs','bots == null ? 2 : 1','2'),
('heroes default',S+'DevServer.cs','bots == null ? "jinwoo,jinwoo,jinwoo" : Lineup.Usual','"jinwoo,jinwoo,jinwoo"'),
('practice ignored',S+'Lineup.cs','isPractice ? All[index].Practice : All[index].Real','All[index].Real'),
]
sh=lambda c:subprocess.run(c,shell=True,stdin=subprocess.DEVNULL,stdout=subprocess.PIPE,stderr=subprocess.STDOUT,text=True).stdout
LO,HI=(16, 23)
print(sh('git status --short | head; dotnet build Relay.slnx --nologo -v quiet -p:Optimize=true -clp:ErrorsOnly')[-300:],flush=True)
breaks=breaks[LO:HI]
for name,f,a,b in breaks:
    s=open(f).read(); assert s.count(a)==1,(name,s.count(a))
    open(f,'w').write(s.replace(a,b))
    out=sh('dotnet build Tests/Relay.Server.Tests --nologo -v quiet -p:Optimize=true -clp:ErrorsOnly; dotnet build Tests/Relay.Sim.Tests --nologo -v quiet -p:Optimize=true -clp:ErrorsOnly')
    if 'error CS' in out: print('NOT BUILT',name,[l for l in out.split('\n') if 'error' in l][0]); open(f,'w').write(s); continue
    out=sh('dotnet test Tests/Relay.Server.Tests --no-build --nologo --filter BotSeatTests; dotnet test Tests/Relay.Sim.Tests --no-build --nologo --filter "FullyQualifiedName~BotRecall|FullyQualifiedName~BotSight"')
    fails=sorted({l.split('[FAIL]')[0].split('Tests.')[-1].strip() for l in out.split('\n') if '[FAIL]' in l})
    print('caught' if fails else 'MISSED',name,'->',fails,flush=True)
    open(f,'w').write(s)
    if not fails: print(out[-700:],flush=True)
P
python3 /tmp/b.py
