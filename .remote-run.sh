export DOTNET_NOLOGO=1; r(){ grep -E "error|^  Failed|Passed!|Failed!" | sort -u | cut -c1-230 | head -12; }
cat > Tests/Relay.Client.Tests/ZzPred.cs <<'C'
using Relay.Sim; namespace Relay.Client.Tests { public class ZzPred {
 static void L(string s)=>System.IO.File.AppendAllText("/tmp/pred.txt",s+"\n");
 static string Sum(SmallServer s)=>$"{s.Corrections.Count} corrections, largest {(s.Corrections.Count==0?0:s.Corrections.Max(c=>c.SizeMm))} mm, hops {s.Corrections.Count(c=>c.IsHop)}, all {s.Corrections.Sum(c=>c.SizeMm)}";
 [Fact] public void Trail(){ foreach(int rt in new[]{0,30,80,140}) foreach(var up in new[]{UpgradeId.TwinArrow,UpgradeId.BloodTrail}){
   var s=new SmallServer(rt,KiteKit.Practice,setUp:w=>{ foreach(var h in w.Heroes)h.Position=new Vec2(-30000+300*h.Seat,20000); w.Heroes[0].Position=new Vec2(0,0); w.Heroes[3].Position=new Vec2(9500,0); w.Heroes[0].Take(new HeroSpec(SpecId.Hunter,up),0);});
   s.Run(1000); int gap=0; s.Client.Move(new Vec2(9000,0)); s.Run(1200,()=>{gap=Math.Max(gap,(int)(s.Own.Position-s.Me.Position).Length);}); L($"trail {up} {rt} ms: {Sum(s)}, walked {s.Me.Position.X}"); 
   s.Client.Move(new Vec2(-3000,0)); s.Run(400); s.Client.Move(new Vec2(9000,0)); s.Run(400); L($"   and turning: {Sum(s)}"); } }
 [Fact] public void Taunt(){ foreach(int rt in new[]{0,30,80,140}){ var s=new SmallServer(rt,BraumKit.Practice,setUp:w=>{ foreach(var h in w.Heroes)h.Position=new Vec2(-30000+300*h.Seat,20000); w.Heroes[0].Position=new Vec2(0,0); w.Heroes[3].Position=new Vec2(3300,0); w.Heroes[3].Take(new HeroSpec(SpecId.Vanguard),0);});
   s.Run(1000); s.Client.Move(new Vec2(-9000,2000)); s.Order(3,Verb.CastW,0,new Vec2(-1,0)); s.Run(700); s.Client.Move(new Vec2(-9000,0)); s.Run(1500); L($"taunted {rt} ms: {Sum(s)}, taunt seen {s.Events.Count(e=>e.Kind==SimEventKind.StatusApplied&&e.Amount==(int)StatusKind.Taunt)}"); } }
 [Fact] public void Others(){ foreach(int rt in new[]{30,80,140}) foreach(var (kit,spec,slot) in new[]{(KiteKit.Practice,SpecId.Hunter,AbilitySlot.E),(KiteKit.Practice,SpecId.Longbow,AbilitySlot.E),(KiteKit.Practice,SpecId.Longbow,AbilitySlot.Q),(BraumKit.Practice,SpecId.Warrior,AbilitySlot.W),(BraumKit.Practice,SpecId.Vanguard,AbilitySlot.W),(JinwooKit.Practice,SpecId.KillingBlow,AbilitySlot.Q),(JinwooKit.Practice,SpecId.IronBody,AbilitySlot.Q)}){
   var s=new SmallServer(rt,kit,setUp:w=>{ foreach(var h in w.Heroes)h.Position=new Vec2(-30000+300*h.Seat,20000); w.Heroes[0].Position=new Vec2(0,0); w.Heroes[3].Position=new Vec2(5000,0); w.Heroes[0].Take(new HeroSpec(spec),0);});
   s.Run(1000); s.Client.Move(new Vec2(9000,3000)); s.Run(300); s.Client.Cast(slot,new Vec2(1,1)); s.Run(100); s.Client.Move(new Vec2(-3000,3000)); s.Run(2500); L($"{spec} {slot} {rt} ms: {Sum(s)}"); } }
 // the spec begins while he walks and shoots
 [Fact] public void Change(){ foreach(int rt in new[]{30,80,140}) foreach(var spec in new[]{SpecId.Longbow,SpecId.Hunter}){ var s=new SmallServer(rt,KiteKit.Practice,setUp:w=>{ foreach(var h in w.Heroes)h.Position=new Vec2(-30000+300*h.Seat,20000); w.Heroes[0].Position=new Vec2(0,0); w.Heroes[3].Position=new Vec2(9500,0);}); s.Run(1000); s.Client.Attack(4); s.Run(300); s.World.Heroes[0].Take(new HeroSpec(spec),s.World.Tick); s.Run(2500); L($"{spec} begins while chasing {rt} ms: {Sum(s)}"); } }
}}
C
cat > Tests/Relay.Sim.Tests/Specs/ZzSpec.cs <<'C'
using Relay.Sim; using Relay.Sim.Tests.World; namespace Relay.Sim.Tests.Specs { public class ZzSpec {
 static void L(string s)=>System.IO.File.AppendAllText("/tmp/spec.txt",s+"\n");
 [Fact] public void P(){
  { var m=new SpecMatch(red:BraumKit.Practice).Put(1,0).Put(4,-2000).Take(4,SpecId.Vanguard).Send(4,Verb.CastW,x:1).Until(5).Send(1,Verb.CastW,x:-1).Until(11); bool g=m[1].Guard.HasValue; m.Until(16); L($"he holds his block when the shout comes: guard before {g}, after {m[1].Guard.HasValue}, cast {m[1].Cast.HasValue}, taunted {m[1].Has(StatusKind.Taunt)}"); }
  { var m=new SpecMatch(BraumKit.Practice).Put(1,0).Put(4,3000).Take(1,SpecId.Vanguard).Send(4,Verb.Move,x:20000).Send(1,Verb.CastW,x:1).Until(60); L($"after the taunt, no new order: {m[4].Order} target {m[4].OrderTargetId}, x {m[4].Position.X}, still taunted {m[4].Has(StatusKind.Taunt)}"); }
  { // help by a taunt only
    var m=new SpecMatch(BraumKit.Practice).Put(1,0).Put(2,-500,0).Put(4,3000).Take(1,SpecId.Vanguard).Send(1,Verb.CastW,x:1).Until(14); m.Hit(20,2,4,100000).Until(22); L("takedown parts after a taunt only: "+string.Join(" ",m.Ticks.SelectMany(t=>t.Takedowns).Select(t=>t.HeroId))+" events by 1 on 4: "+m.Damage(1,4).Length); }
  { // hunter: a slower buff that lasts longer
    var m=new SpecMatch(KiteKit.Practice).Put(1,0).Put(4,9000).Take(1,SpecId.Hunter,UpgradeId.BloodTrail); m[1].SpeedBuff=new SpeedBuff(1500,100); m.Send(1,Verb.Move,x:20000).Until(5).Send(1,Verb.Move,x:-20000).Until(10); L($"a weaker, longer haste after the trail: {(m[1].SpeedBuff is SpeedBuff b?b.BonusBp+" until "+b.EndTick:"gone")}"); }
  { var m=new SpecMatch(BraumKit.Practice).Put(1,0).Put(4,1500).Take(1,SpecId.Warrior).Send(1,Verb.CastW,x:1); int[] d={1,2,3,7,50,99,100}; for(int i=0;i<d.Length;i++)m.Hit(4+i,4,1,d[i]); m.Until(20); L("behind the Warrior's shield 1st of "+string.Join(",",d)+" -> "+string.Join(",",m.Damage(4,1).Select(x=>x.Amount))+" expected rest "+string.Join(",",d.Skip(1).Select(x=>m.On(1,x)))); }
  { // Shieldsplitter: rage, sting, count
    var m=new SpecMatch(BraumKit.Practice,BraumKit.Practice).Put(1,0).Put(4,2000).Take(1,SpecId.Warrior,UpgradeId.Shieldsplitter).Take(4,SpecId.Warrior).Send(4,Verb.CastW,x:-1).Until(3).Send(1,Verb.CastQ,x:1).Until(12); L($"through a guard: rage {m[1].Memory.RageStacks(12)} and {m[4].Memory.RageStacks(12)}, blocked event {m.Events.First(e=>e.Kind==SimEventKind.Blocked).Amount}, damage {string.Join(",",m.Damage(1,4))}"); }
  { // two seats kill each other with the heal
    var m=new SpecMatch(BraumKit.Practice).Put(1,0).Put(4,2000).Take(1,SpecId.Warrior); for(int i=0;i<10;i++)m.Hit(1+i,1,4,1); m.Until(12); m[1].Hp=50; int t=12+6; m.Send(1,Verb.CastQ,x:1).Hit(t,4,1,1000).Until(t+2); L($"Sweep heals and a killing blow on one tick: alive {m[1].IsAlive} hp {m[1].Hp}"); }
 }}}
