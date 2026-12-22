using Relay.Sim; using Relay.Content;
// Simple playing bots. Their skill is noisy, both teams alike. args: match <rules> <count> <seed0>
static class Match{
  static double D(Vec2 a, Vec2 b)=>Math.Sqrt((double)(a-b).LengthSquared)/1000;
  class Brain{ public bool Home; public int GankUntil,NextGank; public Dictionary<int,bool> Sees=new(); public double Nerve=1; public int NerveUntil; }
  public static void Rules(string r){
    Tune.Cost=new[]{400,400,400,400,400,400};Tune.RankHp=25;Tune.RankBp=200;Tune.DeathBase=5;Tune.DeathEvery=90;Tune.DeathMax=15;Tune.HalfMiss=Tune.Price=false;Tune.MarkLocal=Tune.MarkLast=0;Tune.CampHp=Tune.CampDmg=1;Tune.CampBp=0;Tune.Stagger=0;Tune.Tells=false;Tune.NewLeash=false;Tune.Ring=7000;Tune.FangStart=1800;
    if(r=="now") return;
    void Cost(){Tune.Cost=new[]{300,400,500,600,700,800};Tune.RankHp=30;Tune.RankBp=250;}
    void Death(){Tune.DeathBase=8;Tune.DeathEvery=45;Tune.DeathMax=25;}
    void Camp(){Tune.CampHp=1.35;Tune.CampDmg=2.5;Tune.CampBp=10000;Tune.Stagger=60;Tune.Tells=true;Tune.NewLeash=true;Tune.Ring=4000;Tune.Patience=30;Tune.FangStart=2200;}
    if(r.Contains('d')) Death(); if(r.Contains('m')){Tune.MarkLocal=60;Tune.MarkLast=60;} if(r.Contains('p')){Tune.Price=true;} if(r.Contains('h')) Tune.HalfMiss=true; if(r.Contains('c')) Cost(); if(r.Contains('j')) Camp(); if(r.Contains('k')){Tune.Cost=new[]{250,350,450,550,650,750};Tune.RankHp=40;Tune.RankBp=300;} if(r.Contains('D')){Tune.DeathBase=8;Tune.DeathEvery=30;Tune.DeathMax=35;} if(r.Contains('b'))Tune.PriceDiv=2; if(r.Contains('M')){Tune.MarkLocal=90;Tune.MarkLast=90;} 
  }
  public static void Run(string[] a){ string r=a[1]; int n=int.Parse(a[2]), s0=int.Parse(a[3]); bool rams=r.Contains('r'); Rules(r);
    long shutN=0,killN=0; int cn=0,cw=0,c4n=0,c4w=0,bw=0; int[] an=new int[2],aw=new int[2]; var l8=new List<double>(); var len=new List<double>(); var firstGate=new List<double>(); int kills=0,lead5win=0,lead5n=0,lead8win=0,lead8n=0,draw=0,over=0; double g5=0,g8=0,g12=0; long gates=0,bounty=0,half=0; double topRank=0; var fullAt=new List<double>(); int first=0,firstn=0; int swing=0; var gold=new double[16]; var lanes=new double[16]; int late=0; int claims=0; var bigwin=0;var bign=0; double jg=0;
    for(int g=0;g<n;g++){ var o=One(s0+g,rams,r.Contains('q')); if(o.len<=0) continue; len.Add(o.len); if(o.gate>0) firstGate.Add(o.gate); kills+=o.kills; claims+=o.claims; if(o.win==0) draw++; if(o.win!=0&&o.last!=0){cn++; if(o.last==o.win)cw++; if(o.lastVisit==4){c4n++; if(o.last==o.win)c4w++; int ix=o.lastAhead>0?0:1; an[ix]++; if(o.last==o.win)aw[ix]++;}} if(o.win==1)bw++; l8.Add(Math.Abs(o.d8)); if(o.len>=15) over++; g5+=Math.Abs(o.d5);g8+=Math.Abs(o.d8);g12+=Math.Abs(o.d12);
      if(o.win!=0){ if(o.d5!=0){lead5n++; if(Math.Sign(o.d5)==o.win) lead5win++;} if(o.d8!=0&&o.len>8){lead8n++; if(Math.Sign(o.d8)==o.win) lead8win++;} if(o.len>8&&Math.Abs(o.d8)>=300){bign++; if(Math.Sign(o.d8)==o.win) bigwin++;} if(o.first!=0){firstn++; if(o.first==o.win) first++;} }
      gates+=Tune.GoldGates;bounty+=Tune.GoldBounty;shutN+=Tune.Shut;killN+=Tune.Kills;half+=Tune.GoldHalf; topRank+=o.top; if(o.full>0) fullAt.Add(o.full); jg+=o.jung; late+=o.lateKills; }
    len.Sort(); firstGate.Sort(); int c=len.Count; string Med(List<double> l)=>l.Count==0?"-":l[l.Count/2].ToString("0.0");
    double mm=l8.Average(), se=1.96*Math.Sqrt(l8.Sum(x=>(x-mm)*(x-mm))/(c-1.0)/c); int w=(int)(0.98*Math.Sqrt(c)); double Pc(int a,int b)=>b==0?0:100.0*a/b; double Ci(int a,int b)=>b==0?0:196*Math.Sqrt((double)a/b*(1-(double)a/b)/b); int fg=firstGate.Count, fw=(int)(0.98*Math.Sqrt(fg));
    Console.WriteLine($"#{r} n{c} len {len[c/2]:0.0} [{len[c/2-w]:0.0}-{len[c/2+w]:0.0}] p10-90 {len[c/10]:0.0}-{len[c*9/10]:0.0} | clock {Pc(over,c):0}+-{Ci(over,c):0} | gate {firstGate[fg/2]:0.0} [{firstGate[fg/2-fw]:0.0}-{firstGate[fg/2+fw]:0.0}] | lead8 {mm:0}+-{se:0} | lead5 wins {Pc(lead5win,lead5n):0}+-{Ci(lead5win,lead5n):0} lead8 wins {Pc(lead8win,lead8n):0}+-{Ci(lead8win,lead8n):0} >=300 {Pc(bigwin,bign):0}+-{Ci(bigwin,bign):0} n{bign} | blue {Pc(bw,c-draw):0} | last claimer wins {Pc(cw,cn):0}+-{Ci(cw,cn):0} n{cn}; 4th visit {Pc(c4w,c4n):0}+-{Ci(c4w,c4n):0} n{c4n}; ahead then {Pc(aw[0],an[0]):0}+-{Ci(aw[0],an[0]):0} n{an[0]}, behind then {Pc(aw[1],an[1]):0}+-{Ci(aw[1],an[1]):0} n{an[1]}");
    Console.WriteLine($"{r,-9} n{c} median length {Med(len)} (10%-90% {len[c/10]:0.0}-{len[c*9/10]:0.0}) to 15:00 {over*100/c}% draws {draw} | first gate {Med(firstGate)} | kills {kills/(double)c:0.0} | lead 5:00 {g5/c:0} 8:00 {g8/c:0} 12:00 {g12/c:0} | leader at 5 wins {lead5win*100/Math.Max(1,lead5n)}% at 8 {lead8win*100/Math.Max(1,lead8n)}% (>=300 gold: {bigwin}/{bign}) first kill wins {first*100/Math.Max(1,firstn)}% | shutdowns {shutN} of {killN} kills | per match gate gold {gates/c} bounty {bounty/c} half {half/c} | top rank {topRank/c:0.0}, a rank 6 in {fullAt.Count}/{c} at {Med(fullAt)} | jungler gold/min {jg/c:0} claims {claims/(double)c:0.0}"); }
  record struct O(int last,int lastVisit,int lastAhead,double len,int win,double gate,int kills,int d5,int d8,int d12,int first,double top,double full,double jung,int lateKills,int claims);
  static O One(int seed,bool rams,bool more){ var m=new P.M(Enumerable.Repeat(JinwooKit.Hero,6).ToArray()); var W=m.W; var r=new Random(seed); var br=Enumerable.Range(0,6).Select(_=>new Brain()).ToArray(); int kills=0,first=0,d5=0,d8=0,d12=0,late=0,claims=0; double gate=0,full=0; int lastC=0,lastV=0,lastA=0; int pend=0; SmithLane pl=0; var hold=new int[2]; bool done=true; int spawn=0;
    int Lead(){int d=0;for(int s=0;s<6;s++)d+=(s<3?1:-1)*W.EconomyMemory.GoldOf(s);return d;}
    while(!W.IsOver&&W.Tick<30000){ int t=W.Tick;
      if(t>=4500&&t<=20700&&(t-4500)%5400==0){done=false;spawn=t;hold[0]=hold[1]=0;}
      bool open=!done&&t<spawn+36*30;
      if(open&&t>spawn+17*30){ var inp=new bool[2]; foreach(var h in W.Heroes) if(h.Hp>0&&D(h.Position,default)<3.5) inp[(int)h.Team==(int)Team.Blue?0:1]=true; for(int k=0;k<2;k++){ hold[k]=inp[k]&&!inp[1-k]?hold[k]+1:0; if(hold[k]>=60){done=true;claims++; lastC=k==0?1:-1; lastV=1+(spawn-4500)/5400; lastA=Math.Sign(Lead())*lastC; pend=(k==0?1:-1); pl=r.Next(2)==0?SmithLane.Upper:SmithLane.Lower; } } }
      if(pend!=0&&t%750==1){ int cnt=more?1+(spawn-4500)/5400:rams?Math.Max(1,(spawn-4500)/5400):1; for(int i=0;i<cnt;i++) W.SpawnMinion(UnitKind.SiegeRam,pend>0?Team.Blue:Team.Red,pl,new Vec2((pend>0?-1:1)*(55000-1200*i),(pl==SmithLane.Upper?1:-1)*11500),Direction.From(new Vec2(pend>0?1:-1,0))); pend=0; }
      foreach(var h in W.Heroes) if(h.Hp>0&&(t+h.Seat)%6==0) Think(m,h,br[h.Seat],r,open||(t%5400>=4500-300&&t%5400<4500&&t<20700));
      var k2=m.Step(); foreach(var d in k2.Deaths){ if(d.Kind==UnitKind.Hero){kills++; if(first==0) first=d.Team==Team.Red?1:-1; } if(d.Kind==UnitKind.Gate&&gate==0) gate=t/1800.0; }
      if(t==9000)d5=Lead(); if(t==14400)d8=Lead(); if(t==21600)d12=Lead(); if(full==0&&W.Heroes.Any(h=>h.Rank==6)) full=t/1800.0; }
    int win=W.Status==MatchStatus.BlueWins?1:W.Status==MatchStatus.RedWins?-1:0; double min=W.Tick/1800.0;
    return new O(lastC,lastV,lastA,min,win,gate,kills,d5,d8,d12,first,W.Heroes.Max(h=>h.Rank),full,(W.EconomyMemory.GoldOf(1)+W.EconomyMemory.GoldOf(4))/2/min,late,claims); }
  [ThreadStatic] static bool Siege;
  static double Power(HeroState h)=>h.Hp*(1+h.Rank*Tune.RankBp/10000.0)*(h.Abilities[0].NextCastTick<=0||h.Abilities[0].Charges>0?1.35:1);
  static void Think(P.M m,HeroState h,Brain b,Random r,bool smith){ var W=m.W; int t=W.Tick,s=h.Seat; int side=h.Team==Team.Blue?-1:1; var foe=h.Team==Team.Blue?Team.Red:Team.Blue; var home=new Vec2(side*68000,0);
    void Go(int x,int y)=>m.Send(s,Verb.Move,0,x,y); 
    if(b.Home){ if(h.Hp>=h.MaxHp*0.95) b.Home=false; else {Go(side*67000,1500*(s%3-1)); if(h.Abilities[2].Charges>0&&W.Heroes.Any(o=>o.Hp>0&&o.Team==foe&&D(o.Position,h.Position)<5)) {var v=new Vec2(side*1000,0); m.Send(s,Verb.CastE,0,v.X,v.Y);} return;} }
    if(h.Hp<h.MaxHp*0.3){b.Home=true;return;}
    if(t>=b.NerveUntil){b.Nerve=0.75+0.5*r.NextDouble();b.NerveUntil=t+240;}
    var foes=W.Heroes.Where(o=>o.Hp>0&&o.Team==foe&&D(o.Position,h.Position)<9).ToArray(); bool fight=false;
    if(foes.Length>0){ double mine=W.Heroes.Where(o=>o.Hp>0&&o.Team==h.Team&&D(o.Position,h.Position)<9).Sum(Power), theirs=foes.Sum(Power); int mf=W.Minions.Count(q=>q.Team==h.Team&&D(q.Place,h.Position)<6), me=W.Minions.Count(q=>q.Team==foe&&D(q.Place,h.Position)<6); mine+=mf*60;theirs+=me*60;
      var target=foes.OrderBy(o=>o.Hp+D(o.Position,h.Position)*60).First(); double dist=D(target.Position,h.Position); bool shot=W.Structures.Any(q=>q.State.Hp>0&&q.Team==foe&&D(q.Place,target.Position)<11.5);
      // guard: sees the enemy's punches or kick coming
      if(h.Abilities[1].Charges>0&&foes.Any(o=>o.Cast is ActiveCast c&&(c.Slot==AbilitySlot.Q&&t-c.StartTick is >=40 and <46||c.Slot==AbilitySlot.R&&t-c.StartTick>=24)&&D(o.Position,h.Position)<5)&&r.NextDouble()<0.4){var v=target.Position-h.Position;m.Send(s,Verb.CastW,0,v.X,v.Y);return;}
      if(shot) theirs*=target.Hp<h.MaxHp*0.25?1.2:2.2;
      if(mine*b.Nerve>theirs*1.05||h.Order==OrderKind.Attack&&h.OrderTargetId==target.EntityId&&mine*b.Nerve>theirs*0.85){ fight=true; var v=target.Position-h.Position;
        if(h.Abilities[3].Charges>0&&t>=h.Abilities[3].NextCastTick&&t>2700&&dist<9&&target.Hp<550&&r.NextDouble()<0.5&&!h.Windup.HasValue){m.Send(s,Verb.CastR,0,v.X,v.Y);return;}
        if(h.Abilities[0].Charges>0&&dist<2.6&&!h.Windup.HasValue){m.Send(s,Verb.CastQ,0,v.X,v.Y);return;}
        if(h.Abilities[2].Charges>0&&dist>3.5&&dist<7&&r.NextDouble()<0.4){m.Send(s,Verb.CastE,0,v.X,v.Y);return;}
        m.Send(s,Verb.AttackTarget,target.EntityId);return; }
      if(theirs*b.Nerve>mine*1.35&&dist<7){ if(h.Abilities[2].Charges>0&&dist<4&&r.NextDouble()<0.5){m.Send(s,Verb.CastE,0,side*1000,(int)(h.Position.Y>0?100:-100));return;} Back();return; } }
    void Back(){ int y=h.Position.Y>8000?26000:h.Position.Y<-8000?-26000:0; if(y==0||Math.Abs(h.Position.X)>50000) Go(side*66000,0); else Go(side*51000,(int)(y*0.7)); }
    int role=s%3; int up=W.Heroes.Count(o=>o.Team==h.Team&&o.Hp>0)-W.Heroes.Count(o=>o.Team==foe&&o.Hp>0);
    // a numbers advantage, or late with a gate down: everyone pushes where the own wave is furthest
    bool openCore=W.Structures.Any(q=>q.Team==foe&&q.Kind==UnitKind.Gate&&q.State.Hp==0);
    if(!smith&&h.Hp>h.MaxHp*0.45&&(up>=1&&t>9000||up>=0&&t>18000&&openCore)){ var f0=W.Minions.Where(q=>q.Team==h.Team&&(!openCore||W.Structures.Any(z=>z.Team==foe&&z.Kind==UnitKind.Gate&&z.State.Hp==0&&Math.Sign(z.Place.Y)==(q.Lane==SmithLane.Upper?1:-1)))).OrderBy(q=>q.Place.X*side).ToArray(); if(f0.Length>0){Siege=true;Lane(f0[0].Lane);return;} }
    if(smith&&(role==1||r.NextDouble()<1&&((t/5400+s%3/2)%2==0))&&h.Hp>h.MaxHp*0.55){Go(side*1200,(s%3-1)*1200);return;}
    if(role==1){ 
      // help: gank a weak or far forward enemy, else defend, else camps
      if(t>=b.NextGank||t<b.GankUntil){ HeroState? prey=null; foreach(var o in W.Heroes) if(o.Hp>0&&o.Team==foe&&o.Seat%3!=1&&Math.Abs(o.Position.Y)>15000&&(o.Position.X*side>-6000)&&D(o.Position,h.Position)<45) if(prey==null||D(o.Position,h.Position)<D(prey.Position,h.Position)) prey=o; 
        if(prey!=null&&h.Hp>h.MaxHp*0.6){ if(t>=b.NextGank){b.GankUntil=t+600;b.NextGank=t+1500+r.Next(900);} m.Send(s,Verb.Move,0,prey.Position.X,prey.Position.Y);return; } }
      bool gateOpen=W.Structures.Any(q=>q.Team==foe&&q.Kind==UnitKind.Gate&&q.State.Hp==0);
      var threat=W.Minions.Where(q=>q.Team==foe&&D(q.Place,new Vec2(side*62000,0))<24).ToArray(); if(threat.Length>=4&&t>9000){m.Send(s,Verb.AttackTarget,threat.OrderBy(q=>D(q.Place,h.Position)).First().Id);return;}
      if(t>19000&&gateOpen){ Lane(gateOpen&&W.Structures.First(q=>q.Team==foe&&q.Kind==UnitKind.Gate&&q.State.Hp==0).Place.Y>0?SmithLane.Upper:SmithLane.Lower);return; }
      int first=side<0?21:24; int best=0;double bd=1e9; for(int i=0;i<3;i++){var c=W.Camps[first-21+i]; double cost=D(c.State.Home,h.Position)+(c.State.IsHere?0:Math.Max(0,((c.State.SpawnTick??99999)-t)/30.0*5.5-D(c.State.Home,h.Position))); if(cost<bd){bd=cost;best=first+i;}}
      var k=W.Camps[best-21]; if(k.State.IsHere){ double cd=D(k.Place,h.Position); bool ready=h.Abilities[1].Charges>0; bool now=best%3==0&&!Tune.Tells?k.State.ReadyTick-t<=5&&k.State.ReadyTick>=t&&cd<2:k.State.Slam is CampSlam sl&&sl.LandTick-t<=5&&cd<3&&best%3!=2; if(ready&&now&&r.NextDouble()<0.6){var v=k.Place-h.Position;m.Send(s,Verb.CastW,0,v.X,v.Y);return;}
        if(cd<2.5&&h.Abilities[0].Charges>0&&!h.Windup.HasValue){var v=k.Place-h.Position;m.Send(s,Verb.CastQ,0,v.X,v.Y);} else m.Send(s,Verb.AttackTarget,best);} else Go(k.State.Home.X+side*1500,k.State.Home.Y); return; }
    Lane(role==0?SmithLane.Upper:SmithLane.Lower);
    void Lane(SmithLane lane){ int y=lane==SmithLane.Upper?26000:-26000; int dmg=100*(10000+Tune.RankBp*h.Rank)/10000; bool alone=!W.Heroes.Any(o=>o.Hp>0&&o.Team==foe&&D(o.Position,h.Position)<16); int best=0;double bd=10; Vec2 bp=default;
      foreach(var q in W.Minions){ if(q.Team!=foe||q.Lane!=lane) continue; double d=D(q.Place,h.Position); if(d>10) continue; if(!alone||q.State.Hp<=dmg){ if(q.State.Hp>dmg) continue; if(!b.Sees.TryGetValue(q.Id,out var ok)) b.Sees[q.Id]=ok=r.NextDouble()<0.8; if(!ok) continue; } bool danger=W.Structures.Any(z=>z.Team==foe&&z.State.Hp>0&&D(z.Place,q.Place)<10)&&!W.Minions.Any(z=>z.Team==h.Team&&W.Structures.Any(u=>u.Team==foe&&u.State.Hp>0&&D(u.Place,z.Place)<9)); if(danger) continue; if(d<bd){bd=d;best=q.Id;bp=q.Place;} }
      if(best!=0){ if(alone&&bd<2.4&&h.Abilities[0].Charges>0&&!h.Windup.HasValue){var v=bp-h.Position;m.Send(s,Verb.CastQ,0,v.X,v.Y);return;} if(!h.Windup.HasValue) m.Send(s,Verb.AttackTarget,best); return; }
      foreach(var q in W.Structures) if(q.Team==foe&&q.State.Hp>0&&(q.Kind==UnitKind.Gate&&Math.Sign(q.Place.Y)==Math.Sign(y)||q.Kind==UnitKind.Core&&W.Structures.Any(z=>z.Team==foe&&z.Kind==UnitKind.Gate&&z.State.Hp==0))&&W.Minions.Count(z=>z.Team==h.Team&&D(z.Place,q.Place)<9)>=1&&D(q.Place,h.Position)<16){ m.Send(s,Verb.AttackTarget,q.Id); return; }
      Vec2 to=new Vec2(side*40000,y); double f=1e9; foreach(var q in W.Minions) if(q.Team==h.Team&&q.Lane==lane){double d=q.Place.X*side; if(d<f){f=d;to=q.Place;}} if(f>1e8&&Math.Abs(h.Position.X)>45000) to=new Vec2(side*47000,(int)(y*0.85)); Go(to.X+side*1500,to.Y+(Math.Abs(to.Y)>25000?(y>0?1500:-1500):0)); }
  }
}
