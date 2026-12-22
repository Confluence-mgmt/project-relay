import subprocess,sys,re,time
B='Game/Packages/com.relay.core/Runtime/Sim/Bots/Whole/'; T='Tools/Relay.Tools/Match/'
M=[
("base",None,None,None),
("foe heroes through fog",B+'TeamView.cs',"if (!hero.IsAlive || !isOwn && !Sees(world.UnitAt(hero.Seat))) continue;","if (!hero.IsAlive) continue;"),
("minions through fog",B+'TeamView.cs',"if (!Sees(world.UnitAt(first + i))) continue;",""),
("camps through fog",B+'TeamView.cs',"camp.IsAlive && TeamSight.Sees(world, sight, team, camp.Place)","camp.IsAlive"),
("camp timers of the other team",B+'TeamView.cs',"camp.State.TimerFor(team)","camp.State.TimerFor(Other(team))"),
("shots through fog",B+'TeamView.cs',"if (!TeamSight.Sees(world, sight, team, place)) continue;",""),
("no time to notice a foe",B+'BotMemory.cs',"_seenSince[foe] >= 0 && tick - _seenSince[foe] >= reactionTicks","_seenSince[foe] >= 0"),
("no reaction time to casts",B+'BotReflex.cs',"scene.Tick - cast.StartTick < scene.Skill.ReactionTicks || ",""),
("no gap between orders",B+'BotPlayer.cs',"tick - _lastOrderTick < Skill.CommandGapTicks","false"),
("aim not turned for red",B+'MatchBots.cs',"Vec2 aim = TeamView.Turned(team, wish.Aim)","Vec2 aim = wish.Aim"),
("never goes home",B+'BotModes.cs',"return memory.IsGoingHome ? Wants.GoHome : Wants.None;","return Wants.None;"),
("no siege mode",B+'BotPlayer.cs',"new SiegeMode(), ",""),
("no defend mode",B+'BotPlayer.cs',"new DefendMode(), ",""),
("no help mode",B+'BotPlayer.cs',"new HelpMode(), ",""),
("no group mode",B+'BotPlayer.cs',"new GroupMode(), ",""),
("no ring mode",B+'BotPlayer.cs',"new RingMode(), ",""),
("report: first gate winner inverted",T+'MatchReport.cs',"r.Gates[0].Owner != r.Winner","r.Gates[0].Owner == r.Winner"),
("report: behind = ahead",T+'WholeMatch.cs',"winner == Team.Blue ? -Lead(m) : Lead(m)","winner == Team.Blue ? Lead(m) : -Lead(m)"),
("report: more gold wins inverted",T+'MatchReport.cs',"r.Lead(minute) > 0 == (r.Winner == Team.Blue)","r.Lead(minute) < 0 == (r.Winner == Team.Blue)"),
("report: kills go to the victim",T+'WholeMatch.cs',"_kills[death.KillerId - 1]++","_kills[death.VictimId - 1]++"),
("report: core never fell",T+'WholeMatch.cs',"else CoreFell = true;","else { }"),
("report: gate owner swapped",T+'WholeMatch.cs',"_gates.Add((now, fallen.Team))","_gates.Add((now, 1 - fallen.Team))"),
]
lo,hi=int(sys.argv[1]),int(sys.argv[2])
for n,f,a,b in [M[0]]*(lo==0)+M[max(1,lo):hi]:
    if f:
        s=open(f).read(); assert s.count(a)==1,(n,s.count(a)); open(f,'w').write(s.replace(a,b))
    t=time.time(); out=''
    for p,flt in (('Tests/Relay.Sim.Tests','FullyQualifiedName~BotSightTests'),('Tests/Relay.Tools.Tests','FullyQualifiedName~Matches')):
        out+=subprocess.run(['dotnet','test',p,'--filter',flt,'--logger','console;verbosity=normal'],capture_output=True,text=True).stdout
    if f: open(f,'w').write(s)
    fails=sorted(set(re.findall(r'Failed (\S+) \[',out))); err=re.findall(r'error \w+:.*',out)[:2]
    print(f"{'CAUGHT ' if fails else 'BUILD? ' if err else 'SURVIVED'} {n}: {fails or err} {time.time()-t:.0f}s",flush=True)
    if not f: print('\n'.join(re.findall(r'(?:Passed|Failed) .*\[.*\]',out)))