C
cat > Tests/Relay.Server.Tests/ZzSecret.cs <<'C'
using Relay.Protocol; using Relay.Sim; namespace Relay.Server.Tests { public class ZzSecret {
 [Fact] public void Bytes(){ (string[] B,string[] A) Play(int spec,int up){ var rig=ScriptedUnits.Rig(new ScriptedUnits(),players:6); var c=Enumerable.Range(0,6).Select(s=>rig.Seated(s,acknowledges:s!=1)).ToList(); void U(int t){while(rig.Host.World.Tick<t)rig.Run(5);} 
   U(3600+30); c[4].Order(1,spec==0?Verb.Stop:Verb.Choose,spec); if(spec==0)c[4].Order(2,Verb.Stop,0); U(4040); int n=c.Take(3).Sum(x=>x.Packets.Count()); var before=c.Take(3).SelectMany(x=>x.Packets).Select(Convert.ToHexString).ToArray(); U(4060); var after=c.Take(3).SelectMany(x=>x.Packets).Select(Convert.ToHexString).ToArray(); return (before,after);} 
  var a=Play(1,0); var b=Play(2,0); var z=Play(0,0);
  System.IO.File.WriteAllText("/tmp/secret.txt",$"packets {a.B.Length}; left and right same before 2:15: {a.B.SequenceEqual(b.B)}, chosen and not the same: {b.B.SequenceEqual(z.B)}, after 2:15 left and right same: {a.A.SequenceEqual(b.A)}\n"); } } }
C
dotnet test Tests/Relay.Client.Tests --filter "FullyQualifiedName~ZzPred" 2>&1 | r; cat /tmp/pred.txt
dotnet test Tests/Relay.Sim.Tests --filter "FullyQualifiedName~ZzSpec" 2>&1 | r; cat /tmp/spec.txt
dotnet test Tests/Relay.Server.Tests --filter "FullyQualifiedName~ZzSecret" 2>&1 | r; cat /tmp/secret.txt
