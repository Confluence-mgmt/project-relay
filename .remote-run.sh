echo NEW
cat > Tests/Relay.Client.Tests/ZTrace.cs <<'X'
using Relay.Content; using Relay.Sim;
namespace Relay.Client.Tests { public class ZTrace {
 static double Now(SmallServer s) => s.Own.Tick;
 [Fact] public void Z() {
  foreach (int rtt in new[]{0,10,20,30,40,50,60,70,80,90,100,110,120,130,140,200}) foreach (var slot in new[]{AbilitySlot.E}) for (int moves=0; moves<=6; moves+=2) {
   var hist=new SortedDictionary<int,int>(); var size=new SortedDictionary<int,int>(); string first="";
   for (int off=0; off<40; off++) {
    var s=new SmallServer(rtt, setUp: w=>{ w.Heroes[0].Position=new Vec2(-3000,0); });
    s.Run(1000); for(int m=0;m<moves;m++){ s.Client.Move(new Vec2(-3000+ (m%2)*300,0)); s.Run(170+13*m);} s.Run(700+off*5);
    int c0=s.Corrections.Count; int e0=s.Events.Count; s.Client.Cast(slot,new Vec2(1,0)); int given=s.Small.Tick; double nowAt=Now(s);
    int? cl=null; double sent=0; string tr="";
    for(int i=0;i<120;i++){ double b=Now(s); int wb=s.World.Tick; s.Run(5); if (cl==null && s.Small.Heroes[0].Cast is ActiveCast c) { cl=c.StartTick; sent=Now(s);} if (moves==0&&off==0&&slot==AbilitySlot.E&&i<60) tr+=$" t{i*5+5}: client now {Now(s):0.00} small {s.Small.Tick} x{s.Small.Heroes[0].Position.X} | server {s.World.Tick} x{s.Me.Position.X} cast {s.Me.Cast?.StartTick}\n"; }
    var ev=s.Events.Skip(e0).FirstOrDefault(e=>e.Kind==SimEventKind.CastStarted); int d=cl is int q ? q-ev.Tick : 99; hist[d]=hist.GetValueOrDefault(d)+1; foreach(var c in s.Corrections.Skip(c0)) size[c.SizeMm]=size.GetValueOrDefault(c.SizeMm)+1; if(off==0) first=$"given {given} at {nowAt:0.00}\n"+tr; }
   Console.WriteLine($"TR rtt {rtt} {slot} moves {moves}: client minus server: "+string.Join(", ",hist.Select(h=>$"{h.Key}:{h.Value}"))+" | corrections "+string.Join(", ",size.Select(h=>$"{h.Key}mm x{h.Value}"))); if(rtt==80&&moves==0&&slot==AbilitySlot.E&&Environment.GetEnvironmentVariable("TRACE")!=null) Console.WriteLine("TR "+first.Replace("\n","\nTR "));
  } } } }
X
dotnet test Tests/Relay.Client.Tests --filter "FullyQualifiedName~ZTrace" --logger "console;verbosity=detailed" 2>&1 | grep -E "TR |error|Failed" | sort -u | cut -c1-260
cat > Tests/Relay.Tools.Tests/ZBand.cs <<'X'
using Relay.Tools.Matrix;
namespace Relay.Tools.Tests { public class ZBand { [Fact] public void Z() { foreach (ulong seed in new ulong[]{1}) { var r = PingReport.Play(250, seed, longerMs: Array.Empty<int>(), tricks: Array.Empty<LagSwitch>(), bandMs: new[] { 30, 80, 140 }); foreach (var b in r.Bands) Console.WriteLine("TR BAND "+seed+" " + b); } } } }
X
B() { dotnet test Tests/Relay.Tools.Tests --filter "FullyQualifiedName~ZBand" --logger "console;verbosity=detailed" 2>&1 | grep -E "TR |error" | cut -c1-260; }
B
