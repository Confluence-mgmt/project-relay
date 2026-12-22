#!/usr/bin/env bash
export PATH=/opt/dotnet:$HOME/.dotnet:$PATH
D=Tests/Relay.Sim.Tests/Zz; mkdir -p $D
cat > $D/Digest.cs <<'XEOF'
using Relay.Sim; using Relay.Sim.Tests.Loop; using Relay.Sim.Tests.World;
namespace Relay.Sim.Tests.Zz { public class ZzDigest {
 [Fact] public void Same_as_before() {
  var lines=new List<string>(); int[] all={0,1,2,3,4,5};
  for (ulong seed=1; seed<=24; seed++) for (int mode=0; mode<3; mode++) {
   var b=BraumKit.Hero; var j=JinwooKit.Practice; var defs=mode==0?new[]{j,b,j,b,j,b}:mode==1?new[]{b,b,j,j,b,b}:new[]{j,j,b,b,b,j};
   var sim=mode==2?new Simulation(seed,defs,TestField.Map):new Simulation(seed,defs);
   if(mode==2) foreach(var h in sim.World.Heroes) h.Position=new Vec2(h.Seat<3?-3000-1200*h.Seat:3000+1200*(h.Seat-3),26000);
   var hs=new StateHasher(); int ev=0,dmg=0;
   var script=CommandScript.RandomWithCasts(seed,4000,all);
   for(int t=0;t<4000;t++){ 
     var arr=mode==2?script[t].Select(s=>new StampedCommand(s.AcceptedTick,new Command(s.Command.Seat,s.Command.Sequence,s.Command.ClientTick,s.Command.Verb,s.Command.TargetId,s.Command.AimXMm,s.Command.Verb==Verb.Move&&Math.Abs(s.Command.AimXMm)<9000?s.Command.AimYMm+26000:s.Command.AimYMm))).ToList():script[t];
     var d=sim.Step(arr);
     foreach(var e in d.Events){ev++; if(e.Kind==SimEventKind.Damage)dmg++; hs.Add((int)e.Kind);hs.Add(e.CastId);hs.Add(e.SourceId);hs.Add(e.TargetId);hs.Add(e.Amount);hs.Add((int)e.Flags);}
     foreach(var r in d.CastRefusals){hs.Add(r.Seat);hs.Add((int)r.Reason);}
     foreach(var h in sim.World.Heroes){hs.Add(h.Position.X);hs.Add(h.Position.Y);hs.Add(h.MoveRemainder.X);hs.Add(h.MoveRemainder.Y);hs.Add(h.Hp);hs.Add(h.Facing.X);hs.Add(h.Facing.Y);hs.Add((int)h.Order);hs.Add(h.AttackReadyTick);hs.Add(h.DamageBuff?.BonusBp??0);hs.Add(h.Statuses.Length);hs.Add(h.Rank);
       hs.Add(h.SpeedMm());}
     foreach(var m in sim.World.Minions){hs.Add(m.Id);hs.Add(m.Place.X);hs.Add(m.Place.Y);hs.Add(m.State.Hp);}
     foreach(var p in sim.World.Projectiles){hs.Add(p.Id);hs.Add(p.HitIds.Length);}
   }
   lines.Add($"DIGEST {seed} {mode} {hs.Checksum:x16} events {ev} damage {dmg}");
  }
  System.IO.File.WriteAllLines(Environment.GetEnvironmentVariable("ZZ_OUT")!,lines);
 } }
 static class X { public static int SpeedMm(this HeroState h)=>HeroEffects.WalkingSpeed(h); } }
