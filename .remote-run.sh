#!/usr/bin/env bash
export PATH=/opt/dotnet:$HOME/.dotnet:$PATH
CS=Game/Packages/com.relay.core/Runtime/Sim/Combat/CombatStage.cs
mkdir -p Tests/Relay.Sim.Tests/Zz; cat > Tests/Relay.Sim.Tests/Zz/W.cs <<'XEOF'
using Relay.Sim; using Relay.Sim.Tests.Heroes.Jinwoo; using Relay.Sim.Tests.World; using Relay.Sim.Tests.Movement;
namespace Relay.Sim.Tests.Zz { public class ZzWall {
 static Vec2 At(int x,int y)=>new Vec2(x,y);
 [Fact] public void Walls_and_guard() { var o=new List<string>(); var r=new Random(3);
  foreach(var hero in new[]{JinwooKit.Practice,BraumKit.Hero}){ int n=0,landed=0,through=0,far=0,startsThrough=0; string ex="";
   for(int i=0;i<30000&&n<4000;i++){ int sx=r.Next(2)==0?-21000:21000, sy=r.Next(2)==0?6000:-6000; bool In(double x,double y)=>Math.Abs(x-sx)<4000&&Math.Abs(y-sy)<1500;
    Vec2 a=At(sx+r.Next(-6000,6000),sy+r.Next(-3500,3500)); double an=r.NextDouble()*6.283; int d=r.Next(1000,hero.Basic.RangeMm); Vec2 b=At(a.X+(int)(d*Math.Cos(an)),a.Y+(int)(d*Math.Sin(an)));
    if(!RealMap.Grid.Fits(a)||!RealMap.Grid.Fits(b))continue; bool Cut(Vec2 p,Vec2 q){for(int k=1;k<40;k++)if(In(p.X+(q.X-p.X)*k/40.0,p.Y+(q.Y-p.Y)*k/40.0))return true;return false;}
    if(Cut(a,b)){startsThrough++;continue;}
    var w=new WorldState(1,new[]{hero,hero,hero,KiteKit.Practice,KiteKit.Practice,KiteKit.Practice}); w.Heroes[0].Position=a;w.Heroes[3].Position=b; var sim=new Simulation(w,RealMap.Map);
    Vec2 goal=At(sx*2-a.X,sy*2-a.Y); if(!RealMap.Grid.Fits(goal))continue; n++;
    int seq=0; for(int t=0;t<=hero.Basic.WindupTicks+1;t++){ var c=new List<StampedCommand>(); if(t==0){c.Add(new StampedCommand(0,new Command(0,++seq,0,Verb.AttackTarget,4,0,0)));c.Add(new StampedCommand(0,new Command(3,1,0,Verb.Move,0,goal.X,goal.Y)));}
      var td=sim.Step(c); if(td.Events.Any(e=>e.Kind==SimEventKind.Damage&&e.SourceId==1)){landed++; if(Cut(w.Heroes[0].Position,w.Heroes[3].Position)){through++; if(ex=="")ex=$"{w.Heroes[0].Position} -> {w.Heroes[3].Position}";} break;} } }
   o.Add($"WALL {hero.Basic.WindupTicks}: {n} starts in sight, victim walks to the other side of the wall: landed {landed}, through the wall {through} e.g. {ex}; skipped starts through wall {startsThrough}"); }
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
dotnet test Tests/Relay.Sim.Tests --nologo --filter "FullyQualifiedName~ZzWall" 2>&1 | grep -E "error|Passed!|Failed!|Exception|Message" -A2 | head; cat /tmp/wall.txt
rm -r Tests/Relay.Sim.Tests/Zz
f() { dotnet build Relay.slnx -v q --nologo 2>&1 | grep -E " error " | sort -u | head -3; for p in Tests/Relay.Sim.Tests Tests/Relay.Tools.Tests; do dotnet test $p --no-build --nologo 2>&1 | grep -E "^\s+Failed |^(Passed|Failed)!|Not found|Superset|Expected:|Actual:" | cut -c1-220 | head -24; done; }
echo "### BASE"; f
git fetch -q --depth 1 origin 9647dfa7b9718d0a5d15d2846d2a2cb64dcc4597
cp Tests/Relay.Tools.Tests/Duel/DuelTests.cs /tmp/dt.cs; git show 9647dfa7b9718d0a5d15d2846d2a2cb64dcc4597:Tests/Relay.Tools.Tests/Duel/DuelTests.cs > Tests/Relay.Tools.Tests/Duel/DuelTests.cs
echo "### new rule, old DuelTests"; f; cp /tmp/dt.cs Tests/Relay.Tools.Tests/Duel/DuelTests.cs
m() { cp $CS /tmp/cs; sed -i "$2" $CS; echo "### MUT $1 ($(diff /tmp/cs $CS | grep -c '^>') lines)"; f; cp /tmp/cs $CS; }
m "old rule 250" 's/HeroReleaseGraceMm = 2_000/HeroReleaseGraceMm = 250/'
m "1999" 's/HeroReleaseGraceMm = 2_000/HeroReleaseGraceMm = 1_999/'
m "2001" 's/HeroReleaseGraceMm = 2_000/HeroReleaseGraceMm = 2_001/'
m "everyone gets 2 m" 's/(target.IsHero ? HeroReleaseGraceMm : ReleaseGraceMm)/HeroReleaseGraceMm/'
m "camps too" 's/(target.IsHero ? /(target.IsHero || target.Kind == UnitKind.Camp ? /'
m "minions strike far" 's/int ReleaseGraceMm = 250/int ReleaseGraceMm = 2_000/'
m "seen only" 's/if (world.TryFind(windup.TargetId, out UnitInfo target)/if (hero.LostTargetId == EntityIds.None \&\& world.TryFind(windup.TargetId, out UnitInfo target)/'
