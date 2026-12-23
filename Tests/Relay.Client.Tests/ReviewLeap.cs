using Relay.Sim; using Xunit.Abstractions;
namespace Relay.Client.Tests { public class ReviewLeap { readonly ITestOutputHelper _o; public ReviewLeap(ITestOutputHelper o)=>_o=o;
 [Fact] public void Hard() {
  foreach (int ping in new[]{30,80,140}) foreach (string what in new[]{"turns","dashes","hidden","edge","afterimage","foe stuns"}) {
   int snaps=0,most=0,n=0,refused=0,hits=0,backMost=0;
   for(int v=0;v<24;v++){
    var s=new SmallServer(ping,VexKit.Practice,setUp:w=>{w.Heroes[0].Position=default;w.Heroes[3].Position=new Vec2(0,what=="edge"?5_500:4_000);w.Heroes[0].Mark=new HeroMark(4,500,10_000);w.Heroes[1].Position=new Vec2(-20_000,-9_000);w.Heroes[1].Hp=900;w.Heroes[4].Position=new Vec2(20_000,20_000);w.Heroes[5].Position=new Vec2(20_000,-20_000);w.Heroes[2].Position=new Vec2(-20_000,20_000);});
    s.RunUntil(()=>s.World.Tick>=30,5_000);
    if(what=="edge"){s.Order(3,Verb.Move,0,new Vec2(0,20_000));}
    else if(what=="turns") s.Order(3,Verb.Move,0,new Vec2(20_000,4_000));
    s.Run((what=="edge"?0:300)+v*7);
    int at=s.World.Tick; s.Client.Cast(AbilitySlot.E,new Vec2(1,0));
    bool did=false; int far=0; Vec2 start=s.Own.Position;
    s.Run(1_500,()=>{ int started=s.Events.Where(e=>e.Kind==SimEventKind.CastStarted&&e.SourceId==1&&e.Amount==2).Select(e=>e.Tick).DefaultIfEmpty(-1).First();
      if(started>=0&&!did&&s.World.Tick>=started+1+v%6){did=true; if(what=="turns")s.Order(3,Verb.Move,0,new Vec2(-20_000,4_000)); if(what=="dashes"){s.World.Heroes[3].Mark=new HeroMark(2,1,9999);s.World.Heroes[1].Position=new Vec2(v%2==0?0:5_500,v%2==0?9_500:4_000);s.Order(3,Verb.CastE,0,new Vec2(1,0));} if(what=="hidden")s.Hidden.Add(4); if(what=="foe stuns")s.Me.Statuses=new[]{new Status(StatusKind.Stun,4,0,20)}; if(what=="afterimage"){s.Client.Cast(AbilitySlot.R,new Vec2(1,0));s.Client.Move(new Vec2(9_000,9_000));} }
      int d=(int)(s.Own.Position-start).Length; far=Math.Max(far,d); backMost=Math.Max(backMost,far-d); });
    snaps+=s.Own.Snaps; n+=s.Corrections.Count; most=Math.Max(most,s.Corrections.Select(c=>(int)c.SizeMm).DefaultIfEmpty(0).Max());
    if(!s.Events.Any(e=>e.Kind==SimEventKind.CastStarted&&e.SourceId==1&&e.Amount==2)) refused++; hits+=s.Events.Count(e=>e.Kind==SimEventKind.Damage&&e.SourceId==1);
    if(what!="afterimage")Assert.Equal(s.Me.Position,s.Own.Position);
   }
   _o.WriteLine($"PRED {ping} ms {what}: of 24, snaps {snaps}, corrections {n}, largest {most} mm, furthest back {backMost} mm, refused {refused}, hits {hits}");
  } } } }
