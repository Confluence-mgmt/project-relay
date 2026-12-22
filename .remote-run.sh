#!/usr/bin/env bash
export PATH="$HOME/.dotnet:/opt/dotnet:$PATH" DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1
mkdir -p Tools/Probe
cat > Tools/Probe/Probe.cs <<'EOPROBE'
using System; using System.Collections.Generic; using System.Diagnostics; using System.IO; using System.Linq; using System.Threading; using System.Threading.Tasks;
using Relay.Sim; using Relay.Tools.Matrix;
static class P {
  // ---- my own runner: nothing from the matrix
  class Run { public List<(int t,string who,SimEventKind k,int amt)> Ev=new(); public List<(int t,string who,CastRefusalReason r)> Ref=new(); public List<(Vec2 a,Vec2 b)> Pos=new(); public int HpA,HpB; }
  static Run Go(HeroDef a, HeroDef b, int dist, (int t,int side,Verb v,bool away)[] keys, int ticks, int hpPct=100) {
    var w=new WorldState(7,new[]{a,a,a,b,b,b}); var s=new Simulation(w);
    foreach(int i in new[]{1,2,4,5}) w.Heroes[i].Hp=0;
    var A=w.Heroes[0]; var B=w.Heroes[3]; A.Position=default; B.Position=new Vec2(dist,0);
    Direction.TryFrom(new Vec2(1,0),out var east); A.Facing=east; B.Facing=-east;
    if(hpPct!=100){A.Hp=A.MaxHp*hpPct/100;B.Hp=B.MaxHp*hpPct/100;}
    var r=new Run(); int seq=0; bool[] stop=new bool[2]; bool[] basic={keys.Any(k=>k.side==0&&k.v==Verb.AttackTarget),keys.Any(k=>k.side==1&&k.v==Verb.AttackTarget)};
    for(int t=0;t<ticks;t++){
      var cmds=new List<StampedCommand>();
      foreach(var k in keys) if(k.t==t){ var me=k.side==0?A:B; var foe=k.side==0?B:A; Vec2 aim=foe.Position-me.Position; if(k.away) aim=-aim;
        cmds.Add(new StampedCommand(w.Tick,new Command(me.Seat,++seq,0,k.v,k.v==Verb.AttackTarget?foe.EntityId:EntityIds.None,k.v==Verb.AttackTarget?0:aim.X,k.v==Verb.AttackTarget?0:aim.Y))); }
      for(int sd=0;sd<2;sd++) if(stop[sd]){ var me=sd==0?A:B; cmds.Add(new StampedCommand(w.Tick,new Command(me.Seat,++seq,0,Verb.Stop,EntityIds.None,0,0))); stop[sd]=false; }
      var d=s.Step(cmds);
      foreach(var e in d.Events) r.Ev.Add((t,e.SourceId==A.EntityId?"A":"B",e.Kind,e.Amount));
      foreach(var e in d.CastRefusals) r.Ref.Add((t,e.Seat==A.Seat?"A":"B",e.Reason));
      for(int sd=0;sd<2;sd++) if(basic[sd]){ string n=sd==0?"A":"B"; bool landed=d.Events.Any(e=>(e.SourceId==(sd==0?A:B).EntityId)&&(e.Kind==SimEventKind.Damage||e.Kind==SimEventKind.Blocked||e.Kind==SimEventKind.Miss)); var me=sd==0?A:B; if(landed && !me.Windup.HasValue){stop[sd]=true;basic[sd]=false;} }
      r.Pos.Add((A.Position,B.Position)); }
    r.HpA=A.Hp;r.HpB=B.Hp; return r; }
  static readonly HeroDef J=JinwooKit.Practice,B=BraumKit.Hero;
  static void Show(string name, Run r, int until=70){ Console.WriteLine("## "+name); foreach(var e in r.Ev.Where(e=>e.t<=until)) Console.WriteLine($"   t{e.t} {e.who} {e.k} {(e.k==SimEventKind.StatusApplied?((StatusKind)e.amt).ToString():e.amt.ToString())}"); foreach(var x in r.Ref) Console.WriteLine($"   REFUSED t{x.t} {x.who} {x.r}"); Console.WriteLine($"   end A {r.Pos[^1].a} hp{r.HpA}  B {r.Pos[^1].b} hp{r.HpB}"); }
  // first tick on which a press starts a cast on that very tick
  static int FirstCast(HeroDef a,HeroDef b,int dist,(int,int,Verb,bool)[] keys,int side,Verb v,int from){ for(int t=from;t<from+80;t++){ var r=Go(a,b,dist,keys.Append((t,side,v,false)).ToArray(),t+2); if(r.Ev.Any(e=>e.t==t&&e.who==(side==0?"A":"B")&&(e.k==SimEventKind.CastStarted)&& e.amt==(int)v-(int)Verb.CastQ)) return t; } return -1; }
  static Verb V(Press p)=>p.Slot is AbilitySlot s?Verb.CastQ+(int)s:Verb.AttackTarget;
  static HeroDef H(HeroDef h,BasicAttackDef basic=null,AbilityDef q=null,AbilityDef w=null,AbilityDef e=null,AbilityDef r=null,int speed=0,int hp=0)=>new HeroDef(hp==0?h.MaxHp:hp,speed==0?h.SpeedMmPerSec:speed,h.RadiusMm,basic??h.Basic,q??h.Q,w??h.W,e??h.E,r??h.R);
  static StrikeDef S(int t,int c,int ev,int dmg,int rg,int ang,HitStatus? st=null,int camp=10000)=>new StrikeDef(t,c,ev,dmg,rg,ang,st,camp);
  static AbilityDef JQ(int first=5,int every=9,int dmg=55,int range=2800,int ang=40,int fin=48,int fd=200,int fr=3200,int fa=40,int ctl=57,int cd=210,int walk=10000)=>new AbilityDef(cd,ctl,strikes:S(first,4,every,dmg,range,ang,null,3600),finisher:S(fin,1,0,fd,fr,fa,null,3600),walkingBp:walk);
  static AbilityDef JW(int win=6,int ang=60,int step=75,int bonus=1000,int max=4000,int buff=210)=>new AbilityDef(300,0,guard:new GuardDef(win,ang,step,bonus,max,buff));
  static AbilityDef JE(int dist=4500,int ticks=7,int ctl=7,int ch=2,int btw=9)=>new AbilityDef(240,ctl,charges:ch,ticksBetweenCasts:btw,dash:new DashDef(0,ticks,dist));
  static AbilityDef JR(int rel=27,int dmg=300,int width=2500,int spd=18000,int ex=1500,int ctl=45,int slide=2000,int range=15000)=>new AbilityDef(1650,ctl,dash:new DashDef(6,18,slide),shot:new ShotDef(rel,dmg,width,range,spd,false,ex));
  static AbilityDef BQ(int t=6,int dmg=155,int range=3200,int ang=55,int slow=2500,int ticks=36,int ctl=12)=>new AbilityDef(180,ctl,strikes:S(t,1,0,dmg,range,ang,new HitStatus(StatusKind.Slow,slow,ticks),14000));
  static AbilityDef BW(int win=6,int ang=60,int brace=24,int taken=6500,int walk=5000,int ctl=30)=>new AbilityDef(300,ctl,walkingBp:walk,guard:new GuardDef(win,ang,brace:new BraceDef(brace,taken)));
  static AbilityDef BE(int stun=15,int dmg=100,int dist=4000,int ctl=14)=>new AbilityDef(360,ctl,dash:new DashDef(0,9,dist,new DashHitDef(dmg,new HitStatus(StatusKind.Stun,0,stun))));
  static MatrixHero[] R(HeroDef j,HeroDef b)=>new[]{new MatrixHero("jinwoo",j),new MatrixHero("braum",b)};
  static string Page(MatrixHero[] h,IReadOnlyList<PairResult> ps)=>MatrixPage.Write(h,ps,new List<Verdict>());