XEOF
cat > /tmp/Probe.cs <<'XEOF'
using Relay.Sim; using Relay.Sim.Tests.Camps; using Relay.Sim.Tests.Combat; using Relay.Sim.Tests.Heroes.Jinwoo; using Relay.Sim.Tests.Loop; using Relay.Sim.Tests.Projectiles; using Relay.Sim.Tests.Replay; using Relay.Sim.Tests.World;
namespace Relay.Sim.Tests.Zz { public class ZzProbe {
 static readonly object L=new object();
 static void Say(string s){ lock(L) System.IO.File.AppendAllText(Environment.GetEnvironmentVariable("ZZ_OUT")!,s+"\n"); }
 static readonly HeroDef Tough=new HeroDef(100_000,5_500,500,new BasicAttackDef(100,2_000,30,6,0),w:JinwooKit.Hero.W);
 static Vec2 At(int x,int y)=>new Vec2(x,y);

 [Fact] public void Gate() {
  foreach(var v in new[]{Verb.CastQ,Verb.CastR}) foreach (var (ex,ey) in new[]{(50_000,26_000),(48_000,26_000),(43_500,26_000)}) {
   var b=new UnitBattle(TestField.Map,KiteKit.Practice).Place(0,39_500,26_000).Place(3,ex,ey);
   int near=b.Minion(Team.Blue,41_000,26_000);
   b.Until(1); b.Send(0,v,x:1000).Until(80);
   Say($"GATE {v} enemy {ex}: "+string.Join(" ",b.Hits.Select(h=>h.ToString()))+$" gateHp {b.HpOf(TestField.RedUpperGate)}");
  }
  var s=new UnitBattle(TestField.Map,KiteKit.Practice).Place(0,30_000,26_000); s.Until(1);
  s.Send(0,Verb.CastE,x:1000); s.Until(2); s.Send(0,Verb.AttackTarget,TestField.RedUpperGate); s.Until(60);
  Say($"GATE basic after vault: started {string.Join(",",s.Events.Where(e=>e.Kind==SimEventKind.AttackStarted&&e.SourceId==1).Select(e=>e.Tick))} at {s.World.Heroes[0].Position} hp {s.HpOf(TestField.RedUpperGate)}");
 }

 [Fact] public void Oracle() {
  var r=new Random(5); int hitsAll=0, multi=0, bad=0, ties=0;
  for(int n=0;n<6000;n++){
   var world=new WorldState(1,Enumerable.Repeat(KiteKit.Practice,6).ToArray());
   var range=new ShootingRange(null,world); bool pierce=r.Next(2)==0, mc=r.Next(3)>0;
   int count=r.Next(1,7); for(int i=0;i<count;i++) world.SpawnMinion(UnitKind.MeleeMinion,(Team)r.Next(2),SmithLane.Upper,At(r.Next(-1000,11000),r.Next(-1200,1200)),Direction.From(At(1,0)));
   for(int s=1;s<6;s++) if(r.Next(2)==0) range.Place(s,r.Next(-1000,11000),r.Next(-1500,1500));
   if(r.Next(3)==0) world.Heroes[4].Hp=0;
   var shot=new ShotDef(0,145,1000,10000,20000,pierce,0,pierce?95:null,mc);
   range.Fire(0,default,At(1,0),shot);
   // still targets for the oracle
   var exp=new List<(double t,int id)>();
   void Try(int id,Team team,bool alive,Vec2 p,int rad){ if(!alive||team==Team.Blue)return; double R=500+rad; double x=p.X,y=p.Y; if(x*x+y*y<=R*R){exp.Add((0,id));return;} if(Math.Abs(y)>R)return; double t=x-Math.Sqrt(R*R-y*y); if(t<0||t>10000)return; exp.Add((t,id)); }
   foreach(var h in world.Heroes) Try(h.EntityId,h.Team,h.IsAlive,h.Position,500);
   if(mc) foreach(var m in world.Minions) Try(m.Id,m.Team,true,m.Place,350);
   exp=exp.OrderBy(e=>e.t).ThenBy(e=>e.id).ToList();
   for(int i=1;i<exp.Count;i++) if(exp[i].t!=0&&exp[i].t-exp[i-1].t<1) {ties++; goto next;}
   if(!pierce) exp=exp.Take(1).ToList();
   for(int i=0;i<world.Minions.Length;i++) world.Minions[i].StartPlace=world.Minions[i].Place;
   range.Finish();
   var got=range.Hits.Select((h,i)=>(h.Hit.TargetId,h.Hit.BaseDamage)).ToList();
   var want=exp.Select((e,i)=>(e.id,i==0?145:95)).ToList();
   if(!got.SequenceEqual(want)){ if(bad++<5) Say($"ORACLE bad {n} got {string.Join(" ",got)} want {string.Join(" ",want)} t {string.Join(" ",exp)}"); }
   hitsAll+=got.Count; if(got.Count>1)multi++;
   next:;
  }
  Say($"ORACLE hits {hitsAll} multi {multi} bad {bad} ties {ties}");
 }

