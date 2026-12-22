cat > /tmp/b.py <<'P'
import subprocess,re
D="Game/Packages/com.relay.core/Runtime/Sim/"; M=D+"Loop/Stages/Lanes/LaneMarch.cs"; S=D+"Loop/Stages/Lanes/LaneStage.cs"; G=D+"Loop/Stages/Lanes/LaneGround.cs"
B=[("none",M,"",""),
("keep does nothing",G,"if (Allows(field, road, wanted)) return wanted;","return wanted;"),
("odd one never changes",S,"world.LanesMemory.Waves % 2) / 2","0) / 2"),
("front half outside",S,"isInner == (lane","isInner != (lane"),
("offset 2.35",M,"AroundMm = 750","AroundMm = 350"),
("no turn for heroes",M,"                        TurnSide(ref me);\n                        hand = -hand;",""),
("no turn when waiting",M,"-HandOf(me.Team, me.Path.Side))) TurnSide(ref me);","-HandOf(me.Team, me.Path.Side))) { }"),
("shots blockable",S,"me.Place, canBeBlocked: numbers.CanBeBlocked);","me.Place);"),
("structures do not help",S,"if (structure.IsAlive && structure.Team == victim.Team)","if (false)"),
("minions do not help",S,"if (minion.IsAlive && minion.Team == victim.Team)","if (false)"),
("shield no help",S," && hurt.Kind != SimEventKind.ShieldDamaged",""),
("victim must live",S,"|| attacker.Team == victim.Team","|| attacker.Team == victim.Team || !victim.IsAlive"),
("all seen",S,"isSeen: !matters ||","isSeen: true ||"),
("toSource",S,"toSource: me.Place - target.Place","toSource: target.Place - me.Place"),
("no cancel on stop",S,"                    tick.AddEvent(world, SimEventKind.AttackCancelled, castId, me.Id, aimedAt);\n                    break;","                    break;"),
("no cancel on change",S,"if (aimedAt != EntityIds.None) tick.AddEvent","if (false) tick.AddEvent"),
("shot cast 0",S,"FireFollowingShot(me.Id, me.Team, castId","FireFollowingShot(me.Id, me.Team, 0"),
("blow cast 0",S,"new PendingHit(castId","new PendingHit(0"),
("push cap",M,"MostPushMm = 300","MostPushMm = 3000"),
("same spot blue/red",M,"me == Team.Blue ? -1 : 1, 0)","me == Team.Blue ? 1 : -1, 0)"),
("same spot friends",M,"isFirst ? 1 : -1","isFirst ? -1 : 1"),
("chaser long side",M,"hand = side > 0 ? 1 : -1;","hand = side > 0 ? -1 : 1;"),
("chaser own side",M,"if (side != 0) hand = side > 0 ? 1 : -1;",""),
]
for n,f,a,b in B:
    s=open(f).read()
    if a and s.count(a)!=1: print("??",n,s.count(a)); continue
    open(f,"w").write(s.replace(a,b) if a else s)
    try: o=subprocess.run(["dotnet","test","Tests/Relay.Sim.Tests","-c","Release","--nologo","--filter","LaneRules|LanesAlive"],capture_output=True,text=True,timeout=300).stdout
    except subprocess.TimeoutExpired: o="  Failed TIMEOUT ["
    open(f,"w").write(s)
    fails=sorted(set(re.findall(r"^  Failed (?:\S*\.)?(\w+)",o,re.M))); 
    print(f"{n:24}", "ERROR "+re.search("error CS.*",o).group(0)[:90] if "error CS" in o else fails or ("SURVIVED" if "Passed!" in o else o[-300:]),flush=True)
P
python3 /tmp/b.py
