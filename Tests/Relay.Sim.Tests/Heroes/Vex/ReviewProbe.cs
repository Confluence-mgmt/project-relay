using Relay.Sim; using Relay.Sim.Tests.World; using Xunit.Abstractions;
namespace Relay.Sim.Tests.Heroes.Vex { public class ReviewProbe { readonly ITestOutputHelper _o; public ReviewProbe(ITestOutputHelper o)=>_o=o;
 static HeroDef[] Defs(HeroDef foe)=>new[]{VexKit.Practice,VexKit.Practice,VexKit.Practice,foe,foe,foe};
 static WorldState W(HeroDef foe,Vec2 p){var w=new WorldState(1,Defs(foe));for(int i=0;i<6;i++)w.Heroes[i].Position=new Vec2(-30_000+i*2_000,30_000);w.Heroes[0].Position=default;w.Heroes[3].Position=p;w.Heroes[0].Mark=new HeroMark(4,1,99_999);return w;}
 [Fact] public void Strip() {
  // E, then R at once. The foe stands 4 m away or walks some way all the time, and from D ticks after the press of R he takes the best way out.
  foreach(var (name,foe) in new[]{("jinwoo",JinwooKit.Practice),("braum",BraumKit.Practice),("kite",KiteKit.Practice)}) foreach(string b4 in new[]{"stands","chases him","stands in the middle"})
   { var line=new System.Text.StringBuilder(); for(int d=6;d<=17;d++){ int most=0; 
      for(int k=0;k<16;k++){ var w=W(foe,b4=="stands in the middle"?new Vec2(2_000,0):new Vec2(4_000,0)); var s=new Simulation(w); int seq=0; int start=-1; bool hit=false;
        if(b4=="stands in the middle") w.Heroes[0].Trail=new LeapTrail(4,default,new Vec2(4_000,0),default,9_999);
        for(int t=0;t<60;t++){ var o=new List<StampedCommand>(); void C(int seat,Verb v,Vec2 a)=>o.Add(new StampedCommand(w.Tick,new Command(seat,++seq,0,v,0,a.X,a.Y)));
         if(b4!="stands in the middle"&&t==0)C(0,Verb.CastE,new Vec2(1,0)); if(b4=="stands in the middle"?t==0:t==8){C(0,Verb.CastR,new Vec2(1,0));start=t;}
         if(t==0&&b4=="chases him")C(3,Verb.Move,new Vec2(-20_000,0));
         if(start>=0&&t==start+d)C(3,Verb.Move,w.Heroes[3].Position+Direction.From(new Vec2((int)(1000*Math.Cos(k*Math.PI/8)),(int)(1000*Math.Sin(k*Math.PI/8)))).Offset(9_000));
         foreach(var e in s.Step(o).Events) if(e.Kind==SimEventKind.Damage&&e.TargetId==4&&t>=start+17&&start>=0) hit=true; }
        if(!hit)most++; }
      line.Append($" {d}:{most}"); } _o.WriteLine($"STRIP {name} {b4}, ways out of 16 by the tick of his order:{line}"); } }
 [Fact] public void Leap() {
  foreach(var (name,foe) in new[]{("jinwoo",JinwooKit.Practice),("braum",BraumKit.Practice),("kite",KiteKit.Practice)}) foreach(int dist in new[]{1_200,2_500,4_000,6_000}){ var line="";
   for(int d=0;d<=7;d++){ var w=W(foe,new Vec2(dist,0)); var s=new Simulation(w); bool hit=false; for(int t=0;t<20;t++){var o=new List<StampedCommand>(); if(t==0)o.Add(new StampedCommand(0,new Command(0,1,0,Verb.CastE,0,1,0))); if(t==d)o.Add(new StampedCommand(t,new Command(3,1,0,Verb.CastE,0,1000,0))); hit|=s.Step(o).Events.Any(e=>e.Kind==SimEventKind.Damage&&e.TargetId==4);} line+=hit?" hit":" OUT"; }
   var run=W(foe,new Vec2(dist,0)); var r=new Simulation(run); bool walked=false; for(int t=0;t<20;t++){var o=new List<StampedCommand>(); if(t==0){o.Add(new StampedCommand(0,new Command(0,1,0,Verb.CastE,0,1,0)));o.Add(new StampedCommand(0,new Command(3,1,0,Verb.Move,0,40_000,0)));} walked|=r.Step(o).Events.Any(e=>e.Kind==SimEventKind.Damage&&e.TargetId==4);}
   _o.WriteLine($"LEAP {name} from {dist}: his E on tick 0..7:{line}; walking away: {(walked?"hit":"OUT")}"); }
  // braum's basic against a Vex who runs, every distance
  foreach(var (n,h) in new[]{("vex",VexKit.Practice),("jinwoo",JinwooKit.Practice),("kite",KiteKit.Practice)}){ var line=""; for(int x=1_000;x<=2_200;x+=50){ var w=new WorldState(1,new[]{BraumKit.Practice,h,h,h,h,h}); for(int i=0;i<6;i++)w.Heroes[i].Position=new Vec2(-30_000+i*2_000,30_000); w.Heroes[0].Position=default;w.Heroes[3].Position=new Vec2(x,0); var s=new Simulation(w); bool hit=false; for(int t=0;t<14;t++){var o=new List<StampedCommand>(); if(t==0){o.Add(new StampedCommand(0,new Command(0,1,0,Verb.AttackTarget,4,0,0)));o.Add(new StampedCommand(0,new Command(3,1,0,Verb.Move,0,40_000,0)));} hit|=s.Step(o).Events.Any(e=>e.Kind==SimEventKind.Damage&&e.TargetId==4);} line+=hit?"x":"-"; } _o.WriteLine($"BASH on {n} who runs, 1.00 to 2.20 m by 5 cm: {line}"); } }
 [Fact] public void Bash() {
  foreach(var (n,h) in new[]{("vex",VexKit.Practice),("jinwoo",JinwooKit.Practice),("kite",KiteKit.Practice)}) foreach(int lag in new[]{0,3}) { var bands=new int[6];var all=new int[6]; int most=0;
   for(int x=1_000;x<2_200;x+=7){ var w=new WorldState(1,new[]{BraumKit.Practice,h,h,h,h,h}); for(int i=0;i<6;i++)w.Heroes[i].Position=new Vec2(-30_000+i*2_000,30_000); w.Heroes[0].Position=default;w.Heroes[3].Position=new Vec2(x-lag*h.SpeedMmPerSec/30,0); if(w.Heroes[3].Position.X<990&&lag>0)continue; var s=new Simulation(w); bool hit=false; for(int t=0;t<18;t++){var o=new List<StampedCommand>(); if(t==0)o.Add(new StampedCommand(0,new Command(3,1,0,Verb.Move,0,40_000,0))); if(t==lag)o.Add(new StampedCommand(t,new Command(0,1,0,Verb.AttackTarget,4,0,0))); var r=s.Step(o); hit|=r.Events.Any(e=>e.Kind==SimEventKind.Damage&&e.TargetId==4); if(r.Events.Any(e=>e.Kind==SimEventKind.Miss))most=Math.Max(most,(int)(w.Heroes[3].Position-w.Heroes[0].Position).Length);} int b=(x-1_000)/200; all[b]++; if(!hit)bands[b]++; }
   _o.WriteLine($"BASH2 {n}, he has run {lag} ticks before: misses by 20 cm from 1.0 m: {string.Join(" ",bands.Select((b,i)=>$"{b}/{all[i]}"))}, furthest miss {most} mm"); } }
 [Fact] public void Fog() {
  // He runs into brush in the middle of the leap. What the player of Vex is told of him must stand still.
  var brush=new SightMap(Array.Empty<MapRect>(),new[]{new MapRect(new Vec2(3_000,-2_000),new Vec2(9_000,2_000))});
  var w=W(JinwooKit.Practice,new Vec2(2_700,0)); w.Heroes[0].Position=new Vec2(-2_000,0);foreach(int i in new[]{1,2,4,5})w.Heroes[i].Position=new Vec2(-28_000+i*2_000,-12_000);
  var tick=new List<string>(); var s=new Simulation(w,new StageSet(),new MatchMap(brush,new[]{new NavGrid(new Vec2(-30_000,-15_000),240,120,Enumerable.Repeat(true,240*120).ToArray(),500)}));
  for(int t=0;t<9;t++){var o=new List<StampedCommand>(); if(t==0){o.Add(new StampedCommand(0,new Command(0,1,0,Verb.CastE,0,1,0)));o.Add(new StampedCommand(0,new Command(3,1,0,Verb.CastE,0,1000,0)));} s.Step(o); tick.Add($"{t}: he {w.Heroes[3].Position.X} goal {w.Heroes[0].Trail?.Goal.X}");}
  _o.WriteLine("FOG "+string.Join(" | ",tick)); }
}}
