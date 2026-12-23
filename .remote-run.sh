export PATH="$HOME/.dotnet:$PATH"
cat > /tmp/mut.py <<'P'
import subprocess,re,time
B='Game/Packages/com.relay.core/Runtime/Sim/Bots/Whole/'; T='Tools/Relay.Tools/Match/'
M=[
("camp timers of the other team",B+'TeamView.cs',"camp.State.TimerFor(team)","camp.State.TimerFor(Other(team))"),
("no time to notice a foe",B+'BotMemory.cs',"_seenSince[foe] >= 0 && tick - _seenSince[foe] >= reactionTicks","_seenSince[foe] >= 0"),
("no reaction time to casts",B+'BotReflex.cs',"scene.Tick - cast.StartTick < scene.Skill.ReactionTicks || ",""),
("press after death",B+'BotPlayer.cs',"if (!isAlive) _reflex.Forget();",""),
("does not feel a stun",B+'TeamView.cs'," || hero.Has(StatusKind.Stun)",""),
("no assault",B+'BotPlayer.cs',"new AssaultMode(), ",""),
("no siege",B+'BotPlayer.cs',"new SiegeMode(), ",""),
("no defend",B+'BotPlayer.cs',"new DefendMode(), ",""),
("no help",B+'BotPlayer.cs',"new HelpMode(), ",""),
("no group",B+'BotPlayer.cs',"new GroupMode(), ",""),
("no ring",B+'BotPlayer.cs',"new RingMode(), ",""),
("first gate winner inverted",T+'MatchReport.cs',"r.Gates[0].Owner != r.Winner","r.Gates[0].Owner == r.Winner"),
("came back from inverted",T+'MatchRecord.cs',"WorstBehind[(int)winner]","WorstBehind[1 - (int)winner]"),
("worst behind swapped",T+'MatchRecord.cs',"Math.Max(_worstBehind[0], -lead)","Math.Max(_worstBehind[0], lead)"),
("more gold wins inverted",T+'MatchReport.cs',"r.Lead(minute) > 0 == (r.Winner == Team.Blue)","r.Lead(minute) < 0 == (r.Winner == Team.Blue)"),
("takedown to the victim",T+'MatchRecord.cs',"_takedowns[paid.UnitId - EntityIds.FirstHero]++","_takedowns[victimId - EntityIds.FirstHero]++"),
("core never fell",T+'MatchRecord.cs',"_coreFell = true","_coreFell = false"),
("gate owner swapped",T+'MatchRecord.cs',"_gates.Add((now, death.Team!.Value))","_gates.Add((now, 1 - death.Team!.Value))"),
]
for n,f,a,b in M:
    s=open(f).read(); assert s.count(a)==1,(n,s.count(a)); open(f,'w').write(s.replace(a,b)); out=''
    for p,flt in (('Tests/Relay.Sim.Tests','FullyQualifiedName~Bots'),('Tests/Relay.Tools.Tests','FullyQualifiedName~Matches')):
        out+=subprocess.run(['dotnet','test',p,'-p:Optimize=true','--filter',flt],capture_output=True,text=True).stdout
    open(f,'w').write(s)
    fails=sorted(set(re.findall(r'Failed (\S+) \[',out))); err=re.findall(r'error \w+:.*',out)[:2]
    print('CAUGHT  ' if fails else 'BUILD?  ' if err else 'SURVIVED',n,[x.split('.')[-1] for x in fails] or err,flush=True)
P
python3 -I /tmp/mut.py
