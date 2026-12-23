#!/usr/bin/env bash
export PATH=/opt/dotnet:$HOME/.dotnet:$PATH
CS=Game/Packages/com.relay.core/Runtime/Sim/Combat/CombatStage.cs
mkdir -p Tests/Relay.Sim.Tests/Zz; cat > Tests/Relay.Sim.Tests/Zz/W.cs <<'XEOF'
using Relay.Sim; using Relay.Sim.Tests.Heroes.Jinwoo; using Relay.Sim.Tests.World; using Relay.Sim.Tests.Movement;
namespace Relay.Sim.Tests.Zz { public class ZzWall {
 static Vec2 At(int x,int y)=>new Vec2(x,y);
 [Fact] public void Walls_and_guard() { var o=new List<string>(); var r=new Random(3);
  var g=RealMap.Grid; bool Solid(double x,double y){int cx=(int)Math.Floor((x-g.Origin.X)/250),cy=(int)Math.Floor((y-g.Origin.Y)/250); return cx<0||cy<0||cx>=g.Width||cy>=g.Height||!g.IsGround(cy*g.Width+cx);}
  int Cut(Vec2 p,Vec2 q){int c=0;for(int k=1;k<80;k++)if(Solid(p.X+(q.X-p.X)*k/80.0,p.Y+(q.Y-p.Y)*k/80.0))c++; return (int)(c*Math.Sqrt((double)(q-p).LengthSquared)/80);}
  foreach(var hero in new[]{JinwooKit.Practice,BraumKit.Hero}){ int n=0,landed=0,through=0,most=0; string ex="";
   for(int i=0;i<4000000&&n<20000;i++){ Vec2 a=At(r.Next(-60000,60000),r.Next(-36000,36000)); if(!g.Fits(a))continue; double an=r.NextDouble()*6.283; int d=r.Next(1000,hero.Basic.RangeMm); Vec2 b=At(a.X+(int)(d*Math.Cos(an)),a.Y+(int)(d*Math.Sin(an)));
    if(!g.Fits(b)||Cut(a,b)>0)continue; double an2=r.NextDouble()*6.283; Vec2 goal=At(b.X+(int)(3000*Math.Cos(an2)),b.Y+(int)(3000*Math.Sin(an2))); if(!g.Fits(goal)||Cut(a,goal)==0)continue; n++;
    var w=new WorldState(1,new[]{hero,hero,hero,KiteKit.Practice,KiteKit.Practice,KiteKit.Practice}); w.Heroes[0].Position=a;w.Heroes[3].Position=b; var sim=new Simulation(w,RealMap.Map);
    for(int t=0;t<=hero.Basic.WindupTicks+1;t++){ var c=new List<StampedCommand>(); if(t==0){c.Add(new StampedCommand(0,new Command(0,1,0,Verb.AttackTarget,4,0,0)));c.Add(new StampedCommand(0,new Command(3,1,0,Verb.Move,0,goal.X,goal.Y)));}
      var td=sim.Step(c); if(td.Events.Any(e=>e.Kind==SimEventKind.Damage&&e.SourceId==1)){landed++; int cut=Cut(w.Heroes[0].Position,w.Heroes[3].Position); if(cut>0){through++; if(cut>most){most=cut;ex=$"{w.Heroes[0].Position} -> {w.Heroes[3].Position}";}} break;} } }
   o.Add($"WALL {hero.Basic.WindupTicks}: {n} starts in sight, victim walks round a corner: landed {landed}, with a wall between {through}, thickest {most} mm e.g. {ex}"); }
  // Kite turns and guards while walking off; the blow comes from far away
  foreach(var hero in new[]{JinwooKit.Practice,BraumKit.Hero}) foreach(int face in new[]{-1000,1000}){ int at=hero.Basic.WindupTicks-2; var m=new PracticeMatch(hero,KiteKit.Practice,At(hero.Basic.RangeMm,0)).At(0,Verb.AttackTarget,target:4).At(0,Verb.Move,12000,0,seat:3).At(at,Verb.CastW,face,0,seat:3).Until(hero.Basic.WindupTicks+1);
   o.Add($"GUARD {hero.Basic.WindupTicks} W aimed {face}: "+string.Join(" ",m.Events.Where(e=>e.TargetId==4&&e.Kind!=SimEventKind.AttackStarted).Select(e=>(e.Tick,e.Kind,e.Amount).ToString()))+$" at {m.Enemy.Position.X}"); }
  // Braum blocks, is free, bashes a Jinwoo who walks off
  var f=new PracticeMatch(BraumKit.Hero,JinwooKit.Practice,At(1500,0)).At(0,Verb.AttackTarget,target:1,seat:3).At(3,Verb.CastW,1000).At(7,Verb.AttackTarget,target:4).At(7,Verb.Move,12000,0,seat:3).Until(40);
  o.Add("FREED "+string.Join(" ",f.Events.Select(e=>(e.Tick,e.SourceId,e.Kind,e.Amount).ToString())));
  // haste
  foreach(var hero in new[]{JinwooKit.Practice,BraumKit.Hero}){ var m=new PracticeMatch(hero,KiteKit.Practice,At(hero.Basic.RangeMm,0)); m.Enemy.SpeedBuff=new SpeedBuff(2500,60); m.At(0,Verb.AttackTarget,target:4).At(0,Verb.Move,12000,0,seat:3).Until(20); o.Add($"HASTE {hero.Basic.WindupTicks}: "+string.Join(" ",m.Events.Select(e=>(e.Tick,e.Kind).ToString()))); }
  System.IO.File.WriteAllLines("/tmp/wall.txt",o); } } }
XEOF
go() { dotnet test Tests/Relay.Sim.Tests --nologo --filter "FullyQualifiedName~ZzWall|FullyQualifiedName~AttackReachTests" 2>&1 | grep -E "error|^\s+Failed |Passed!|Failed!|Expected|Actual" | cut -c1-200 | head -20; cat /tmp/wall.txt; }
echo "## now"; go
sed -i 's/HeroReleaseGraceMm = 2_000/HeroReleaseGraceMm = 250/' $CS; echo "## old"; go
python3 - <<'PY'
f='Game/Packages/com.relay.core/Runtime/Sim/Combat/CombatStage.cs'; s=open(f).read()
a='bool standStill = hero.Windup.HasValue || inRange;'; assert s.count(a)==1
s=s.replace(a,'bool steps = hero.Windup.HasValue && hero.Def.Basic.ProjectileSpeedMmPerSec == 0 && target.IsHero;\n            bool standStill = inRange || (hero.Windup.HasValue && !steps);')
open(f,'w').write(s)
PY
echo "## step"; go