 [Fact] public void Next_basic() {
  // W cancels in time and after
  foreach(int w in new[]{66,67,68,70}){ var m=new PracticeMatch(KiteKit.Practice,Tough,At(11_800,0)).At(0,Verb.CastE,1000).At(66,Verb.AttackTarget,target:4).At(w==66?67:w,Verb.CastW,1000).Until(80);
   Say($"NEXT W at {(w==66?67:w)}: started {string.Join(",",m.TicksOf(SimEventKind.AttackStarted))} cancelled {string.Join(",",m.TicksOf(SimEventKind.AttackCancelled))} next {m.Hero.NextBasic.HasValue} x {m.Hero.Position.X}"); }
  // target walks out during the windup
  var o=new PracticeMatch(KiteKit.Practice,Tough,At(11_800,0)).At(0,Verb.CastE,1000).At(0,Verb.AttackTarget,target:4).At(13,Verb.Move,72_000,0,seat:3).Until(40);
  Say($"NEXT walks out: started {string.Join(",",o.TicksOf(SimEventKind.AttackStarted))} losses {string.Join(" ",o.LossesOf(o.Enemy))} kiteX {o.Hero.Position.X}");
  // target dies in the windup, second one at 7.5 m
  var d=new PracticeMatch(KiteKit.Practice,Tough,At(11_800,0),At(3_800,7_500)).At(0,Verb.CastE,1000).At(0,Verb.AttackTarget,target:4).Until(15); d.Enemy.Hp=0;
  d.At(17,Verb.AttackTarget,target:5).Until(60);
  Say($"NEXT target dies: started {string.Join(",",d.TicksOf(SimEventKind.AttackStarted))} cancelled {string.Join(",",d.TicksOf(SimEventKind.AttackCancelled))} next {d.Hero.NextBasic.HasValue}");
  // kite dies and comes back in full match: buffs?
  var world=new WorldState(1,Enumerable.Repeat(KiteKit.Practice,6).ToArray());
  var sim=new Simulation(world,TestField.Map); foreach(var x in CommandScript.Silence(30)) sim.Step(x);
  var def=world.Heroes[0]; def.SpeedBuff=new SpeedBuff(2500,99_999); def.NextBasic=new NextBasicBuff(1000,99_999); def.DamageBuff=new DamageBuff(1000,99_999);
  var kill=new TickData(world,OpenTerrain.Instance); def.Hp=1; def.Position=At(0,0); world.FireFollowingShot(4,Team.Red,777,1,100,22000,At(500,0));
  int t0=0; for(int i=0;i<2000&&!(t0>0&&def.IsAlive);i++){ sim.Step(Array.Empty<StampedCommand>()); if(!def.IsAlive&&t0==0)t0=world.Tick; }
  Say($"RESPAWN dead {t0} back {world.Tick} hp {def.Hp} speed {def.SpeedBuff.HasValue} next {def.NextBasic.HasValue} damage {def.DamageBuff.HasValue}");
 }

