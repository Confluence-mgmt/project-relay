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
    switch(a[0]){ case "farm": Farm(); break; case "jungle": Jungle(a); break; case "walk": Walk(); break; case "duel": Duel(); break; case "gate": Gate(); break; case "match": Match.Run(a); break; }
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
  static void Jungle(string[] a){
    foreach(var (name,def,bp) in new[]{("Jinwoo",JinwooKit.Hero,0),("Braum",BraumKit.Hero,0)})
    foreach(var (label,hp,dm,share,stag,play) in new[]{("today",1.0,1.0,0,0,0),("full Q, HP 1.35, dmg 2.5, stands",1.35,2.5,10000,0,0),("same, blocks",1.35,2.5,10000,60,1),("same, blocks and dodges",1.35,2.5,10000,60,2),("HP1.35 dmg 3 stands",1.35,3,10000,0,0),("dmg3 blocks",1.35,3,10000,60,1),("dmg3 blocks,dodges",1.35,3,10000,60,2)}){
      Tune.CampHp=hp;Tune.CampDmg=dm;Tune.CampBp=share;Tune.Stagger=stag; if(name=="Braum"&&share>0) Tune.CampBp=int.Parse(a.Length>1?a[1]:"14000"); var m=new M(Six(def)); int seat=1; var ids=new[]{21,22,23}; int cur=0; int laps=0; string line=""; int low=9999; int kills=0; bool busy=false; int blocks=0;
      while(m.W.Tick<9000){ int t=m.W.Tick; var h=m.W.Heroes[seat]; if(h.Hp==0){line+=$" DEAD {t/30.0:0}";break;} var c=m.W.Camps[cur];
        if(c.State.IsHere||t<300){ double d=D(h.Position,c.State.Home);
          if(t%3==0||true){ 
            if(play>=1&&h.Abilities[1].Charges>=1&&c.State.Mode==CampMode.Fighting){ bool now=false; if(cur==0) now=c.State.ReadyTick-t<=2&&c.State.ReadyTick>t&&D(h.Position,c.Place)<=1.8; if(cur==1&&c.State.Slam is CampSlam sl) now=sl.LandTick-t<=3&&D(h.Position,sl.Place)<=3; if(cur==2) now=m.W.Projectiles.Any(p=>p.OwnerId==c.Id)&&c.State.ReadyTick-t>65; if(now&&h.Abilities[1].NextCastTick<=t&&!(h.Cast is ActiveCast)){ var v=c.Place-h.Position; m.Send(seat,Verb.CastW,0,v.X,v.Y); blocks++; } }
            bool dodge=false; if(play==2&&cur==1&&c.State.Slam is CampSlam s2&&s2.LandTick-t<20&&D(h.Position,s2.Place)<3.05&&!(h.Abilities[1].Charges>=1&&h.Abilities[1].NextCastTick<=t+5)){ var v=h.Position-s2.Place; double L=Math.Max(1,Math.Sqrt((double)v.LengthSquared)); m.Send(seat,Verb.Move,0,(int)(s2.Place.X+v.X/L*3300),(int)(s2.Place.Y+v.Y/L*3300)); dodge=true; }
            if(!dodge&&t%3==0){ if(c.State.IsHere) m.Send(seat,Verb.AttackTarget,c.Id); else m.Send(seat,Verb.Move,0,c.State.Home.X-1800,c.State.Home.Y); 
              if(c.State.IsHere&&D(h.Position,c.Place)<2.5&&h.Abilities[0].Charges>=1&&h.Abilities[0].NextCastTick<=t&&!h.Windup.HasValue){ var v=c.Place-h.Position; m.Send(seat,Verb.CastQ,0,v.X,v.Y);} } }
          busy=true; }
        else if(!busy) { if(t%3==0) m.Send(seat,Verb.Move,0,c.State.Home.X-1800,c.State.Home.Y); }
        var k=m.Step(); low=Math.Min(low,h.Hp); if(k.Deaths.Any(d=>d.VictimId==ids[cur])){ busy=false; kills++; if(kills<=9) line+=$" {(k.Deaths.Count>0?t/30.0:0):0}s:{h.Hp*100/h.MaxHp}%"; cur=(cur+1)%3; } }
      Console.WriteLine($"{name,-7} {label,-34} low {low*100/m.W.Heroes[seat].MaxHp}% blocks {blocks} | {line}"); } }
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
