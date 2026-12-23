cat > Tests/Relay.Client.Tests/ZTrace.cs <<'X'
using Relay.Content; using Relay.Sim;
namespace Relay.Client.Tests { public class ZTrace { [Fact] public void Z() { string l=""; foreach (var (a,b) in new[]{(40,120),(120,40),(60,90)}) foreach (int after in new[]{5,9,13,18}) { int n=0, ok=0; for (int more=0; more<40; more+=5) for(int later=0; later<35; later+=5) {
 var s=new SmallServer(a+more, setUp: w=>w.Heroes[0].Position=new Vec2(0,0)); s.Run(1000+later);
 for (int i=0;i<12+after;i++) { s.Client.Stop(); s.Run(150+5*(i*7%13)); if (i==11) s.RoundTripMs=b+more; }
 s.Client.Cast(AbilitySlot.E,new Vec2(0,1)); int? cl=null; s.Run(500, ()=>cl ??= s.Small.Heroes[0].Cast?.StartTick); var ev=s.Events.First(e=>e.Kind==SimEventKind.CastStarted); n++; if (cl==ev.Tick) ok++; } l+=$" {a}-{b} after {after}: {100*ok/n}%"; } Console.WriteLine("TR"+l); } } }
X
cat > Tests/Relay.Tools.Tests/ZBand.cs <<'X'
using Relay.Tools.Matrix;
namespace Relay.Tools.Tests { public class ZBand { [Fact] public void Z() { var r = PingReport.Play(250, 1, longerMs: Array.Empty<int>(), tricks: Array.Empty<LagSwitch>(), bandMs: new[] { 80, 140 }); foreach (var b in r.Bands) Console.WriteLine("TR BAND " + b); } } }
X
T() { echo "== $1"; for p in Client:ZTrace Tools:ZBand; do dotnet test Tests/Relay.${p%%:*}.Tests --filter "FullyQualifiedName~${p##*:}" --logger "console;verbosity=detailed" 2>&1 | grep -E "TR |error" | awk '!s[$0]++' | cut -c1-330; done; git checkout -q Game; }
git add -A; git -c user.name=x -c user.email=x@x commit -qm x
K=Game/Packages/com.relay.client/Runtime/Client/LeadClock.cs; O=Game/Packages/com.relay.client/Runtime/Client/OwnHero.cs
T final
sed -i 's/                _isRoundTripKnown = false;$//' $K; T join-for-ever
sed -i 's/_orders.Count > FewestOrders \&\& Answered()/_orders.Count > 99 \&\& Answered()/' $K; T old-for-ever
sed -i 's|int skipped = _orders.Count / AnswersForOneWrong;|int skipped = 0;|' $K; T no-skip
sed -i 's/StartOf(order, earlier.Tick, snapshot) + 1 ?? snapshot.Tick/snapshot.Tick/' $O; T no-start-tick
