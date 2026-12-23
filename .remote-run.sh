echo NEW
cat > Tests/Relay.Client.Tests/ZTrace.cs <<'X'
using Relay.Content; using Relay.Sim;
namespace Relay.Client.Tests { public class ZTrace { [Fact] public void Z() {
 foreach (int frame in new[]{5,15}) foreach (string how in new[]{"k3 standing","k3 walking","k3 windup","k5 standing","k5 walking","k5 windup"}) { var hist=new SortedDictionary<int,int>(); string where="";
  for (int rtt=20; rtt<=140; rtt+=10) { int bad=0; for (int off=0; off<40; off+=3) {
   var s=new SmallServer(rtt, frameMs: frame, setUp: w=>{ w.Heroes[0].Position=new Vec2(-3000,0); w.Heroes[3].Position=how.EndsWith("windup")?new Vec2(-1100,0):new Vec2(40000,0);});
   s.Run(1000+off*5); foreach (int p in how[1]=='3'?new[]{210,230,250}:new[]{210,230,250,170,190}) { s.Client.Stop(); s.Run(p); }
   if (how.EndsWith("walking")) { s.Client.Move(new Vec2(-3000,-30000)); s.RunUntil(()=>s.Own.Position.Y<-300,400); } if (how.EndsWith("windup")) { s.Client.Attack(4); s.RunUntil(()=>s.Own.Windup.HasValue,400); }
   int e0=s.Events.Count; s.Client.Cast(AbilitySlot.E,new Vec2(0,1)); int? cl=null; s.Run(500, ()=>{ if (cl==null && s.Small.Heroes[0].Cast is ActiveCast c) cl=c.StartTick; }); var ev=s.Events.Skip(e0).First(e=>e.Kind==SimEventKind.CastStarted); int d=cl is int q ? q-ev.Tick : 99; hist[d]=hist.GetValueOrDefault(d)+1; if (d!=0) bad++; } if (bad>0) where+=$" {rtt}ms:{bad}/14"; }
  Console.WriteLine($"TR frame {frame} {how}: "+string.Join(", ",hist.Select(h=>$"{h.Key}:{h.Value}"))+" |"+where); } } } }
X
dotnet test Tests/Relay.Client.Tests --filter "FullyQualifiedName~ZTrace" --logger "console;verbosity=detailed" 2>&1 | grep -E "TR |error|Failed" | awk '!s[$0]++' | cut -c1-300

echo SKIP8; sed -i 's|_orders.Count / 5|_orders.Count / 8|' Game/Packages/com.relay.client/Runtime/Client/LeadClock.cs
dotnet test Tests/Relay.Client.Tests --filter "FullyQualifiedName~ZTrace" --logger "console;verbosity=detailed" 2>&1 | grep -E "TR |error|Failed" | awk '!s[$0]++' | cut -c1-300
