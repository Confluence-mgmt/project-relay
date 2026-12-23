using Relay.Sim; using Relay.Tools; using Relay.Content;
// The same bench on both sides of T-110: real kits, no knobs but the level, which only the new rules have.
public static class P
{
    static readonly int Level=int.Parse(Environment.GetEnvironmentVariable("LEVEL")??"1");
    static HeroDef Kit(char c)=>c=='J'?JinwooKit.Practice:c=='B'?BraumKit.Practice:KiteKit.Practice;
    static void Raise(HeroState h){ if(Level<2)return; var m=typeof(HeroState).GetMethod("RaiseTo"); if(m==null)throw new Exception("no levels here"); m.Invoke(h,new object[]{Level}); }
    static (double s,int ticks) Fight(string blue,string red,int seed,double skill,double gap)
    {
        var defs=new HeroDef[6]; for(int i=0;i<3;i++){defs[i]=Kit(i<blue.Length?blue[i]:'J');defs[3+i]=Kit(i<red.Length?red[i]:'J');}
        var w=new WorldState((ulong)seed,defs); var r=new Random(unchecked(seed*7919+17));
        for(int i=0;i<6;i++){var h=w.Heroes[i];bool on=i%3<(i<3?blue.Length:red.Length);
            if(!on){h.Hp=0;h.Position=new Vec2(-70000,30000+i*1500);continue;}
            Raise(h);h.Hp=h.MaxHp;bool back=h.Def.Basic.ProjectileSpeedMmPerSec>0&&(i<3?blue:red).Length>1;
            h.Position=new Vec2((i<3?-1:1)*(int)(gap*500+(back?3500:0)+r.Next(600)),(i%3*2-((i<3?blue:red).Length-1))*1250+r.Next(1200)-600);}
        var sim=new Simulation(w); var bots=Enumerable.Range(0,6).Select(i=>new Bot(i,new Random(seed*131+i*977),skill)).ToArray();
        var cmds=new List<StampedCommand>();int t=0;
        for(;t<90*30;t++)
        {
            cmds.Clear(); foreach(var b in bots)b.Think(w,cmds);
            var td=sim.Step(cmds.ToArray()); foreach(var e in td.Events)foreach(var b in bots)b.Hear(w,e);
            bool ba=false,ra=false;for(int i=0;i<3;i++){ba|=w.Heroes[i].IsAlive;ra|=w.Heroes[3+i].IsAlive;}
            if(!ba||!ra)return(ba?1:ra?0:.5,t);
        }
        return(.5,t);
    }
    static readonly double[] Skills={0.2,0.5,0.8};
    static (double win,double secs) Meet(string a,string b,int n,double gap)
    {
        double sum=0;long ticks=0;object l=new();
        Parallel.For(0,n,new ParallelOptions{MaxDegreeOfParallelism=4},i=>{double k=Skills[i/2%3];var (s,t)=i%2==0?Fight(a,b,i/2+1+700000,k,gap):Fight(b,a,i/2+1+700000,k,gap);if(i%2==1)s=1-s;lock(l){sum+=s;ticks+=t;}});
        return(100*sum/n,ticks/30.0/n);
    }
    public static void Main(string[] a)
    {
        int n=int.Parse(a[1]);
        if(a[0]=="duels") foreach(var p in new[]{"JB","JK","BK"}){var m=Meet(p[..1],p[1..],n,9);Console.WriteLine($"DUEL level {Level} {p[0]} beats {p[1]}: {m.win:0.0} ({m.secs:0.0} s)");}
        if(a[0]=="mix")
        {
            const string H="JBK";var W=new double[3];var C=new int[3];object l=new();
            Parallel.For(0,n,new ParallelOptions{MaxDegreeOfParallelism=4},i=>{int pair=i/2;var r=new Random(pair*31+90011);string x=string.Concat(Enumerable.Range(0,3).Select(_=>H[r.Next(3)])),y=string.Concat(Enumerable.Range(0,3).Select(_=>H[r.Next(3)]));
                double k=Skills[pair%3];var (s,_)=i%2==0?Fight(x,y,pair+700001,k,14):Fight(y,x,pair+700001,k,14);if(i%2==1)s=1-s;
                lock(l)for(int h=0;h<3;h++){int p=x.Count(c=>c==H[h]),q=y.Count(c=>c==H[h]);W[h]+=s*p+(1-s)*q;C[h]+=p+q;}});
            Console.WriteLine($"MIX level {Level} 3v3: "+string.Join(" ",H.Select((c,h)=>$"{c} {100*W[h]/C[h]:0.0}")));
        }
        if(a[0]=="round")
        {   // first jungle round of the regular bots: when the first, second, third camp fell, and the health left
            MatchMaps.FullCrossroads.Map.MakeAll();
            foreach(var hero in HeroSheet.All)
            {
                var sheets=new[]{HeroSheet.Braum,hero,HeroSheet.Kite};var at=new List<double>[3];var hp=new List<double>[3];for(int i=0;i<3;i++){at[i]=new();hp[i]=new();}int dead=0;object l=new();
                Parallel.For(0,n,new ParallelOptions{MaxDegreeOfParallelism=4},i=>{
                    var got=new int[6];var sick=new bool[6];
                    try{WholeMatch.Play((ulong)(i+1),new BotCrewSheet("a",BotSkill.Find("regular"),sheets),new BotCrewSheet("b",BotSkill.Find("regular"),sheets),(sim,td)=>{
                        if(sim.World.Tick>200*30)throw new OperationCanceledException();
                        foreach(var d in td.Deaths){ if(d.Kind==UnitKind.Hero&&d.VictimId%3==2&&got[d.VictimId-1]<3&&!sick[d.VictimId-1]){sick[d.VictimId-1]=true;lock(l)dead++;}
                            if(d.Kind!=UnitKind.Camp)continue;var h=sim.World.FindHero(d.KillerId);if(h==null||h.Seat%3!=1||got[h.Seat]>2)continue;int g=got[h.Seat]++;lock(l){at[g].Add(sim.World.Tick/30.0);hp[g].Add(100.0*h.Hp/h.MaxHp);}}});}
                    catch(OperationCanceledException){}});
                Console.WriteLine($"ROUND {hero.Name}: "+string.Join(" | ",Enumerable.Range(0,3).Select(g=>$"camp {g+1} {at[g].DefaultIfEmpty().Average():0} s, {hp[g].DefaultIfEmpty().Average():0}% left (n {at[g].Count})"))+$" | died before the third {dead}");
            }
        }
    }
}