 [Fact] public void Clones_go_on() {
  int[] all={0,1,2,3,4,5}; var team=new[]{KiteKit.Practice,BraumKit.Hero,JinwooKit.Practice}; int bad=0,n=0;
  for(ulong seed=1;seed<=6;seed++){ var script=CommandScript.RandomWithCasts(seed,3000,all);
   var sim=new Simulation(seed,team.Concat(team).Select(h=>new HeroDef(50_000,h.SpeedMmPerSec,h.RadiusMm,h.Basic,h.Q,h.W,h.E,h.R)).ToArray());
   for(int t=0;t<2900;t++){ sim.Step(script[t]); if(t%23!=0) continue; n++; var c=new Simulation(sim.World.Clone()); var before=TestWorlds.Checksum(sim.World);
     var c2=new Simulation(sim.World.Clone()); for(int k=1;k<=40;k++){c.Step(script[t+k]);c2.Step(script[t+k]); if(TestWorlds.Checksum(c.World)!=TestWorlds.Checksum(c2.World)) {bad++;break;}}
     if(TestWorlds.Checksum(sim.World)!=before) bad+=1000; } }
  Say($"CLONE tried {n} bad {bad}"); }

 [Fact] public void Hostile() {
  int[] all={0,1,2,3,4,5}; var team=new[]{KiteKit.Practice,BraumKit.Hero,JinwooKit.Practice};
  var rec=new ReplayRecorder(new Simulation(3,team.Concat(team).ToArray()),"r"); foreach(var a in CommandScript.RandomWithCasts(3,900,all)) rec.Step(a);
  var orig=rec.ToReplay().ToBytes(); var random=new Random(9); int ok=0,no=0,defs=Math.Min(orig.Length-13,900); var stops=new HashSet<string>();
  for(int round=0;round<6000;round++){ var f=(byte[])orig.Clone(); for(int i=1+random.Next(3);i>0;i--) f[5+random.Next(defs)]=(byte)random.Next(256);
   var hs=new StateHasher(); foreach(var e in f.SkipLast(8).Chunk(8)) hs.Add(BitConverter.ToUInt64(e.Concat(new byte[8]).ToArray())); BitConverter.GetBytes(hs.Checksum).CopyTo(f,f.Length-8);
   if(MatchReplay.TryRead(f,out var rp,out _)!=ReplayReadStatus.Ok){no++;continue;} ok++; if(rp!.FinalTick>1000)continue;
   Assert.Equal(f.Length,rp.ToBytes().Length+0*f.Length+(f.Length-rp.ToBytes().Length)); if(round%8==0) ReplayVerifier.Verify(rp,rp.RulesVersion); }
  Say($"HOSTILE ok {ok} refused {no}");
  int M=int.MaxValue; var wild=new HeroDef(M,M/2,500,new BasicAttackDef(M,M,30,6,M),
    q:new AbilityDef(180,12,shot:new ShotDef(6,M,1000,M,M,true,0,M,true,StrikeDef.MostCampBp)),w:new AbilityDef(330,0,guard:new GuardDef(M,180,haste:new HasteDef(10_000,M))),e:new AbilityDef(300,1,nextBasic:new NextBasicDef(M,M)));
  var rr=new ReplayRecorder(new Simulation(3,Enumerable.Repeat(wild,6).ToArray()),"r"); string end="ran"; try{ foreach(var a in CommandScript.RandomWithCasts(3,900,all)) rr.Step(a);}catch(Exception e){end=e.GetType().Name+" "+e.Message;}
  Say("WILD "+end);
  wild=new HeroDef(100_000,5500,500,new BasicAttackDef(10,M,30,6,0),
    q:new AbilityDef(180,12,shot:new ShotDef(6,M,1000,M,M,true,0,M,true,StrikeDef.MostCampBp)),w:new AbilityDef(330,0,guard:new GuardDef(M,180,haste:new HasteDef(10_000,M))),e:new AbilityDef(300,1,nextBasic:new NextBasicDef(M,M)));
  var s2=new Simulation(3,Enumerable.Repeat(wild,6).ToArray()); int att=0; end="ran"; try{ foreach(var a in CommandScript.RandomWithCasts(3,900,all)) att+=s2.Step(a).Events.Count(e=>e.Kind==SimEventKind.AttackStarted);}catch(Exception e){end=e.GetType().Name+" "+e.Message;}
  Say($"WILD2 {end} attacks {att}");
 }