  static void Main(string[] args){
    string mode=args[0];
    if(mode=="fp"){ // files for a comparison after a change of the source
      Directory.CreateDirectory(args[1]); File.WriteAllLines(args[1]+"/small.txt",Known.Lines(Pairs.PlayAll(Roster.All,false))); var wh=Pairs.PlayAll(Roster.All,true); File.WriteAllLines(args[1]+"/whole.txt",Known.Lines(wh)); File.WriteAllText(args[1]+"/page.md",Page(Roster.All.ToArray(),wh)); return; }
    if(mode=="scenes") Scenes(); if(mode=="defs") Defs(); if(mode=="plants") Plants(); if(mode=="time") Time(); if(mode=="misses") Misses();
  }
  static void Scenes(){
    Verb q=Verb.CastQ,w=Verb.CastW,e=Verb.CastE,r=Verb.CastR,bs=Verb.AttackTarget;
    Show("J basic / B basic 1.8m",Go(J,B,1800,new[]{(0,0,bs,false),(0,1,bs,false)},60));
    Show("J Q / B Q at 3, 1.8m",Go(J,B,1800,new[]{(0,0,q,false),(3,1,q,false)},80));
    Show("B Shoulder touching, J idle",Go(J,B,1000,new[]{(0,1,e,false)},40));
    Show("J E through B, 1.0m",Go(J,B,1000,new[]{(0,0,e,false)},30));
    Show("J E / B W, 1.0m",Go(J,B,1000,new[]{(0,0,e,false),(0,1,w,false)},40));
    Show("J basic / B W at 1, then J Q at 7",Go(J,B,1800,new[]{(0,0,bs,false),(1,1,w,false),(7,0,q,false)},80));
    Show("J basic / B W at 1, then J R at 7",Go(J,B,1800,new[]{(0,0,bs,false),(1,1,w,false),(7,0,r,false)},80));
    Show("B Q / J W at 3, then J basic at 15",Go(J,B,1800,new[]{(0,1,q,false),(3,0,w,false),(15,0,bs,false)},60));
    Show("B E 5m / J W at 5",Go(J,B,5000,new[]{(0,1,e,false),(5,0,w,false)},60));
    Show("J R / B E at 23, 5m",Go(J,B,5000,new[]{(0,0,r,false),(23,1,e,false)},80));
    Show("J R / J R 1 later, 7.5m, 35%",Go(J,J,7500,new[]{(0,0,r,false),(1,1,r,false)},80,35));
    Show("J R touching: slide",Go(J,B,1000,new[]{(0,0,r,false)},80));
    foreach(int t in new[]{10,11,12,13,14,15,16}) { var x=Go(J,B,1000,new[]{(0,1,e,false),(t,0,w,false)},30); Console.WriteLine($"stun from tick 0, W on {t}: started on {string.Join(",",x.Ev.Where(v=>v.who=="A"&&v.k==SimEventKind.CastStarted).Select(v=>v.t))} refused {string.Join(",",x.Ref.Select(v=>v.t+":"+v.r))}"); }
    foreach(int t in new[]{52,53,54,56,57}) { var x=Go(J,B,5000,new[]{(0,0,q,false),(t,0,w,false)},70); Console.WriteLine($"own recovery of Q, W on {t}: started on {string.Join(",",x.Ev.Where(v=>v.k==SimEventKind.CastStarted&&v.amt==1).Select(v=>v.t))} refused {string.Join(",",x.Ref.Select(v=>v.t+":"+v.r))}"); }
    Console.WriteLine("== frame advantage, by pressing until it starts");
    (string,HeroDef,HeroDef,int,(int,int,Verb,bool)[],Verb,Verb,int)[] fa={
      ("J Q #5 on B 1.8 (page -8)",J,B,1800,new[]{(0,0,q,false)},w,w,49),("J R on B 1.0 (page -17 near)",J,B,1000,new[]{(0,0,r,false)},w,w,28),("J R on B 15m (page 0 far)",J,B,15000,new[]{(0,0,r,false)},w,w,28),
      ("B Q on J 1.8 (page -5) A=J",J,B,1800,new[]{(0,1,q,false)},w,w,7),("B E on J 1.0 (page J behind by 1)",J,B,1000,new[]{(0,1,e,false)},w,q,1),("B E on J 5.0 (page 9)",J,B,5000,new[]{(0,1,e,false)},w,q,9),
      ("J basic blocked by B W at 1 (page +24..29)",J,B,1800,new[]{(0,0,bs,false),(1,1,w,false)},q,q,7),("J basic blocked by B W at 6",J,B,1800,new[]{(0,0,bs,false),(6,1,w,false)},q,q,7),
      ("B E blocked by J W 1.0 same tick (page -13)",J,B,1000,new[]{(0,1,e,false),(0,0,w,false)},q,q,1),("B E 5.0 blocked by J W at 5 (page -5)",J,B,5000,new[]{(0,1,e,false),(5,0,w,false)},q,q,9)};
    foreach(var f in fa){ int fA=FirstCast(f.Item2,f.Item3,f.Item4,f.Item5,0,f.Item6,f.Item8), fB=FirstCast(f.Item2,f.Item3,f.Item4,f.Item5,1,f.Item7,f.Item8); Console.WriteLine($"{f.Item1}: A free {fA}, B free {fB}, A ahead {fB-fA}"); }
    Console.WriteLine("== all pairs, every offset, 5 distances: my runner against theirs");
    int n=0,bad=0; foreach(var p in Pairs.List(Roster.All)){ var (f,l)=Pairs.Offsets(p); foreach(int d in new[]{1000,1650,2000,3100,4700}) for(int o=f;o<=l;o++){
      var x=Exchange.Play(p.A,p.PressA,p.B,p.PressB,new Scene(d),o); var y=Go(p.A.Def,p.B.Def,d,new[]{(Math.Max(0,-o),0,V(p.PressA),p.PressA.Away),(Math.Max(0,o),1,V(p.PressB),p.PressB.Away)},Math.Abs(o)+91); n++;
      string Sum(Func<string,SimEventKind,int> g)=>string.Join(",",new[]{"A","B"}.SelectMany(who=>new[]{SimEventKind.Damage,SimEventKind.Blocked,SimEventKind.CastCancelled}.Select(k=>g(who,k))));
      string mine=Sum((who,k)=>y.Ev.Where(v=>v.who==who&&v.k==k).Sum(v=>v.amt+1)), theirs=Sum((who,k)=>x.Moments.Where(v=>v.By==(who=="A"?0:1)&&v.Kind==k).Sum(v=>v.Amount+1));
      if(mine!=theirs){ if(bad++<8) Console.WriteLine($"DIFF {p.Name} {d} {o}: mine {mine} theirs {theirs}"); } } }
    Console.WriteLine($"compared {n}, different {bad}");
    // walks beside
    var one=Exchange.Play(Roster.All[0],Press.Of(J).First(p=>p.Name=="E"),Roster.All[1],null,new Scene(1000,AimOff:1),0); Console.WriteLine($"J E one degree beside: J ends {one.LastPlace(0)} B {one.LastPlace(1)} dashed {one.DashedMm[0]}");
  }
  static void Defs(){
    var baseH=R(J,B); var s0=Known.Lines(Pairs.PlayAll(baseH,false)); var wp=Pairs.PlayAll(baseH,true); var w0=wp.Select(p=>p.Fingerprint).ToArray(); string p0=Page(baseH,wp);
    Console.WriteLine("known.txt equal here: "+(Known.Changes(File.ReadAllLines(Path.Combine(Known.Root(),Known.Path)),s0).Count==0)+"; page equal here: "+File.ReadAllText(Path.Combine(Known.Root(),Known.PagePath)).Contains(p0.Split("### Every flagged pair")[0].TrimEnd()));
    void T(string name,HeroDef j,HeroDef b){ var h=R(j,b); var s=Known.Changes(s0,Known.Lines(Pairs.PlayAll(h,false))).Count; var wps=Pairs.PlayAll(h,true); int w=wps.Zip(w0).Count(x=>x.First.Fingerprint!=x.Second); Console.WriteLine($"{(s==0?"SMALL MISSES":"small sees  ")} {s,3} | {(w==0?"WHOLE MISSES":"whole sees  ")} {w,3} | page {(Page(h,wps)==p0?"SAME":"differs")} | {name}"); }
    T("J W guard angle 60 -> 20",H(J,w:JW(ang:20)),B); T("J W guard angle 60 -> 59",H(J,w:JW(ang:59)),B); T("J W guard angle 60 -> 180 (blocks from behind)",H(J,w:JW(ang:180)),B); T("B W guard angle 60 -> 20",J,H(B,w:BW(ang:20)));
    T("J W window 6 -> 5",H(J,w:JW(win:5)),B); T("J W bonus per step 1000 -> 3000, max 9000",H(J,w:JW(bonus:3000,max:9000)),B); T("J W buff 210 -> 30 ticks",H(J,w:JW(buff:30)),B);
    T("J Q cone 40 -> 10",H(J,q:JQ(ang:10,fa:10)),B); T("J Q cone 40 -> 90",H(J,q:JQ(ang:90,fa:90)),B); T("J Q cone 40 -> 44",H(J,q:JQ(ang:44,fa:44)),B); T("J Q range 2800 -> 2700",H(J,q:JQ(range:2700)),B); T("J Q control 57 -> 56",H(J,q:JQ(ctl:56)),B); T("J Q walks 100% -> 50%",H(J,q:JQ(walk:5000)),B); T("J Q cooldown 210 -> 100",H(J,q:JQ(cd:100)),B); T("J Q cross 200 -> 201",H(J,q:JQ(fd:201)),B);
    T("B Q cone 55 -> 20",J,H(B,q:BQ(ang:20))); T("B Q slow 25% -> 50%",J,H(B,q:BQ(slow:5000))); T("B Q slow 36 -> 35 ticks",J,H(B,q:BQ(ticks:35))); T("B Q slow 36 -> 90 ticks",J,H(B,q:BQ(ticks:90))); T("B Q control 12 -> 13",J,H(B,q:BQ(ctl:13)));
    T("B W brace taken 65 -> 66%",J,H(B,w:BW(taken:6600))); T("B W brace walks 50 -> 100%",J,H(B,w:BW(walk:10000))); T("B W control 30 -> 40",J,H(B,w:BW(ctl:40)));
    T("B E stun 15 -> 16",J,H(B,e:BE(stun:16))); T("B E distance 4000 -> 3900",J,H(B,e:BE(dist:3900)));
    T("J E distance 4500 -> 4400",H(J,e:JE(dist:4400)),B); T("J E one charge, 60 between",H(J,e:JE(ch:1,btw:60)),B);
    T("J R width 2500 -> 1500",H(J,r:JR(width:1500)),B); T("J R execute 15 -> 14%",H(J,r:JR(ex:1400)),B); T("J R execute 15 -> 30%",H(J,r:JR(ex:3000)),B); T("J R range 15 -> 9 m",H(J,r:JR(range:9000)),B);T("J R speed 18000 -> 17000",H(J,r:JR(spd:17000)),B);
    T("J speed 5500 -> 4000",H(J,speed:4000),B); T("B HP 1500 -> 1400",J,H(B,hp:1400)); T("J basic period 30 -> 20",H(J,basic:new BasicAttackDef(100,2000,20,6,0)),B); T("J basic range 2000 -> 2100",H(J,basic:new BasicAttackDef(100,2100,30,6,0)),B);
  }
  sealed class Comb:ICombatStage{ readonly CombatStage r=new(); public Action<WorldState,TickData> Bef=(_,_)=>{},Aft=(_,_)=>{},Upd=(_,_)=>{}; public void UpdateAttacks(WorldState w,TickData t){r.UpdateAttacks(w,t);Upd(w,t);} public void ReleaseAttacks(WorldState w,TickData t)=>r.ReleaseAttacks(w,t); public void ResolveHits(WorldState w,TickData t){Bef(w,t);r.ResolveHits(w,t);Aft(w,t);} }
  static void Plants(){
    void T(string name,Func<Comb> c,string pair="jinwoo Q x braum Q"){ var p=Pairs.List(Roster.All).Single(x=>x.Name==pair); Pairs.Play(p,true,()=>new StageSet{Combat=c()}); var o=Pairs.List(Roster.All).Single(x=>x.Name==pair); Pairs.Play(o,true); string F(PairResult x)=>string.Join(", ",x.Flags.GroupBy(f=>f.Kind).OrderBy(g=>g.Key).Select(g=>g.Key+" "+g.Count())); Console.WriteLine($"{(p.Flags.Any(f=>f.IsBroken)?"broken flag   ":F(p)!=F(o)?"other flags   ":"NOTHING FLAGGED")} | {name} | {pair} | real: {F(o)} | planted: {F(p)}"); }
    T("a hit from nowhere of 300 on tick 60 on red",()=>new Comb{Bef=(w,t)=>{ if(w.Tick==60&&w.Heroes[0].IsAlive&&w.Heroes[3].IsAlive){t.Hits.Add(new PendingHit(1,w.Heroes[0].EntityId,w.Heroes[3].EntityId,300));t.Hits.Add(new PendingHit(2,w.Heroes[3].EntityId,w.Heroes[0].EntityId,300));} }});
    T("every hit counts twice",()=>new Comb{Bef=(w,t)=>{int n=t.Hits.Count;for(int i=0;i<n;i++)t.Hits.Add(t.Hits[i]);}});
    T("windup cancelled for no reason (both sides, tick 3)",()=>new Comb{Upd=(w,t)=>{foreach(int i in new[]{0,3}){var h=w.Heroes[i];if(h.Windup is AttackWindup u&&w.Tick>=u.StartTick+3){h.Windup=null;h.Order=OrderKind.None;t.AddEvent(w,SimEventKind.AttackCancelled,u.CastId,h.EntityId,u.TargetId);}}}},"jinwoo basic x braum basic");
    T("cast vanishes with no event on its tick 20",()=>new Comb{Upd=(w,t)=>{foreach(int i in new[]{0,3}){var h=w.Heroes[i];if(h.Cast is ActiveCast u&&w.Tick>=u.StartTick+20)h.Cast=null;}}});
    T("both teleport 3 m back on tick 10",()=>new Comb{Aft=(w,t)=>{if(w.Tick==10){w.Heroes[0].Position=w.Heroes[0].Position+(w.Heroes[0].Position-w.Heroes[3].Position);w.Heroes[3].Position=w.Heroes[3].Position+(w.Heroes[3].Position-w.Heroes[0].Position);}}});
    T("a silent stun of 40 ticks without an event on tick 10",()=>new Comb{Aft=(w,t)=>{if(w.Tick==10)foreach(int i in new[]{0,3})w.Heroes[i].Statuses=new[]{new Status(StatusKind.Stun,w.Heroes[3-i].EntityId,0,50)};}});
    T("all damage healed again at once",()=>new Comb{Aft=(w,t)=>{foreach(int i in new[]{0,3})if(w.Heroes[i].IsAlive)w.Heroes[i].Hp=w.Heroes[i].MaxHp;}});
    T("guards never open",()=>new Comb{Bef=(w,t)=>{foreach(int i in new[]{0,3})w.Heroes[i].Guard=null;}},"jinwoo basic x braum W");
    T("stand 400 mm in each other for good (separation off is shown as)",()=>new Comb{Aft=(w,t)=>{if(w.Tick>=5&&w.Heroes[0].IsAlive&&w.Heroes[3].IsAlive)w.Heroes[0].Position=w.Heroes[3].Position+new Vec2(980,0);}});
  }
  static void Misses(){
    int shovedThenHit=0,shovedFlag=0,shortDash=0,dashes=0,whiff=0,multi=0,rows=0; var ex=new Dictionary<string,string>(); var short2=new HashSet<string>(); var windows=new Dictionary<string,int>();
    foreach(var p in Pairs.List(Roster.All)){ var (f,l)=Pairs.Offsets(p); foreach(var sc in Scene.All(p.A,p.PressA,p.B,p.PressB)){ var res=new List<(long r,int lead)>();
      for(int o=f;o<=l;o++){ var x=Exchange.Play(p.A,p.PressA,p.B,p.PressB,sc,o); res.Add((Flags.Result(x),x.Damage(0)-x.Damage(1)));
       for(int s=0;s<2;s++){ if(x.ShovedMm[s]>=500){ if(x.Damage(1-s)==0)shovedFlag++; else {shovedThenHit++; ex.TryAdd("shoved then hit "+(s==0?p.Name.Split(" x ")[1]:p.Name.Split(" x ")[0]),$"{p.Name} {sc} offset {o}: {x.ShovedMm[s]} mm");} }
         if(x.DashedMm[s] is int dm){dashes++; var d=x.Def(s).Ability(x.Press(s).Slot.Value).Dash.Value; if(d.Hit==null&&dm<d.DistanceMm/2+100&&!x.WasStopped(s)&&x.DeathOf(s)==Exchange.Never){shortDash++;short2.Add(p.Name);}}
         if(x.Count(s,SimEventKind.Miss)>0){whiff++;ex.TryAdd("whiff",$"{p.Name} {sc} offset {o}");} } }
      rows++; for(int len=2;len<=3;len++) for(int i=1;i+len<res.Count;i++) if(sc.Health!=Health.LastBlow&&Enumerable.Range(i,len).All(k=>res[k].r==res[i].r)&&res[i-1].r!=res[i].r&&res[i+len].r!=res[i].r&&Math.Min(Math.Abs(res[i].lead-res[i-1].lead),Math.Abs(res[i].lead-res[i+len].lead))>=100){multi++; string k2=p.Name+" window "+len; windows[k2]=windows.GetValueOrDefault(k2)+1; } } }
    Console.WriteLine($"shoved>=500 without damage (flagged) {shovedFlag}, shoved>=500 and later hurt (not flagged) {shovedThenHit}; dashes {dashes}, came at most half way {shortDash} in {short2.Count} pairs; basics that whiff {whiff}; windows of 2 or 3 ticks worth >=100: {multi}");
    foreach(var k in ex)Console.WriteLine($"  {k.Key}: {k.Value}"); foreach(var k in windows.OrderByDescending(k=>k.Value).Take(12))Console.WriteLine($"  {k.Key}: {k.Value}");
  }
  static void Time(){
    Console.WriteLine("cores "+Environment.ProcessorCount); long M(Action a){var s=Stopwatch.StartNew();a();return s.ElapsedMilliseconds;}
    IReadOnlyList<PairResult> r=null; Console.WriteLine($"2 heroes small {M(()=>r=Pairs.PlayAll(Roster.All,false))} ms ({r.Sum(p=>p.Played)}), again {M(()=>r=Pairs.PlayAll(Roster.All,false))}; whole {M(()=>r=Pairs.PlayAll(Roster.All,true))} ms ({r.Sum(p=>p.Played)})"); var w0=r.Select(p=>p.Fingerprint).ToArray();
    var s0=Known.Lines(Pairs.PlayAll(Roster.All,false)); bool go=true; var ths=Enumerable.Range(0,16).Select(_=>{var t=new Thread(()=>{ulong x=1;while(go)x=x*31+1;});t.Start();return t;}).ToList();
    bool ok=true; long ms=M(()=>{for(int i=0;i<4;i++)ok&=Known.Changes(s0,Known.Lines(Pairs.PlayAll(Roster.All,false))).Count==0;}); Console.WriteLine($"under load of 16 threads, 4 runs equal: {ok}, {ms/4} ms each; whole equal: {Pairs.PlayAll(Roster.All,true).Select(p=>p.Fingerprint).SequenceEqual(w0)}"); go=false; ths.ForEach(t=>t.Join());
    var mage=new HeroDef(1000,5000,500,new BasicAttackDef(70,7000,26,6,22000),q:new AbilityDef(200,20,shot:new ShotDef(8,150,800,11000,16000,false,0)),w:new AbilityDef(300,14,strikes:S(9,1,0,120,6000,30,new HitStatus(StatusKind.Root,0,30))),e:new AbilityDef(300,9,dash:new DashDef(0,8,3800)),r:new AbilityDef(1500,40,shot:new ShotDef(30,350,2500,20000,14000,true,0)));
    var six=new[]{new MatrixHero("jinwoo",J),new MatrixHero("braum",B),new MatrixHero("mage",mage),new MatrixHero("jin2",H(J,speed:5200,q:JQ(dmg:50))),new MatrixHero("braum2",H(B,q:BQ(dmg:140))),new MatrixHero("mage2",H(mage,speed:5300))};
    Console.WriteLine($"6 heroes small {M(()=>r=Pairs.PlayAll(six,false))} ms, {r.Count} pairs, {r.Sum(p=>p.Played)} matches"); Console.WriteLine($"  verdictless flagged pair-kinds with the real page: {Verdict.Missing(Verdict.Read(File.ReadAllLines(Path.Combine(Known.Root(),Known.PagePath))),r).Count}; broken flags {r.SelectMany(p=>p.Flags).Count(f=>f.IsBroken)}");
    Console.WriteLine($"6 heroes whole {M(()=>r=Pairs.PlayAll(six,true))} ms, {r.Sum(p=>p.Played)} matches; memory {Process.GetCurrentProcess().PeakWorkingSet64/1000000} MB; broken: {string.Join(",",r.SelectMany(p=>p.Flags).Where(f=>f.IsBroken).GroupBy(f=>f.Kind).Select(g=>g.Key+" "+g.Count()))}");
    string page=null; Console.WriteLine($"page of 6: {M(()=>page=Page(six,r))} ms, {page.Length} bytes, {page.Split('\n').Length} lines");
  }
}
EOPROBE
cat > Tools/Probe/probe.csproj <<'EOPROBE'
<Project Sdk="Microsoft.NET.Sdk"><PropertyGroup><OutputType>Exe</OutputType><TargetFramework>net10.0</TargetFramework><ImplicitUsings>disable</ImplicitUsings><Nullable>disable</Nullable><TreatWarningsAsErrors>false</TreatWarningsAsErrors><LangVersion>latest</LangVersion></PropertyGroup><ItemGroup><ProjectReference Include="../../Tools/Relay.Tools/Relay.Tools.csproj" /></ItemGroup></Project>
EOPROBE
b(){ dotnet build -c Release Tools/Probe/probe.csproj -v quiet 2>&1 | grep -E "error|Warn.*[1-9]" | sort -u | head -20; }
P(){ dotnet Tools/Probe/bin/Release/net10.0/probe.dll "$@"; }
S=Game/Packages/com.relay.core/Runtime/Sim; M=Tools/Relay.Tools/Matrix
git config user.email a@b.c; git config user.name x; git add -A; git commit -qm base
b; P fp /tmp/base
r(){ # name file sed
 sed -i -E "$3" $2; if git diff --quiet; then echo "NOT APPLIED | $1"; return; fi
 e=$(b); if [ -n "$e" ]; then echo "NO BUILD | $1 | $(echo "$e"|head -1|cut -c1-160)"; else P fp /tmp/m >/tmp/o 2>&1 || head -3 /tmp/o
 echo "small lines $(diff /tmp/base/small.txt /tmp/m/small.txt|grep -c '^>') | whole lines $(diff /tmp/base/whole.txt /tmp/m/whole.txt|grep -c '^>') | page lines $(diff /tmp/base/page.md /tmp/m/page.md|grep -c '^>') | broken flags: $(grep -oE '\| (HitFromTheDead|HitOnTheDead|EffectWithoutCause|StuckInEachOther|SeatDecides)[^,]*' /tmp/m/whole.txt|cut -d' ' -f2|sort|uniq -c|tr '\n' ' ')| $1"; fi; git checkout -q $2; }
