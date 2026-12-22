using Relay.Sim; using Relay.Content;
static partial class P {
  static NamedMap Map => MatchMaps.FullCrossroads;
  static double D(Vec2 a, Vec2 b)=>Math.Sqrt((double)(a-b).LengthSquared)/1000;
  public class M { public Simulation S; public WorldState W=>S.World; List<StampedCommand> next=new(); int seq; public List<TickData> last=new(); public Func<TickData,bool>? On;
    public M(HeroDef[] h){ Tune.Reset(); S=new Simulation(1,h,Map.Map); }
    public void Send(int seat, Verb v,int t=0,int x=0,int y=0)=>next.Add(new StampedCommand(W.Tick,new Command(seat,++seq,0,v,t,x,y)));
    public TickData Step(){ var t=S.Step(next.ToArray()); next.Clear(); return t; } }
  static HeroDef[] Six(HeroDef a)=>Enumerable.Repeat(a,6).ToArray();
  static void NewRules(){ Tune.Cost=new[]{300,400,500,600,700,800}; Tune.RankHp=30; Tune.RankBp=250; Tune.DeathBase=8;Tune.DeathEvery=45;Tune.DeathMax=25; Tune.HalfMiss=true;Tune.Price=true;Tune.MarkLocal=60;Tune.MarkLast=60; }
  static void Main(string[] a){
    switch(a[0]){ case "farm": Farm(); break; case "jungle": Jungle(a); break; case "walk": Walk(); break; case "duel": Duel(); break; case "leash": Leash(); break; case "gate": Gate(); break; case "match": Match.Run(a); break; }
  }
  // both laners take only last hits, nobody fights
  static void Farm(){
    if(true){Tune.Cost=new[]{250,350,450,550,650,750};} foreach (double skill in new[]{1.0}) foreach (bool half in new[]{false,true}) { Tune.HalfMiss=half; var m=new M(Six(JinwooKit.Hero)); var r=new Random(3); var seen=new Dictionary<int,bool>(); var hits=0;
      string line="";
      while(m.W.Tick<27000 && !m.W.IsOver){ int t=m.W.Tick; if(t%3==0) for(int s=0;s<6;s++){ if(s%3==1) continue; var h=m.W.Heroes[s]; if(h.Hp==0) continue; int y=s%3==0?26000:-26000; int side=s<3?-1:1;
          if (h.Windup.HasValue) continue;
          int dmg=100*(10000+Tune.RankBp*h.Rank)/10000; int best=0; double bd=9;
          var lane=s%3==0?SmithLane.Upper:SmithLane.Lower;
          foreach(var q in m.W.Minions){ if(q.Team==h.Team||q.Lane!=lane||q.State.Hp<=0||q.State.Hp>dmg) continue; if(!seen.TryGetValue(q.Id,out var ok)) seen[q.Id]=ok=r.NextDouble()<skill; if(!ok) continue; double d=D(q.Place,h.Position); if(d<bd){bd=d;best=q.Id;} }
          if(best!=0){ m.Send(s,Verb.AttackTarget,best); continue; }
          // stand beside own front
          Vec2 to=new Vec2(side*12000,y); double f=1e9; foreach(var q in m.W.Minions) if(q.Team==h.Team&&q.Lane==lane){ double d=q.Place.X*side; if(d<f&&Math.Abs(Math.Abs(q.Place.Y)-26000)<4000){f=d;to=new Vec2(q.Place.X+side*1200,y+ (y>0?2000:-2000));} }
          m.Send(s,Verb.Move,0,to.X,to.Y); }
        m.Step(); if(m.W.Tick%1800==0) line+=$" {m.W.Tick/1800}:{m.W.EconomyMemory.GoldOf(0)}/r{m.W.Heroes[0].Rank}"; }
      Console.WriteLine($"last-hit chance {skill} half {half}: {line}  half gold {Tune.GoldHalf/4}"); } }
  static void Walk(){ var m=new M(Six(JinwooKit.Hero)); int[] s={0,1,2}; (int,int)[] g={(0,26000),(0,0),(-46000+3000,26000)}; 
    for(int i=0;i<3;i++) m.Send(i,Verb.Move,0,g[i].Item1,g[i].Item2); var done=new int[3];
    while(done.Any(d=>d==0)&&m.W.Tick<900){ m.Step(); for(int i=0;i<3;i++) if(done[i]==0&&D(m.W.Heroes[i].Position,new Vec2(g[i].Item1,g[i].Item2))<1) done[i]=m.W.Tick; }
    Console.WriteLine("fountain to lane middle, pit, own upper gate (s): "+string.Join(", ",done.Select(d=>(d/30.0).ToString("0.0")))); }
  static readonly HeroDef KiteBasics=new HeroDef(980,5400,500,new BasicAttackDef(76,7000,26,6,22000));
  static void Leash(){ foreach(var (nm,ring,start,chase) in new[]{("old ring 7",7000,1800,3000),("ring 4.0",4000,2200,3000),("ring 4.0 chase 4",4000,2200,4000),("ring 4.5 chase 4",4500,2200,4000),("ring 3.5",3500,2200,3000)}) foreach(var (hn,def,way) in new[]{("Kite basics, circles",KiteBasics,1),("Kite basics, stands",KiteBasics,0),("Jinwoo, in and out",JinwooKit.Hero,2)}) for(int cur=0;cur<3;cur++){
      Tune.CampHp=1.35;Tune.CampDmg=2.5;Tune.CampBp=10000;Tune.Stagger=0;Tune.Tells=true;Tune.NewLeash=true;Tune.Ring=ring;Tune.Patience=30;Tune.FangStart=start;Tune.Chase=chase; var m=new M(Six(def)); var h=m.W.Heroes[1]; var hm=m.W.Camps[cur].State.Home; var rv=ring/1000.0-0.15; h.Position=new Vec2(hm.X-3000,hm.Y); int t0=0,end=0,gave=0; int hp0=h.Hp; double ang=Math.PI;
      while(m.W.Tick<3000&&h.Hp>0){ int t=m.W.Tick; var c=m.W.Camps[cur]; if(t>=300){ var q=c.Place; bool inA=t>=h.AttackReadyTick-1; 
          if(way==0) {if(t%3==0) m.Send(1,Verb.AttackTarget,c.Id);} 
          else if(way==1){ if(h.Windup.HasValue){} else if(inA) m.Send(1,Verb.AttackTarget,c.Id); else { double hx=(h.Position.X-hm.X)/1000.0,hy=(h.Position.Y-hm.Y)/1000.0; double best=-1;Vec2 g=h.Position; for(int k=0;k<16;k++){ double A=k*Math.PI/8; double gx=rv*Math.Cos(A),gy=rv*Math.Sin(A); var pt=new Vec2((int)(hm.X+gx*1000),(int)(hm.Y+gy*1000)); double step=Math.Sqrt((gx-hx)*(gx-hx)+(gy-hy)*(gy-hy)); if(step>4.5) continue; double sc=D(pt,q)-step*0.2; if(sc>best){best=sc;g=pt;} } m.Send(1,Verb.Move,0,g.X,g.Y);} }
          else { if(h.Windup.HasValue){} else if(inA) m.Send(1,Verb.AttackTarget,c.Id); else { var v=h.Position-hm; double L=Math.Max(1,Math.Sqrt((double)v.LengthSquared)); m.Send(1,Verb.Move,0,(int)(hm.X+v.X/L*(ring+400)),(int)(hm.Y+v.Y/L*(ring+400))); } } }
        var k2=m.Step(); if(t0==0&&c.State.Mode==CampMode.Fighting) t0=t; if(k2.Announcements.Any(e=>e.Kind==MatchEventKind.CampGaveUp)) gave++; if(k2.Deaths.Any(d=>d.Kind==UnitKind.Camp)){end=t;break;} }
      Console.WriteLine($"{nm,-18} {hn,-22} {(CampKind)(cur+1),-6} {(end>0?$"{(end-t0)/30.0:0.0} s":"not killed")} lost {(hp0-(end>0?Math.Max(0,h.Hp-h.MaxHp*12/100):h.Hp))*100/h.MaxHp}% gave up {gave}"); } }
  static void Jungle(string[] a){
    foreach(var (name,def,bp) in new[]{("Jinwoo",JinwooKit.Hero,10000),("Braum",BraumKit.Hero,18000)})
    foreach(var (label,isNew,block,step) in new[]{("today, stands",false,false,false),("new, stands",true,false,false),("new, steps out only",true,false,true),("new, blocks",true,true,false),("new, blocks and steps out",true,true,true)}){
      Tune.CampHp=isNew?1.35:1;Tune.CampDmg=isNew?2.5:1;Tune.CampBp=isNew?bp:0;Tune.Stagger=isNew?60:0;Tune.Tells=isNew; var m=new M(Six(def)); int seat=1,cur=0,low=9999,kills=0,blocks=0,steps=0; string line=""; var ids=new[]{21,22,23}; bool busy=false; var tm=new List<int>(); int began=0; var took=new List<string>();
      while(m.W.Tick<9000){ int t=m.W.Tick; var h=m.W.Heroes[seat]; if(h.Hp==0){line+=$" DEAD {t/30}s";break;} var c=m.W.Camps[cur];
        if(c.State.IsHere||t<300){ double reach=cur==0?2.8:3.0, d=D(h.Position,c.Place); bool ready=block&&h.Abilities[1].Charges>=1&&h.Abilities[1].NextCastTick<=t; bool moving=false;
          if(c.State.IsHere&&c.State.Mode==CampMode.Fighting){ int left=c.State.Slam is CampSlam sl?sl.LandTick-t:99; var v=c.Place-h.Position;
            if(ready&&!(h.Cast is ActiveCast)&&(cur<2&&left<=3&&d<=reach||cur==2&&m.W.Projectiles.Any(p=>p.OwnerId==c.Id&&D(p.PositionAt(t),h.Position)<2.2))){ m.Send(seat,Verb.CastW,0,v.X,v.Y); blocks++; }
            else if(step&&cur<2&&left<=9&&!(ready&&!(h.Cast is ActiveCast))&&h.Guard==null){ double L=Math.Max(1,Math.Sqrt((double)v.LengthSquared)); m.Send(seat,Verb.Move,0,(int)(c.Place.X-v.X/L*(reach+0.15)*1000),(int)(c.Place.Y-v.Y/L*(reach+0.15)*1000)); moving=true; if(left==9) steps++; } }
          if(!moving&&t%2==0){ if(c.State.IsHere) m.Send(seat,Verb.AttackTarget,c.Id); else m.Send(seat,Verb.Move,0,c.State.Home.X-1800,c.State.Home.Y);
            if(c.State.IsHere&&d<2.5&&h.Abilities[0].Charges>=1&&h.Abilities[0].NextCastTick<=t&&!h.Windup.HasValue){ var v=c.Place-h.Position; m.Send(seat,Verb.CastQ,0,v.X,v.Y);} }
          busy=true; if(began==0&&c.State.Mode==CampMode.Fighting) began=t; }
        else if(!busy&&t%3==0) m.Send(seat,Verb.Move,0,c.State.Home.X-1800,c.State.Home.Y);
        var k=m.Step(); low=Math.Min(low,h.Hp); if(k.Deaths.Any(d=>d.VictimId==ids[cur])){ busy=false; kills++; if(kills<=3) took.Add($"{(t-began)/30.0:0.0}"); began=0; if(kills<=9) line+=$" {t/30}s:{h.Hp*100/h.MaxHp}%"; cur=(cur+1)%3; } }
      Console.WriteLine($"{name,-7} {label,-26} fights {string.Join("/",took)} s low {low*100/m.W.Heroes[seat].MaxHp}% blocks {blocks} steps {steps} | {line}"); } }
  static void Duel(){ Tune.Reset();
    foreach(var (hp,bp) in new[]{(25,200),(30,250),(40,300)}) { Tune.RankHp=hp;Tune.RankBp=bp; string l=$"rank worth {hp} HP {bp/100.0}%:"; foreach(int base_ in new[]{0,3}) for(int lead=0;lead<=3;lead++){ var m=new M(Six(JinwooKit.Hero)); var A=m.W.Heroes[0];var B=m.W.Heroes[3]; A.Rank=base_+lead;B.Rank=base_;A.Hp=A.MaxHp;B.Hp=B.MaxHp; A.Position=new Vec2(-1000,0);B.Position=new Vec2(1000,0);
        while(A.Hp>0&&B.Hp>0&&m.W.Tick<1200){ int t=m.W.Tick; foreach(var (h,o) in new[]{(A,B),(B,A)}){ if(t%3==0) m.Send(h.Seat,Verb.AttackTarget,o.EntityId); if(t%3==0&&h.Abilities[0].Charges>0&&!h.Windup.HasValue){var v=o.Position-h.Position;m.Send(h.Seat,Verb.CastQ,0,v.X,v.Y);} } m.Step(); }
        l+=$"  {base_+lead}v{base_}: {m.W.Tick/30.0:0.0}s left {A.Hp*100/A.MaxHp}%/{B.Hp*100/B.MaxHp}%"; } Console.WriteLine(l);} }
  // a laner dies at T with both waves met in the middle; the winner kills the wave and hits the gate till the other is back in reach
  static void Gate(){ foreach(var (name,b,e,mx) in new[]{("today",5,90,15),("new",8,45,25)}) foreach(int min in new[]{2,4,6,9,12}) { Tune.DeathBase=b;Tune.DeathEvery=e;Tune.DeathMax=mx; var m=new M(Six(JinwooKit.Hero)); int start=min*1800+500; 
      while(m.W.Tick<start) m.Step(); var A=m.W.Heroes[0];var V=m.W.Heroes[3]; A.Position=new Vec2(1000,28000); V.Position=new Vec2(2500,28000); V.Hp=1; int back=0,died=0; int g0=m.W.Structures[4].State.Hp; int gold0=0; bool reach=false; int hpAtReach=0;
      while(m.W.Tick<start+3000){ int t=m.W.Tick; if(died==0){ if(t%3==0) m.Send(0,Verb.AttackTarget,4);} else { if(t%3==0){ int id=0;double bd=99; foreach(var q in m.W.Minions) if(q.Team==Team.Red&&q.Lane==SmithLane.Upper&&q.Place.X<44000){double d=D(q.Place,A.Position); if(d<bd&&d<14){bd=d;id=q.Id;}} bool esc=m.W.Minions.Any(q=>q.Team==Team.Blue&&q.Lane==SmithLane.Upper&&D(q.Place,new Vec2(46000,26000))<9);
              if(id!=0) {m.Send(0,Verb.AttackTarget,id); if(bd<2.4&&A.Abilities[0].Charges>0&&!A.Windup.HasValue){m.W.TryFind(id,out var u);var v=u.Place-A.Position;m.Send(0,Verb.CastQ,0,v.X,v.Y);} } else if(esc) m.Send(0,Verb.AttackTarget,15); else m.Send(0,Verb.Move,0,34000,26000);} 
            if(V.Hp>0&&back==0) back=t; if(back>0&&t%3==0) m.Send(3,Verb.Move,0,47500,23000); if(back>0&&D(V.Position,new Vec2(46000,26000))<6){reach=true;hpAtReach=m.W.Structures[4].State.Hp; break;} }
        m.Step(); if(died==0&&V.Hp==0){died=m.W.Tick;gold0=m.W.EconomyMemory.GoldOf(0);} }
      Console.WriteLine($"{name} death at {min}:00: dead {(back-died)/30.0:0}s, back at his gate after {(m.W.Tick-died)/30.0:0}s, gate lost {g0-hpAtReach} of 3000, minion gold taken {m.W.EconomyMemory.GoldOf(0)-gold0-(m.W.Tick-died)/30}, attacker HP {A.Hp}"); } }
}
