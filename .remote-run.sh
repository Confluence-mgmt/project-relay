cat > Tests/Relay.Sim.Tests/Combat/RevSim.cs <<"EOFX"
using Relay.Sim; using Relay.Sim.Tests.World; using Xunit.Abstractions;
namespace Relay.Sim.Tests.Combat { public class RevSim { readonly ITestOutputHelper o; public RevSim(ITestOutputHelper x)=>o=x;
 // Orders of every kind, buying and selling at any moment (shop forced open), levels: no released basic follows another sooner than the fastest rate seen in between allows.
 [Fact] public void Never_faster() { int pairs=0, chains=0; double worst=9; for (int seed=1; seed<=400; seed++) { var r=new Random(seed); var hero = seed%2==0 ? KiteKit.Hero : JinwooKit.Hero;
   var w=new WorldState((ulong)seed, Enumerable.Repeat(hero,6).ToArray()); w.Tick=100; var a=new Arena(w); var h=a.Hero; h.Position=default; a.Enemy.Position=new Vec2(1000,0);
   while (h.Level < 1 + seed%9) h.Gain(100);
   var rel=new List<(int Start,int H)>(); AttackWindup? was=null; bool mode=seed%3!=0;
   for (int t=0;t<3000;t++) { a.Enemy.Hp=a.Enemy.MaxHp;
     int k=r.Next(mode?60:9);
     if (k==0) Arena.OrderStop(h); else if (k==1) Arena.OrderMove(h,new Vec2(r.Next(500),0)); else if (k<6||h.Order!=OrderKind.Attack) Arena.OrderAttack(h,a.Enemy.EntityId);
     if (r.Next(40)==0) { h.Trade(b=>b.Buy(ItemId.QuickSoles,100000,true)); } else if (r.Next(40)==0) h.Trade(b=>b.Sell(ItemTable.BootsSlot,true)); else if (r.Next(50)==0) h.Trade(b=>b.Buy(ItemId.QuickString,100000,true));
     was=h.Windup; a.Step();
     if (was.HasValue && !h.Windup.HasValue && h.AttackReadyTick>was.Value.StartTick) { rel.Add((was.Value.StartTick,h.BasicHundredths)); } }
   for (int i=0;i<rel.Count;i++) { long sum=0; for (int j=i+1;j<Math.Min(rel.Count,i+40);j++) { sum+=rel[j-1].H; pairs++; int took=(rel[j].Start-rel[i].Start)*100; Assert.True(took > sum-100, $"seed {seed} {i}-{j}: {took} for {sum}"); worst=Math.Min(worst,(double)took/sum);} chains++; } }
  o.WriteLine($"REV never faster: {pairs} spans, fastest {worst:0.000} of what the sheet allows (one tick rounding)"); }
 // copy in the middle of everything and replays the same
 [Fact] public void Copy_goes_on_the_same() { int same=0; for (int seed=1; seed<=20; seed++) { var w=new WorldState((ulong)seed, Enumerable.Repeat(KiteKit.Hero,6).ToArray()); w.Heroes[0].Position=default; w.Heroes[3].Position=new Vec2(3000,0); while (w.Heroes[0].Level<5) w.Heroes[0].Gain(100);
   w.Heroes[0].Trade(b=>b.Buy(ItemId.QuickSoles,100000,true)); w.Heroes[0].Order=OrderKind.Attack; w.Heroes[0].OrderTargetId=4; var idle=new IdleStages(); StageSet S()=>new(){Lanes=idle,Camps=idle,Economy=idle,Ending=idle};
   var a=new Simulation(w,S()); for (int i=0;i<200+seed;i++){ w.Heroes[3].Hp=w.Heroes[3].MaxHp; a.Step(Array.Empty<StampedCommand>()); } var c=w.Clone(); var b=new Simulation(c,S()); Assert.NotEqual(0, w.Heroes[0].Pace.LeftHundredths|w.Heroes[0].AttackReadyTick);
   for (int i=0;i<200;i++){ foreach (var z in new[]{w,c}) z.Heroes[3].Hp=z.Heroes[3].MaxHp; a.Step(Array.Empty<StampedCommand>()); b.Step(Array.Empty<StampedCommand>()); var x=new StateHasher(); var y=new StateHasher(); w.WriteTo(x); c.WriteTo(y); Assert.Equal(x.Checksum,y.Checksum);} same++; } o.WriteLine($"REV copies {same}"); } } }