echo "==== rules"
r "buffer 4->3 ticks" $S/Casting/CastingStage.cs 's/BufferTicks = 4;/BufferTicks = 3;/'
r "release grace 250->0" $S/Combat/CombatStage.cs 's/ReleaseGraceMm = 250/ReleaseGraceMm = 0/'
r "guard ignores where the hit comes from" $S/Combat/CombatStage.cs 's/if \(!Angles.WithinHalfAngle\(open.Facing, hit.ToSource, guard.HalfAngleDegrees\)\) return false;//'
r "guard is not used up by a block" $S/Combat/CombatStage.cs 's/^( +)target.Guard = null;/\1/'
r "brace from every side" $S/Casting/Braces.cs 's/&& Angles.WithinHalfAngle\(cast.Aim, toSource, guard.HalfAngleDegrees\)//'
r "slow floor 50->90%" $S/Combat/HeroEffects.cs 's/MinSpeedBp = 5_000/MinSpeedBp = 9_000/'
r "stun one tick longer" $S/Combat/CombatStage.cs 's/world.Tick \+ status.Ticks\)/world.Tick + status.Ticks + 1)/'
r "stun cancels a cast in its recovery too" $S/Casting/CastingStage.cs 's/ && castTick <= ability.LastEffectTick\)/)/'
r "stun does not stop a cast" $S/Casting/CastingStage.cs 's/else if \(hero.Has\(StatusKind.Stun\) \&\& castTick/else if (castTick < 0 \&\& castTick/'
r "dash hits who stands behind" $S/Casting/Dashes.cs 's/if \(Vec2.Dot\(step, .*<= 0\) continue;//'
r "strike cone ignored" $S/Casting/CastingStage.cs 's/if \(!Angles.WithinHalfAngle\(cast.Aim, toTarget, strike.HalfAngleDegrees\)\) continue;//'
r "a perfect block gives no bonus" $S/Combat/CombatStage.cs 's/target.DamageBuff = bonusBp > 0/target.DamageBuff = bonusBp > 99999/'
r "dead may still release" $S/Casting/CastingStage.cs 's/if \(!hero.IsAlive \|\| !\(hero.Cast is ActiveCast cast\)\) continue;/if (!(hero.Cast is ActiveCast cast)) continue;/'
r "blocked hit still stuns" $S/Combat/CombatStage.cs 's/^( +)return;$/\1if (hit.Status is HitStatus q) HeroEffects.AddStatus(target, new Status(q.Kind, hit.SourceId, q.AmountBp, world.Tick + q.Ticks)); return;/'
r "refusal reason busy instead of disabled" $S/Casting/CastingStage.cs 's/CastRefusalReason.Disabled/CastRefusalReason.Busy/'
r "separation off" $S/Movement/Separation.cs 's/MostRounds = 200/MostRounds = 0/'
echo "==== tool"
dotnet build Tests/Relay.Tools.Tests -v quiet 2>&1 | grep -E "error" | head
t(){ sed -i -E "$3" $2; if git diff --quiet; then echo "NOT APPLIED | $1"; return; fi
 o=$(dotnet test Tests/Relay.Tools.Tests --filter FullyQualifiedName~Matrix --nologo 2>&1); echo "$(echo "$o"|grep -qE 'error (CS|CA|IDE)' && echo NOBUILD) $(echo "$o"|grep -oE 'Failed: +[0-9]+' |tail -1) | $1 | $(echo "$o"|grep -E '^ +Failed '|sed -E 's/.*Matrix\.//;s/ \[.*//'|sort -u|tr '\n' ' '|cut -c1-260)"; git checkout -q $2; }
