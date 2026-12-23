using Relay.Sim; using Relay.Tools; using Relay.Content;
public static class W
{
    static int V(string k,int d)=>Forge.V(k,d);
    static readonly int[] Need={0,0,60,140,240,360,500,660,840,1040,1260}; // XP for a level, sum
    public static int XpFor(int l)=>Need[l]*V("xp",100)/100;
    // plan by hero and spec
    static readonly Dictionary<string,string> Plan=new(){["J.iron"]="p.ms,sash,b.armor,nettle,grudge,hush",["J.kill"]="p.ms,ambush,b.haste,deadeye,cloak,giant",["B.vanguard"]="p.ms,nettle,b.armor,heart,hush,banner",["B.warrior"]="p.ms,sash,b.haste,grudge,rust,counter",["K.hunter"]="p.ms,storm,b.as,deadeye,thread,giant",["K.longbow"]="p.ms,deadeye,b.as,giant,storm,thread"};
    static readonly Dictionary<string,(string,string)> Ups=new(){["J.iron"]=("mountain","reversal"),["J.kill"]=("lunge","next"),["B.vanguard"]=("warcry","unbreakable"),["B.warrior"]=("splitter","relentless"),["K.hunter"]=("twin","trail"),["K.longbow"]=("nail","eagle")};
    static readonly Dictionary<string,string[]> Specs=new(){["J"]=new[]{"J.iron","J.kill"},["B"]=new[]{"B.vanguard","B.warrior"},["K"]=new[]{"K.hunter","K.longbow"}};
    public static bool Items=true,Trees=true;
    static void Change(HeroState h,int level){ var d=Forge.Get(Forge.Key(h.Y.Who,level,h.Y.Bag)); int old=h.MaxHp,hp=h.Hp; h.Def=d; if(hp>0){h.Hp=Math.Min(d.MaxHp,hp+Math.Max(0,d.MaxHp-h.Y.Top));} h.Y.Top=Math.Max(h.Y.Top,d.MaxHp); }
    static void Economy(WorldState w,TickData t)
    {
        Rules095.Upkeep(w);
        foreach(var h in w.Heroes)if(h.Y.Who==null){h.Y.Who=h.Def.S.Hero;h.Y.Top=h.MaxHp;if(V("start",200)>0&&Items){h.Y.Spent=-V("start",200);}}
        foreach(var d in t.Deaths)
        {
            if(d.Kind==UnitKind.Hero)
            {   var v=w.FindHero(d.VictimId); var who=w.Heroes.Where(h=>h.Team!=v.Team&&(h.EntityId==d.KillerId||w.Tick-h.Y.LastHitOn[v.EntityId]<240||h.IsAlive&&Ranges.InRange(h.Position,d.Place,12000))).ToList();
                foreach(var h in who){int diff=v.Def.S.Level-h.Def.S.Level;int pc=100+20*Math.Clamp(Math.Abs(diff)>1?diff-Math.Sign(diff):0,-3,5);h.Y.XpTotal+=(V("xpkill",30)+10*v.Def.S.Level)*pc/100/(who.Count==1?1:who.Count)*(who.Count>1?13:10)/10;} }
            else if(d.Kind==UnitKind.Camp){var h=w.FindHero(d.KillerId);if(h!=null)h.Y.XpTotal+=V("xpcamp",48);}
            else if(d.Kind is UnitKind.MeleeMinion or UnitKind.RangedMinion or UnitKind.SiegeRam)
            {   int x=d.Kind==UnitKind.MeleeMinion?12:d.Kind==UnitKind.RangedMinion?8:24; var who=w.Heroes.Where(h=>h.Team!=d.Team&&(h.EntityId==d.KillerId||h.IsAlive&&Ranges.InRange(h.Position,d.Place,12000))).ToList(); foreach(var h in who)h.Y.XpTotal+=who.Count==1?x:x*130/100/who.Count; }
        }
        foreach(var h in w.Heroes)
        {
            var s=h.Def.S; if(h.Cast.HasValue&&h.IsAlive)continue; int lv=s.Level; bool ch=false;
            while(lv<10&&h.Y.XpTotal>=XpFor(lv+1)){lv++;ch=true;h.Y.DoneAt.Add(-w.Tick*100-lv);}
            if(lv>=3&&s.Level<3&&h.Def.R!=null)h.Abilities[3]=new AbilityState(1,0,w.Tick);
            if(Trees&&w.Tick>=4050&&!h.Y.Who.Contains('.')){var o=Specs[h.Y.Who];h.Y.Who=o[(int)(Hash(w,h.Seat%3)+(ulong)(h.Seat/3))%2];ch=true;}
            if(Trees&&w.Tick>=11250&&h.Y.Who.Count(c=>c=='.')==1){var u=Ups[h.Y.Who];h.Y.Who+="."+(Hash(w,h.Seat+17)%2==0?u.Item1:u.Item2);ch=true;}
            if(Items&&(!h.IsAlive||Ranges.InRange(h.Position,t.Field.Fountain(h.Team),4000)))
            {
                var key=string.Join('.',h.Y.Who.Split('.').Take(2)); var plan=(key.Contains('.')?Plan[V("swapj",0)>0&&key=="J.iron"?"J.kill":V("swapj",0)>1&&key=="J.kill"?"J.iron":key]:h.Y.Who=="B"?"p.hp":"p.ad").Split(',');
                if(!key.Contains('.')) { if(h.Y.Bag.Count==0&&Gold(w,h)>=200){h.Y.Bag.Add(plan[0]);h.Y.Spent+=200;ch=true;} else if(!h.Y.Bag.Contains("p.ms")&&Gold(w,h)>=200){h.Y.Bag.Add("p.ms");h.Y.Spent+=200;ch=true;} }
                else foreach(var id in plan)
                {   if(h.Y.Bag.Contains(id)||id=="p.ms"&&h.Y.Bag.Any(z=>z[0]=='b'))continue; var it=Forge.Items[id]; int own=0;var left=new List<string>(h.Y.Bag);foreach(var p in it.Parts)if(left.Remove(p))own+=200; int cost=it.Cost-own;
                    if(Gold(w,h)>=cost){h.Y.Spent+=cost;h.Y.Bag=left;h.Y.Bag.Add(id);ch=true;if(it.Cost==800){h.Y.DoneAt.Add(w.Tick);h.Y.FullItems++;}continue;}
                    var have=new List<string>(h.Y.Bag);foreach(var p in it.Parts){if(have.Remove(p))continue;if(Gold(w,h)>=200){h.Y.Spent+=200;h.Y.Bag.Add(p);ch=true;}} break; }
                h.Y.ShopTrips+=ch?1:0;
            }
            if(ch)Change(h,lv);
        }
    }
    public static int Gold(WorldState w,HeroState h)=>w.EconomyMemory.GoldOf(h.Seat)-h.Y.Spent;
    static ulong Hash(WorldState w,int k){unchecked{ulong x=seedOf.Value*1000003UL+(ulong)k*7919UL;x^=x>>13;x*=0x9E3779B97F4A7C15UL;return x>>40;}}
    static readonly ThreadLocal<ulong> seedOf=new();
    static HeroSheet Sheet(string h)=>new HeroSheet(h,Forge.Get(h+"@1#"));
    public static void Main(string[] a)
    {
        int n=int.Parse(a[0]);var heroes=a[1].Split(',');var skill=BotSkill.Find(a[2]); var kn=Environment.GetEnvironmentVariable("K"); if(!string.IsNullOrEmpty(kn))foreach(var kv in kn.Split(';')){var x=kv.Split('=');if(x.Length==2)Forge.K[x[0]]=int.Parse(x[1]);}
        Items=V("items",1)>0;Trees=V("trees",1)>0; Rules095.Economy=Economy;
        MatchMaps.FullCrossroads.Map.MakeAll(); var rec=new MatchRecord[n];var fin=new HeroState[n][]; var lvl=new int[n][,]; var spent=new int[n][,]; var full=new int[n][,]; var fights=new List<int>[n];
        Parallel.For(0,n,new ParallelOptions{MaxDegreeOfParallelism=4},i=>{
            seedOf.Value=(ulong)(i+1+V("seed",0)); var S=heroes.Select(Sheet).ToArray(); lvl[i]=new int[17,6];spent[i]=new int[17,6];full[i]=new int[17,6];
            var A=new BotCrewSheet("a",skill,S);var B=new BotCrewSheet("b",skill,S); HeroState[] last=null;
            rec[i]=Play((ulong)(i+1+V("seed",0)),i%2==0?A:B,i%2==0?B:A,(sim,td)=>{ last=sim.World.Heroes; int t=sim.World.Tick-1; if(t%1800==0)foreach(var h in last){lvl[i][t/1800,h.Seat]=h.Def.S.Level;spent[i][t/1800,h.Seat]=Gold(sim.World,h);full[i][t/1800,h.Seat]=h.Y.FullItems*10+(h.Y.Bag.Any(z=>z.StartsWith("b."))?1:0);} });
            fin[i]=last; });
        var sw=new StringWriter();MatchReport.Print(sw,rec);if(V("short",0)>0)Console.WriteLine(string.Join("\n",sw.ToString().Split('\n').Where(l=>l.StartsWith("length")||l.Contains("at 8:00 wins"))));else Console.Write(sw);
        if(V("short",0)==0){Console.WriteLine("\nminute | level solo jungle carry | full items solo jungle carry | boots | gold in the pocket");
        for(int m=1;m<=15;m++){var ok=Enumerable.Range(0,n).Where(i=>rec[i].Ticks>m*1800).ToArray();if(ok.Length==0)break; double Av(int[][,] q,int r,Func<int,double> f)=>ok.Average(i=>(f(q[i][m,r])+f(q[i][m,r+3]))/2); Console.WriteLine($"{m,2} | {Av(lvl,0,x=>x):0.0} {Av(lvl,1,x=>x):0.0} {Av(lvl,2,x=>x):0.0} | {Av(full,0,x=>x/10):0.00} {Av(full,1,x=>x/10):0.00} {Av(full,2,x=>x/10):0.00} | {Enumerable.Range(0,3).Average(r=>Av(full,r,x=>x%10)):0.00} | {Enumerable.Range(0,3).Average(r=>Av(spent,r,x=>x)):0}"); }
        foreach(int k in new[]{1,2,3,4}){var ts=fin.SelectMany(f=>f).Select(h=>h.Y.DoneAt.Where(x=>x>0).Skip(k-1).FirstOrDefault()).ToArray();var got=ts.Where(x=>x>0).OrderBy(x=>x).ToArray();if(got.Length>0)Console.WriteLine($"full item {k}: {100.0*got.Length/ts.Length:0}% of heroes, half of those by {got[got.Length/2]/1800}:{got[got.Length/2]/30%60:00}");}
        foreach(int L in new[]{2,3,4,5,6,7,8,9,10}){var got=fin.SelectMany(f=>f).Select(h=>h.Y.DoneAt.Where(x=>x<0&&(-x)%100==L).Select(x=>-x/100).FirstOrDefault()).Where(x=>x>0).OrderBy(x=>x).ToArray();if(got.Length>0)Console.WriteLine($"level {L}: {100.0*got.Length/(6*n):0}%, half by {got[got.Length/2]/1800}:{got[got.Length/2]/30%60:00}");}
        Console.WriteLine($"shop visits {fin.SelectMany(f=>f).Average(h=>h.Y.ShopTrips):0.0}");
        }
        // specs
        foreach(var g in Enumerable.Range(0,n).SelectMany(i=>Enumerable.Range(0,6).Select(s=>(who:string.Join('.',(fin[i][s].Y.Who??"").Split('.').Take(2)),win:rec[i].Winner is Team t?((int)t==s/3?1.0:0):.5,h:fin[i][s],other:string.Join('.',(fin[i][(s+3)%6].Y.Who??"").Split('.').Take(2))))).GroupBy(x=>x.who).OrderBy(x=>x.Key)){var dif=g.Where(x=>x.other!=x.who).ToArray();if(dif.Length>0)if(V("short",0)>0)Console.Write($"{g.Key} {100*dif.Average(x=>x.win):0} (heads {g.Average(x=>x.h.Y.HeadsEver):0.0}, td {g.Average(x=>x.h.Y.TakeLog.Count):0.0}, gate hits {g.Average(x=>x.h.Y.GateHits):0}, gold {g.Average(x=>x.h.Y.Spent):0}, dealt {g.Average(x=>x.h.Y.Dealt):0}, d {g.Average(x=>x.h.Y.Kills[0]):0}) | ");else Console.WriteLine($"{g.Key,-12} n {g.Count()} wins against the other spec {100*dif.Average(x=>x.win):0} of {dif.Length}; takedowns {g.Average(x=>x.h.Y.TakeLog.Count):0.0}, heads {g.Average(x=>x.h.Y.HeadsEver):0.0} hunts {g.Average(x=>x.h.Y.Hunts):0.00}");}
        var hs=fin.SelectMany(f=>f).Where(h=>h.Y.Who!=null&&h.Y.Who.StartsWith("K.hunter")).ToArray(); if(hs.Length>0)Console.WriteLine("hunts finished 0/1/2/3: "+string.Join(" ",Enumerable.Range(0,4).Select(k=>$"{100.0*hs.Count(h=>h.Y.Hunts==k)/hs.Length:0}%")));
    }
    public static MatchRecord Play(ulong seed,BotCrewSheet blue,BotCrewSheet red,Action<Simulation,TickData> watch)=>WholeMatch.Play(seed,blue,red,watch);
}
