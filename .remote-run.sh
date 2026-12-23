cat > Tests/Relay.Client.Tests/ZTrace.cs <<'X'
using Relay.Content; using Relay.Sim;
namespace Relay.Client.Tests { public class ZTrace { [Fact] public void Z() {
 foreach (int frame in new[]{15,25,33}) foreach (int known in new[]{0,5,10}) foreach (string how in new[]{"standing","walking","windup"}) { int n=0, ok=0, early=0;
  for (int rtt=20; rtt<=140; rtt+=10) for (int off=0; off<35; off+=5) {
   var s=new SmallServer(rtt, frameMs: frame, setUp: w=>{ w.Heroes[0].Position=new Vec2(0,0); w.Heroes[3].Position=how=="windup"?new Vec2(1900,0):new Vec2(40000,0);});
   s.Run(1000+off); var r=new Random(rtt*100+off+known); for(int k=0;k<known;k++) { s.Client.Stop(); s.Run(150+5*r.Next(30)); }
   if (how=="walking") { s.Client.Move(new Vec2(0,-30000)); s.RunUntil(()=>s.Own.Position.Y<-300,400); } if (how=="windup") { s.Client.Attack(4); s.RunUntil(()=>s.Own.Windup.HasValue,400); }
   int e0=s.Events.Count; s.Client.Cast(AbilitySlot.E,new Vec2(0,1)); int? cl=null; s.Run(500, ()=>cl ??= s.Small.Heroes[0].Cast?.StartTick); var ev=s.Events.Skip(e0).First(e=>e.Kind==SimEventKind.CastStarted); n++; if (cl==ev.Tick) ok++; else if (cl<ev.Tick) early++; }
  Console.WriteLine($"TR frame {frame} known {known} {how}: {100.0*ok/n:0}% early {early} late {n-ok-early}"); } } } }
X
T() { dotnet test Tests/Relay.Client.Tests --filter "FullyQualifiedName~ZTrace" --logger "console;verbosity=detailed" 2>&1 | grep -E "TR |error" | awk '!s[$0]++' | cut -c1-200; }
T
sed -i 's|ArrivalOf(quickest) - 0.5 + _frame / 2|ArrivalOf(quickest) - 0.5|' Game/Packages/com.relay.client/Runtime/Client/LeadClock.cs; echo "== not in the aim"; T
sed -i 's| - 0.75 \* _frame||' Game/Packages/com.relay.client/Runtime/Client/LeadClock.cs; echo "== nowhere"; T; git diff --stat -- Game/Packages/com.relay.client/Runtime/Client/LeadClock.cs