time dotnet test Tests/Relay.Tools.Tests --no-build --filter FullyQualifiedName~Matrix --nologo -v q | tail -2
t "reaction 9->8" $M/Flags.cs 's/ReactionTicks = 9/ReactionTicks = 8/'
t "felt 6->5" $M/Flags.cs 's/FeltTicks = 6/FeltTicks = 5/'
t "warning 3->4" $M/Flags.cs 's/WarningTicks = 3/WarningTicks = 4/'
t "swing 100->101" $M/Flags.cs 's/SwingHp = 100/SwingHp = 101/'
t "swing 100->300" $M/Flags.cs 's/SwingHp = 100/SwingHp = 300/'
t "shove 500->1000" $M/Flags.cs 's/ShoveMm = 500/ShoveMm = 1000/'
t "inside 250->600" $M/Flags.cs 's/InsideMm = 250/InsideMm = 600/'
t "stuck 20->600" $M/Flags.cs 's/StuckMm = 20/StuckMm = 600/'
t "after a death 90->30 ticks" $M/Exchange.cs 's/MostTicks = 90/MostTicks = 30/'
t "swap compares nothing but HP" $M/Exchange.cs 's/LastPlace\(side\) != other.LastPlace\(side\) \|\| //'
t "offsets one short at the end" $M/Pairs.cs 's/, pair.PressA.LengthTicks\(pair.A.Def\)\);/, pair.PressA.LengthTicks(pair.A.Def) - 1);/'
t "fingerprint without places" $M/Exchange.cs 's/hasher.Add\(last.Place.[XY]\);//'
t "whole scenes: nobody walks" $M/Scene.cs 's/^( +)all.Add\(new Scene\(d, Walk: walk, OtherWalk: other\)\);/\1{ }/'
t "whole scenes: no aim beside" $M/Scene.cs 's/BesideDegrees = 45/BesideDegrees = 0/'
t "seat never compared" $M/Pairs.cs 's/if \(!e.IsSameAs\(Meet\(offset, swapped: true\)\)\)/if (offset > 99999)/'
t "eaten only 3 ticks" $M/Flags.cs 's/<= CastingStage.BufferTicks\)/< CastingStage.BufferTicks)/'
t "cell sign turned" $M/MatrixPage.cs 's/\(isTurned \? -1 : 1\)/1/'
t "ahead % turned" $M/MatrixPage.cs 's/Share\(t.Ahead\)/Share(t.Wasted)/'
t "stale never" $M/Verdicts.cs 's/v.Covers\(f.Kind, p\)\)\)\)/true)))/'
t "guard answers one late" $M/FrameData.cs 's/ofFirst\[\^1\]/ofFirst[^1] + 1/'
t "brace ignored after a block" $M/Flags.cs 's/return isBraced \?/return !isBraced ?/'
t "played table edited by hand" docs/design/MATRIX.md 's/^\| jinwoo basic \| 6 \| 100 \|/| jinwoo basic | 7 | 999 |/'
t "verdict bug->accepted for all" docs/design/MATRIX.md 's/\| bug \|/| accepted |/'
t "verdict rows for BothLost and ShotFromTheGrave gone" docs/design/MATRIX.md '/^\| (BothLost|ShotFromTheGrave) /d'
