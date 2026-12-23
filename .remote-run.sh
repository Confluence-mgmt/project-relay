echo NEW
cat > Tests/Relay.Client.Tests/ZTrace.cs <<'X'
using Relay.Content; using Relay.Sim;
namespace Relay.Client.Tests { public class ZTrace { [Fact] public void Z() {
 foreach (int frame in new[]{5,15,30}) foreach (string how in new[]{"first","walked2","walked5","walking","windup"}) { var hist=new SortedDictionary<int,int>(); string where="";
  for (int rtt=10; rtt<=140; rtt+=10) { int bad=0; for (int off=0; off<40; off+=3) {
   var s=new SmallServer(rtt, frameMs: frame, setUp: w=>{ w.Heroes[0].Position=new Vec2(-3000,0); w.Heroes[3].Position=how=="windup"?new Vec2(-1100,0):new Vec2(40000,0);});
   s.Run(1000+off*5); if (how=="walked5") for(int m=0;m<5;m++){ s.Client.Move(new Vec2(-3000,300*(m%2)));s.Run(250+17*m);}  if (how is "walked2" or "walking") { s.Client.Move(new Vec2(-3000,300)); s.Run(400); s.Client.Move(new Vec2(-3000,30000)); s.Run(700); if (how=="walked2") { s.Client.Stop(); s.Run(400);} } if (how=="windup") { s.Client.Attack(4); s.RunUntil(()=>s.Own.Windup.HasValue,500); s.Run(60); }
   int e0=s.Events.Count; s.Client.Cast(AbilitySlot.E,new Vec2(0,1)); int? cl=null; s.Run(500, ()=>{ if (cl==null && s.Small.Heroes[0].Cast is ActiveCast c) cl=c.StartTick; }); var ev=s.Events.Skip(e0).First(e=>e.Kind==SimEventKind.CastStarted); int d=cl is int q ? q-ev.Tick : 99; hist[d]=hist.GetValueOrDefault(d)+1; if (d!=0) bad++; } if (bad>0) where+=$" {rtt}ms:{bad}/14"; }
  Console.WriteLine($"TR frame {frame} {how}: "+string.Join(", ",hist.Select(h=>$"{h.Key}:{h.Value}"))+" |"+where); } } } }
X
dotnet test Tests/Relay.Client.Tests --filter "FullyQualifiedName~ZTrace" --logger "console;verbosity=detailed" 2>&1 | grep -E "TR |error|Failed" | awk '!s[$0]++' | cut -c1-300
rm Tests/Relay.Client.Tests/ZTrace.cs; dotnet test Tests/Relay.Client.Tests 2>&1 | grep -E 'error|^  Failed|Assert|Expected|Actual|cs:line|^(Passed|Failed)!' | head -40