 [Fact] public void Full_map_mirrored() {
  var team=new[]{KiteKit.Practice,BraumKit.Hero,KiteKit.Practice}; int bad=0,minion=0,camp=0,hero=0,struc=0; string first="";
  foreach(int spot in new[]{0,1}) for(ulong seed=1;seed<=5;seed++){ var r=new Random((int)seed); var sim=new Simulation(seed,team.Concat(team).ToArray(),TestField.Map); var w=sim.World;
   Vec2 c=spot==0?At(-12_000,26_000):At(-24_000,13_000);
   for(int s=0;s<3;s++){ w.Heroes[s].Position=At(c.X-3000-1200*s,c.Y);w.Heroes[s+3].Position=At(-(c.X-3000-1200*s),c.Y);} int seq=0;
   for(int t=0;t<6000;t++){ var cmd=new List<StampedCommand>();
    for(int s=0;s<3;s++) if(r.Next(12)==0){ seq++; int k=r.Next(10); Verb v=k<5?(Verb)((int)Verb.CastQ+r.Next(4)):k<7?Verb.AttackTarget:Verb.Move; int x,y,tg=0,tr=0;
      if(v==Verb.Move){x=c.X+r.Next(-4000,14000);y=c.Y+r.Next(-2500,2500);} else {x=r.Next(-3000,6000);y=r.Next(-3000,3000);} 
      if(v==Verb.AttackTarget){ if(r.Next(2)==0){int q=r.Next(3);tg=4+q;tr=1+q;} else {tg=TestField.WestFang;tr=TestField.EastFang;} x=y=0; }
      cmd.Add(new StampedCommand(t,new Command(s,seq,t,v,tg,x,y))); cmd.Add(new StampedCommand(t,new Command(s+3,seq,t,v,tr,-x,y))); }
    var d=sim.Step(cmd); foreach(var e in d.Events) if(e.Kind==SimEventKind.Damage&&EntityIds.IsHero(e.SourceId)){ if(EntityIds.IsMinion(e.TargetId))minion++; else if(EntityIds.IsCamp(e.TargetId))camp++; else if(EntityIds.IsStructure(e.TargetId))struc++; else hero++; }
    for(int s=0;s<3;s++){var a=w.Heroes[s];var b=w.Heroes[s+3]; if(a.Position.X!=-b.Position.X||a.Position.Y!=b.Position.Y||a.Hp!=b.Hp||a.SpeedBuff!=null!=(b.SpeedBuff!=null)||a.NextBasic.HasValue!=b.NextBasic.HasValue){bad++; if(first=="")first=$"spot {spot} seed {seed} tick {t} seat {s}: {a.Position} {a.Hp} vs {b.Position} {b.Hp} events {string.Join(" ",d.Events.Select(e=>(e.Kind,e.SourceId,e.TargetId,e.Amount).ToString()))}"; goto stop;} } }
   stop:; }
  Say($"MIRROR bad {bad} minionHits {minion} campHits {camp} heroHits {hero} structure {struc} {first}"); }