EOFX
cat > Tests/Relay.Client.Tests/RevPred.cs <<"EOFX"
using System.Reflection; using Relay.Protocol; using Relay.Sim; using Xunit.Abstractions;
namespace Relay.Client.Tests { public class RevPred { readonly ITestOutputHelper o; public RevPred(ITestOutputHelper x)=>o=x;
 static HeroDef With(HeroDef kit, params StatBonus[] b) { const BindingFlags f=BindingFlags.NonPublic|BindingFlags.Instance; var st=(HeroStats)typeof(object).GetMethod("MemberwiseClone",f)!.Invoke(kit.Stats,null)!; var more=new[]{new StatStack(new StatSource(true,b))};
  typeof(HeroStats).GetField("_sheets",f)!.SetValue(st,Enumerable.Range(1,StatTable.MostLevel).Select(l=>l==1?null:new StatSheet(st,l,more)).ToArray()); return new HeroDef(kit.MaxHp,kit.SpeedMmPerSec,kit.RadiusMm,kit.Basic,kit.Q,kit.W,kit.E,kit.R,st); }
 [Fact] public void Long_fights() { foreach (bool kite in new[]{false,true}) foreach (int bp in new[]{0,3450,9000,30000}) foreach (int rtt in new[]{30,140,300,500,700}) {
   var s=new SmallServer(rtt, hero: With(kite?KiteKit.Hero:JinwooKit.Hero, new StatBonus(StatKind.AttackSpeed,bp)), setUp: w=>{ w.Heroes[0].Position=new Vec2(0,0); w.Heroes[3].Position=new Vec2(1_900,0); while(w.Heroes[0].Level<4) w.Heroes[0].Gain(100);});
   s.Run(2000); s.Client.Attack(4); var mine=new Dictionary<int,int>(); var all=new List<int>(); var theirs=new SortedSet<int>(); int? last=null; long at=0; var seen=new List<(int Start,long At)>();
   int worstReady=0, wrong=0, cmp=0; var ready=new Dictionary<int,int>(); var truth=new Dictionary<int,int>();
   s.Run(60_000, ()=>{ s.World.Heroes[3].Hp=s.World.Heroes[3].MaxHp; if (s.Own.Windup is OwnWindup x && x.StartTick!=last){ last=x.StartTick; all.Add(x.StartTick);} if (s.Me.Windup is AttackWindup y) theirs.Add(y.StartTick);
     ready[s.Small.Tick]=s.Small.Heroes[0].Windup?.StartTick ?? -1; if(!truth.ContainsKey(s.World.Tick)) truth[s.World.Tick]=s.Me.Windup?.StartTick ?? -1; });
   foreach (var (t,v) in ready) if (truth.TryGetValue(t,out int q) && v>=0 && q>=0) { cmp++; if (v!=q) { wrong++; worstReady=Math.Max(worstReady,Math.Abs(v-q)); } }
   int[] off(IEnumerable<int> z)=>z.Select(m=>theirs.Min(t=>Math.Abs(t-m))).ToArray(); var early=off(all.Take(all.Count/3)); var late=off(all.Skip(all.Count*2/3).Where(m=>m<=theirs.Max));
   o.WriteLine($"REV {(kite?"kite":"jinwoo")} +{bp} rtt {rtt}: server {theirs.Count} drawn {all.Count}, off first third {early.Average():0.00}/{early.Max()}, last third {(late.Length==0?-1:late.Average()):0.00}/{(late.Length==0?-1:late.Max())}, small world wrong {wrong}/{cmp} by at most {worstReady}, corrections {s.Corrections.Count}"); } }
 // A foe walks in front of him, in boots or not.
 [Fact] public void Chase() { foreach (int boots in new[]{0,400}) foreach (int buff in new[]{0,1500,2000,2500}) foreach (int rtt in new[]{80,140}) {
   var s=new SmallServer(rtt, hero: With(JinwooKit.Hero), setUp: w=>{ w.Heroes[0].Position=new Vec2(-20_000,0); w.Heroes[3].Position=new Vec2(-14_000,0); while(w.Heroes[0].Level<2) w.Heroes[0].Gain(100);
     if (boots>0) w.Heroes[3].Trade(b=>b.Buy(ItemId.IronSoles,100000,true)); });
   s.Run(1500); s.Client.Attack(4); s.Order(3,Verb.Move,0,new Vec2(-14_000,9_000)); for (int i=0;i<16;i++){ if (buff>0) s.World.Heroes[3].SpeedBuff=(SpeedBuff)Activator.CreateInstance(typeof(SpeedBuff), new object[]{buff, s.World.Tick+60})!; s.Run(250); }
   s.Run(300); o.WriteLine($"REV chase boots {boots} buff {buff} rtt {rtt}: speed {HeroEffects.WalkingSpeed(s.World.Heroes[3])}, corrections {s.Corrections.Count}, largest {s.Corrections.Select(c=>c.SizeMm).DefaultIfEmpty().Max()}"); } }
}}
EOFX
for p in Sim Client; do dotnet test Tests/Relay.$p.Tests -c Release --nologo --filter "FullyQualifiedName~Rev" --logger "console;verbosity=detailed" 2>&1 | grep -E "error|REV|  Failed|Assert|seed|Exception" | sort -u | cut -c1-330; done
