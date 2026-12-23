import subprocess,sys,re,time
B='Game/Packages/com.relay.core/Runtime/Sim/Bots/Whole/'; T='Tools/Relay.Tools/Match/'
M=[
("base",None,None,None),
("camp timers of the other team",B+'TeamView.cs',"camp.State.TimerFor(team)","camp.State.TimerFor(Other(team))"),
("no time to notice a foe",B+'BotMemory.cs',"_seenSince[foe] >= 0 && tick - _seenSince[foe] >= reactionTicks","_seenSince[foe] >= 0"),
("no siege mode",B+'BotPlayer.cs',"new SiegeMode(), ",""),
("no defend mode",B+'BotPlayer.cs',"new DefendMode(), ",""),
("no help mode",B+'BotPlayer.cs',"new HelpMode(), ",""),
("no group mode",B+'BotPlayer.cs',"new GroupMode(), ",""),
("no assault mode",B+'BotPlayer.cs',"new AssaultMode(), ",""),
("no ring mode",B+'BotPlayer.cs',"new RingMode(), ",""),
("no jungle mode",B+'BotPlayer.cs',"new JungleMode(), ",""),
("report: first gate winner inverted",T+'MatchReport.cs',"r.Gates[0].Owner != r.Winner","r.Gates[0].Owner == r.Winner"),
("report: behind = ahead",T+'MatchRecord.cs',"WorstBehind[(int)winner]","WorstBehind[1 - (int)winner]"),
("report: worst behind swapped at the source",T+'MatchRecord.cs',"_worstBehind[0] = Math.Max(_worstBehind[0], -lead);","_worstBehind[0] = Math.Max(_worstBehind[0], lead);"),
("report: more gold wins inverted",T+'MatchReport.cs',"r.Lead(minute) > 0 == (r.Winner == Team.Blue)","r.Lead(minute) < 0 == (r.Winner == Team.Blue)"),
("report: takedowns go to the victim",T+'MatchRecord.cs',"_takedowns[paid.UnitId - EntityIds.FirstHero]++","_takedowns[victimId - EntityIds.FirstHero]++"),
("report: core never fell",T+'MatchRecord.cs',"_coreFell = true;","{ }"),
("report: gate owner swapped",T+'MatchRecord.cs',"_gates.Add((now, death.Team!.Value))","_gates.Add((now, 1 - death.Team!.Value))"),
("foe cast counts at once",B+'BotMemory.cs',"cast < 0 || tick < cast + reactionTicks ||","cast < 0 ||"),
("press not forgotten at death",B+'BotPlayer.cs',"if (!isAlive) _reflex.Forget();",""),
("stun not known",B+'TeamView.cs',"!Braces.MayAct(hero) || hero.Has(StatusKind.Stun)","!Braces.MayAct(hero)"),
("assault: late rule for whoever leads too",B+'BotModes.cs',"scene.Tick >= LateTick && TeamPlan.Lead(scene.View) <= 0","scene.Tick >= LateTick"),
("assault: does not care for the own core",B+'BotModes.cs',"lead < 0 || IsNeededAtHome(scene)","lead < 0"),
("shot goes through covered",B+'BotKit.cs',"&& IsCovered(scene, foe.Place, shot.WidthMm)","&& false"),
]
which=[int(x) for x in sys.argv[1].split(',')]
for k in which:
    n,f,a,b=M[k]
    if f:
        s=open(f).read()
        if s.count(a)!=1: print("PATTERN",n,s.count(a)); continue
        open(f,'w').write(s.replace(a,b))
    t=time.time(); out=''
    for p,flt in (('Tests/Relay.Sim.Tests','FullyQualifiedName~Relay.Sim.Tests.Bots.Bot'),('Tests/Relay.Tools.Tests','FullyQualifiedName~Matches')):
        out+=subprocess.run(['dotnet','test',p,'-p:Optimize=true','--filter',flt,'--logger','console;verbosity=normal'],capture_output=True,text=True).stdout
    if f: open(f,'w').write(s)
    fails=sorted(set(x.split('.')[-1] for x in re.findall(r'Failed (\S+) \[',out))); err=re.findall(r'error \w+:.*',out)[:2]
    print(f"{'CAUGHT ' if fails else 'BUILD? ' if err else 'SURVIVED'} {n}: {fails or err} {time.time()-t:.0f}s",flush=True)
    if not f: print('\n'.join(re.findall(r'(?:Passed|Failed) .*\[.*\]',out)))