 [Fact] public void Camp_measure() {
  foreach(int camp in new[]{CampMatch.Fang,CampMatch.Shell,CampMatch.Ember}) foreach(string how in new[]{"kite-stand","kite-circle","kite-edge","jinwoo-stand"}) foreach(bool q in new[]{true}) try {
   bool jin=how[0]=='j'; var m=new CampMatch(jin?JinwooKit.Hero:KiteKit.Hero){ComparesEvents=true}; Vec2 home=m.Of(camp).State.Home; int side=camp==CampMatch.Shell?1:1; int gap=jin?1900:how=="kite-edge"?7100:6900;
   int px=home.X+(camp==CampMatch.Shell?gap:gap); try{m.Place(1,px,home.Y);}catch{px=home.X-gap;m.Place(1,px,home.Y);}
   m.Until(301); int start=301, maxHp=m[1].Hp; int spawns=0;
   while(m.Tick<301+30*60&&m.Of(camp).State.IsHere){ var h=m[1]; var st=m.Of(camp);
     bool ready=m.Tick+1>=h.AttackReadyTick; 
     if(q&&h.Abilities[0].Charges>0&&h.Windup==null&&h.Cast==null&&Ranges.InRange(h.Position,st.Place,jin?2300:7000)&&!(how=="kite-edge"&&m.Tick==301)) { m.Order(1,Verb.CastQ,x:st.Place.X-h.Position.X,y:st.Place.Y-h.Position.Y); }
     else if(ready||h.Windup!=null||jin||how=="kite-stand"){ if(h.Order!=OrderKind.Attack) m.Attack(1,camp);} 
     else if(how=="kite-circle"){ double a=Math.Atan2(h.Position.Y-home.Y,h.Position.X-home.X)+0.5; m.Walk(1,home.X+(int)(6800*Math.Cos(a)),home.Y+(int)(6800*Math.Sin(a))); }
     else m.Walk(1,px,home.Y);
     m.Step(); }
   int lost=m.Events.Where(e=>e.TargetId==2&&e.Kind==SimEventKind.Damage).Sum(e=>e.Amount); int dealt=m.Events.Where(e=>e.TargetId==camp&&e.Kind==SimEventKind.Damage).Sum(e=>e.Amount);
   Say($"CAMP {camp} {how}: dead {!m.Of(camp).State.IsHere} after {(m.Tick-start)/30.0:0.0}s, damage taken {lost}, dealt {dealt}, gave up {m.Told(camp).Count(x=>x.Kind==MatchEventKind.CampGaveUp)}");
  } catch(Exception e){ Say($"CAMP {camp} {how} failed {e.Message.Split('\n')[0]}"); } }
} }
XEOF
cp /tmp/Probe.cs $D/Probe.cs
export ZZ_OUT=/tmp/new.txt; rm -f $ZZ_OUT
dotnet build Tests/Relay.Sim.Tests -v q --nologo 2>&1 | grep -E "error|Warn|Elapsed" | sort -u | head -30
dotnet test Tests/Relay.Sim.Tests --no-build --nologo --filter "FullyQualifiedName~ZzDigest" 2>&1 | tail -15
export ZZ_OUT=/tmp/probe.txt
dotnet test Tests/Relay.Sim.Tests --no-build --nologo --filter "FullyQualifiedName~ZzProbe" 2>&1 | tail -40
cat /tmp/probe.txt
git fetch -q --depth 1 origin c6dc60b7 2>/dev/null || git fetch -q --depth 1 origin c6dc60b5d3fa89316f94c9f7cbc3b1f4a7af3234 || echo fetch failed
git worktree add -f /tmp/old c6dc60b5d3fa89316f94c9f7cbc3b1f4a7af3234 >/dev/null 2>&1; mkdir -p /tmp/old/$D; cp $D/Digest.cs /tmp/old/$D/
cd /tmp/old && export ZZ_OUT=/tmp/old.txt && dotnet test Tests/Relay.Sim.Tests --nologo --filter "FullyQualifiedName~ZzDigest" 2>&1 | tail -15
wc -l /tmp/old.txt /tmp/new.txt; diff /tmp/old.txt /tmp/new.txt && echo DIGESTS EQUAL; head -6 /tmp/new.txt
