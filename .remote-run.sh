cat > Tests/Relay.Sim.Tests/Lanes/ZProbe.cs <<'C'
using Relay.Sim; using Relay.Sim.Tests.World; using Xunit.Abstractions;
namespace Relay.Sim.Tests.Lanes { public class ZProbe { readonly ITestOutputHelper o; public ZProbe(ITestOutputHelper x)=>o=x;
 [Fact] public void Go(){ int all=0,wf=0,we=0; var grid=TestField.Map.GridOf(500,0);
  foreach(bool enemy in new[]{false,true}) foreach(int d in new[]{2550,2700,2800,2900,3000,3100,3200,3350,3500,3600,3700}) for(int a=0;a<360;a+=10){
   int dx=(int)(d*Math.Cos(a*Math.PI/180)),dy=(int)(d*Math.Sin(a*Math.PI/180)); var p=new Vec2(-46000+dx,26000+dy); if(!grid.Fits(p)) continue;
   var m=new LaneMatch(); for(int k=0;k<4;k++){ int seat=(k<2)!=enemy?k%2:3+k%2; m.Hero(seat,k<2?p.X:-p.X,k%2==0?p.Y:-p.Y,false);}
   int late=0; var left=new Dictionary<int,int>(); var born=new Dictionary<int,int>();
   while(m.World.Tick<2100){ m.Step(); foreach(var u in m.World.Minions){ born.TryAdd(u.Id,m.World.Tick); if(Math.Abs(u.Place.X)<42000&&!left.ContainsKey(u.Id)) left[u.Id]=m.World.Tick-born[u.Id]; } }
   foreach(var id in born.Keys) if(!left.ContainsKey(id)) late++;
   int max=left.Values.Max(); if(enemy) we=Math.Max(we,max); else wf=Math.Max(wf,max); all++; if(max>(enemy?520:300)||late>0) o.WriteLine($"P enemy={enemy} d={d} a={a} max={max} never={late}"); }
  o.WriteLine($"P spots {all} worst friend {wf} enemy {we}"); } } }
C
dotnet test Tests/Relay.Sim.Tests -c Release --nologo --filter ZProbe -l "console;verbosity=detailed" | grep -E "error| P |Tick|Failed"
rm Tests/Relay.Sim.Tests/Lanes/ZProbe.cs
cat > /tmp/b.py <<'P'
import subprocess,re
D="Game/Packages/com.relay.core/Runtime/Sim/"; M=D+"Loop/Stages/Lanes/LaneMarch.cs"; S=D+"Loop/Stages/Lanes/LaneStage.cs"; G=D+"Loop/Stages/Lanes/LaneGround.cs"
B=[("none",M,"",""),
("keep does nothing",G,"if (Allows(field, road, wanted)) return wanted;","if (wanted.X < 9999999) return wanted;"),
("odd one never changes",S,"world.LanesMemory.Waves % 2) / 2","0) / 2"),
("front half outside",S,"isInner == (lane","isInner != (lane"),
("offset 2.35",M,"AroundMm = 750","AroundMm = 350"),
("no turn for heroes",M,"                        TurnSide(ref me);\n                        hand = -hand;",""),
("shots blockable",S,"me.Place, canBeBlocked: numbers.CanBeBlocked);","me.Place);"),
("structures do not help",S,"if (structure.IsAlive && structure.Team == victim.Team)","if (world.Tick < 0)"),
("minions do not help",S,"if (minion.IsAlive && minion.Team == victim.Team)","if (world.Tick < 0)"),
("shield no help",S," && hurt.Kind != SimEventKind.ShieldDamaged",""),
("victim must live",S,"|| attacker.Team == victim.Team","|| attacker.Team == victim.Team || !victim.IsAlive"),
("all seen",S,"isSeen: !matters ||","isSeen: true ||"),
("toSource",S,"toSource: me.Place - target.Place","toSource: target.Place - me.Place"),
("no cancel on stop",S,"                    tick.AddEvent(world, SimEventKind.AttackCancelled, castId, me.Id, aimedAt);\n                    break;","                    break;"),
("no cancel on change",S,"if (aimedAt != EntityIds.None) tick.AddEvent","if (world.Tick < 0) tick.AddEvent"),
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
