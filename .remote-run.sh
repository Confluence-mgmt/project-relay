cat > Tests/Relay.Client.Tests/ZTrace.cs <<'X'
using System.Reflection; using Relay.Content; using Relay.Sim;
namespace Relay.Client.Tests { public class ZTrace { [Fact] public void Z() { foreach (int clicks in new[]{24,40}) for (int more=0; more<40; more+=10) for(int later=0; later<35; later+=5) {
 var s=new SmallServer(120+more, frameMs:5, setUp: w=>w.Heroes[0].Position=new Vec2(0,0)); s.Run(1000+later); object clock=typeof(OwnHero).GetField("_clock",BindingFlags.NonPublic|BindingFlags.Instance)!.GetValue(s.Own)!; object F(string n)=>clock.GetType().GetField(n,BindingFlags.NonPublic|BindingFlags.Instance)!.GetValue(clock)!;
 for (int i=0;i<clicks;i++) { s.Client.Stop(); s.Run(150+5*(i*7%13)); if (i==8) s.RoundTripMs=40+more; }
 double lead=s.Own.Tick-s.Now*.03; s.Client.Cast(AbilitySlot.E,new Vec2(0,1)); int? cl=null; s.Run(500, ()=>cl ??= s.Small.Heroes[0].Cast?.StartTick); var ev=s.Events.First(e=>e.Kind==SimEventKind.CastStarted);
 if (cl!=ev.Tick) Console.WriteLine($"TR clicks {clicks} to {40+more} later {later}: {cl-ev.Tick} lead {lead:0.00} kappa {(40+more)/2*.03:0.00} q {((Queue<double>)F("_snapshots")).Max():0.00} fr {F("_frame"):0.00} orders {string.Join(" ",((Queue<(double,double)>)F("_orders")).Select(o=>$"[{o.Item1:0.00} {o.Item2:0.00}]"))}"); } Console.WriteLine("TR done"); } } }
X
dotnet test Tests/Relay.Client.Tests --filter "FullyQualifiedName~ZTrace" --logger "console;verbosity=detailed" 2>&1 | grep -E "TR |error" | awk '!s[$0]++' | cut -c1-560
