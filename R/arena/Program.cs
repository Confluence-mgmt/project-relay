using Relay.Sim;
public static class P
{
    // returns blue score: 1 win .5 draw 0 loss; ticks
    public static (double s,int ticks,double hpLeft) Fight(string[] blue,string[] red,int rank,ulong seed,double skill,double gap)
    {
        var defs=new HeroDef[6]; for(int i=0;i<3;i++){defs[i]=Kits.Get(i<blue.Length?blue[i]:"J@L1");defs[3+i]=Kits.Get(i<red.Length?red[i]:"J@L1");}
        var w=new WorldState(seed,defs); var r=new Random(unchecked((int)seed*7919+17));
        for(int i=0;i<6;i++){var h=w.Heroes[i];bool on=i%3<(i<3?blue.Length:red.Length);
            if(!on){h.Hp=0;h.Position=new Vec2(-70000,30000+i*1500);continue;}
            h.Hp=h.MaxHp; if(h.Def.S.Is("hunter")){h.Y.Hunts=Forge.V("h0",0);} bool back=h.Def.Basic.ProjectileSpeedMmPerSec>0&&(i<3?blue:red).Length>1;
            h.Position=new Vec2((i<3?-1:1)*(int)(gap*500+(back?3500:0)+r.Next(600)),(i%3-((i<3?blue:red).Length-1)/2)*2500+r.Next(1200)-600);}
        var sim=new Simulation(w); var bots=Enumerable.Range(0,6).Select(i=>new Bot(i,new Random(unchecked((int)seed*131+i*977)),skill)).ToArray();
        var cmds=new List<StampedCommand>();int t=0;
        for(;t<90*30;t++)
        {
            cmds.Clear(); foreach(var b in bots)b.Think(w,cmds);
            var td=sim.Step(cmds.ToArray()); Rules095.Upkeep(w);
            foreach(var e in td.Events)foreach(var b in bots)b.Hear(w,e);
            bool ba=false,ra=false;for(int i=0;i<3;i++){ba|=w.Heroes[i].IsAlive;ra|=w.Heroes[3+i].IsAlive;}
            if(!ba||!ra)return(ba?1:ra?0:.5,t,M(w));
        }
        double hb=0,hr=0;for(int i=0;i<3;i++){hb+=(double)w.Heroes[i].Hp/w.Heroes[i].MaxHp;hr+=(double)w.Heroes[3+i].Hp/w.Heroes[3+i].MaxHp;}
        return(.5,t,M(w));
    }
    static double M(WorldState w){double hb=0;for(int i=0;i<3;i++){hb+=(double)w.Heroes[i].Hp/w.Heroes[i].MaxHp;hb-=(double)w.Heroes[3+i].Hp/w.Heroes[3+i].MaxHp;}return hb*100;}
    // win share of a against b, both sides
    public static (double win,double secs,double draws,double m) Meet(string[] a,string[] b,int rank,int n,double skill,double gap=9)
    {
        double sum=0,mm=0;long ticks=0;int dr=0;object l=new();
        Parallel.For(0,n,new ParallelOptions{MaxDegreeOfParallelism=4},i=>{var (s,t,mg)=i%2==0?Fight(a,b,rank,(ulong)(i/2+1+Forge.V("seed",0)),skill,gap):Fight(b,a,rank,(ulong)(i/2+1+Forge.V("seed",0)),skill,gap);if(i%2==1){s=1-s;mg=-mg;}lock(l){sum+=s;mm+=mg;ticks+=t;if(s==.5)dr++;}});
        return(sum/n,ticks/30.0/n,(double)dr/n,mm/n);
    }
    static void Table(string[] rows,string[] cols,int rank,int n,double[] skills,double gap)
    {
        Console.WriteLine($"-- rank {rank} n {n} skills {string.Join("/",skills)}: row's wins in 100 (seconds)");
        Console.WriteLine("".PadRight(34)+string.Join("",cols.Select(c=>c.PadLeft(18))));
        foreach(var a in rows)Console.WriteLine(a.PadRight(34)+string.Join("",cols.Select(c=>{var ms=skills.Select(k=>Meet(a.Split('&'),c.Split('&'),rank,n,k,gap)).ToArray();var m=(win:ms.Average(x=>x.win),secs:ms.Average(x=>x.secs),draws:ms.Average(x=>x.draws),m:ms.Average(x=>x.m));return $"{m.win*100:0} {m.m:+0;-0} ({m.secs:0}{(m.draws>.02?$" d{m.draws*100:0}":"")})".PadLeft(18);})));
    }
    static void Burst()
    {
        if(Forge.V("worst",0)>0){ foreach(var (a,b) in new[]{("J.kill@L10#b.haste,ambush,deadeye,cloak,giant","K.hunter@L10#b.as"),("J.kill@L10#b.haste,ambush,deadeye,cloak,giant","K.hunter@L9#b.as"),("J.kill@L10#b.haste,ambush,giant,cloak,deadeye,sash","K.longbow@L10#b.as,deadeye,storm"),("J.kill@L8#b.haste,ambush,giant","K.hunter@L8#b.as"),("J.kill@L6#b.haste,ambush","K.hunter@L6#b.as"),("J.kill@L6#ambush,b.haste","K.hunter@L5#b.as"),("J.kill@L3#p.ad,p.ms","K@L3#p.as")})One(a,b,0); return; }
        foreach(int m in new[]{6,10,15})foreach(var foe in new[]{"K.hunter/speed","K.longbow/far","J.kill/burst","J.iron/bruiser","B.warrior/war"})One("J.kill/burst@"+m,foe+"@"+m,m);
    }
    static void One(string mine,string foe,int m)
    { foreach(int buff in new[]{0,2000,4000})foreach(bool r in new[]{false,true})
        {
            var w=new WorldState(5,new[]{Kits.Get(mine),Kits.Get("J@L1"),Kits.Get("J@L1"),Kits.Get(foe),Kits.Get("J@L1"),Kits.Get("J@L1")});w.Tick=9000;
            foreach(var h in w.Heroes)if(h.Seat%3!=0){h.Hp=0;h.Position=new Vec2(-70000,30000+h.Seat*1500);} var me=w.Heroes[0];var f=w.Heroes[3];me.Hp=me.MaxHp;f.Hp=f.MaxHp;me.Position=new Vec2(0,0);f.Position=new Vec2(1800,0);
            if(buff>0)me.DamageBuff=new DamageBuff(buff,9300); var sim=new Simulation(w);int seq=0,start=f.Hp,first=0,dead=0;
            for(int t=0;t<90&&dead==0;t++){var c=new List<StampedCommand>(); if(t==0)c.Add(new(w.Tick,new Command(0,++seq,0,Verb.CastQ,0,1000,0))); if(t==46&&r)c.Add(new(w.Tick,new Command(0,++seq,0,Verb.CastR,0,1000,0))); sim.Step(c.ToArray()); if(first==0&&f.Hp<start)first=t; if(f.Hp<=0)dead=t;}
            Console.WriteLine($"BURST {mine} on {foe}, block bonus {buff/100}%, {(r?"Q and R":"Q alone")}: {start} -> {Math.Max(0,f.Hp)} ({100*(start-Math.Max(0,f.Hp))/start}%) first hit tick {first}, dead tick {dead}");
        }
    }
    static string[] Ex(string s){var q=s.Split('|');return q[0].Split(',').Select(x=>q.Length>1?x+q[1]:x).ToArray();}
    static void Teams(string[] a)
    {   // teams n skills rank Jlist Blist Klist gap
        int n=int.Parse(a[1]);var skills=a[2].Split(',').Select(double.Parse).ToArray();int rank=int.Parse(a[3]);
        var L=new[]{Ex(a[4]),Ex(a[5]),Ex(a[6])};double gap=a.Length>7?double.Parse(a[7]):14;
        int[] off={0,L[0].Length,L[0].Length+L[1].Length};int N=off[2]+L[2].Length;var names=L.SelectMany(x=>x).ToArray();var sn=names.Select((z,i)=>z.Split('@')[0].Length>13?z.Substring(0,11)+"~"+i:z.Split('@')[0]).ToArray();
        var W=new double[N,N];var C=new int[N,N];var S=new double[N,N];var SC=new int[N,N];long tt=0;int dr=0;object l=new();
        Parallel.For(0,n,new ParallelOptions{MaxDegreeOfParallelism=4},i=>{int pair=i/2;var r=new Random(unchecked(pair*31+7+Forge.V("seed",0)));var x=new int[3];var y=new int[3];for(int h=0;h<3;h++){x[h]=r.Next(L[h].Length);y[h]=r.Next(L[h].Length);}
            var A=new[]{L[1][x[1]],L[0][x[0]],L[2][x[2]]};var B=new[]{L[1][y[1]],L[0][y[0]],L[2][y[2]]};double sk=skills[pair%skills.Length];
            var (s,t,_)=i%2==0?Fight(A,B,rank,(ulong)(pair+1+Forge.V("seed",0)),sk,gap):Fight(B,A,rank,(ulong)(pair+1+Forge.V("seed",0)),sk,gap);if(i%2==1)s=1-s;
            lock(l){tt+=t;if(s==.5)dr++;for(int h=0;h<3;h++)for(int k=0;k<3;k++){int p=off[h]+x[h],q=off[k]+y[k];W[p,q]+=s;C[p,q]++;W[q,p]+=1-s;C[q,p]++;
                int q2=off[k]+x[k],p2=off[h]+y[h],q3=off[k]+y[k];S[p,q2]+=s;SC[p,q2]++;S[p2,q3]+=1-s;SC[p2,q3]++;}}});
        Console.WriteLine($"-- 3v3 rank {rank} n {n} secs {tt/30.0/n:0} draws {100.0*dr/n:0.0}: wins in 100 of the team with the row's tree. Left: alone, then against, then together with");
        Console.WriteLine("".PadRight(40)+"all".PadLeft(6)+string.Join("",sn.Select(c=>("v "+c).PadLeft(15)))+string.Join("",sn.Select(c=>("+ "+c).PadLeft(15))));
        for(int p=0;p<N;p++)Console.WriteLine(names[p].PadRight(40)+$"{100*S[p,p]/SC[p,p]:0.0}".PadLeft(6)+string.Join("",Enumerable.Range(0,N).Select(q=>$"{100*W[p,q]/C[p,q]:0}".PadLeft(15)))+string.Join("",Enumerable.Range(0,N).Select(q=>(SC[p,q]==0?"":$"{100*S[p,q]/SC[p,q]:0}").PadLeft(15))));
    }
    // every team of three out of these, against every other, both sides. For each hero: how often a side with him wins, by how many of him it has
    static void Mix(int n,double[] skills,int rank,string[] h)
    {
        var W=new double[3,4];var C=new int[3,4];var one=new double[3];var oc=new int[3];object l=new();
        Parallel.For(0,n,new ParallelOptions{MaxDegreeOfParallelism=4},i=>{int pair=i/2;var r=new Random(pair*31+11);var x=new int[3];var y=new int[3];for(int k=0;k<3;k++){x[k]=r.Next(3);y[k]=r.Next(3);}
            var A=x.Select(k=>h[k]).ToArray();var B=y.Select(k=>h[k]).ToArray();double sk=skills[pair%skills.Length];
            var (s,_,_)=i%2==0?Fight(A,B,rank,(ulong)(pair+1+Forge.V("seed",0)),sk,14):Fight(B,A,rank,(ulong)(pair+1+Forge.V("seed",0)),sk,14);if(i%2==1)s=1-s;
            lock(l)for(int k=0;k<3;k++){int a=x.Count(z=>z==k),b=y.Count(z=>z==k);W[k,a]+=s;C[k,a]++;W[k,b]+=1-s;C[k,b]++;}});
        Console.WriteLine($"-- 3v3 any mix, rank {rank}, {n} fights: wins in 100 of a team with 0/1/2/3 of him | average over his seats");
        for(int k=0;k<3;k++){double w=0;int c=0;for(int a=1;a<4;a++){w+=W[k,a]*a;c+=C[k,a]*a;}Console.WriteLine(h[k].PadRight(24)+string.Join("",Enumerable.Range(0,4).Select(a=>$"{100*W[k,a]/C[k,a]:0.0}".PadLeft(8)))+$"   | {100*w/c:0.0}");}
        // the usual team of one each against one in which this one takes the place of that one
        for(int k=0;k<3;k++)for(int d=0;d<3;d++){if(k==d)continue;var T=new[]{h[0],h[1],h[2]};var U=T.Select((z,q)=>q==d?h[k]:z).ToArray();var m=skills.Select(z=>Meet(U,T,rank,n/20,z,14).win).Average();Console.WriteLine($"one each, but {h[k]} instead of {h[d]}: {100*m:0.0}");}
    }
    public static void Main(string[] a)
    {
        var kn=Environment.GetEnvironmentVariable("K"); if(!string.IsNullOrEmpty(kn))foreach(var kv in kn.Split(';')){var x=kv.Split('=');Forge.K[x[0]]=int.Parse(x[1]);}
        if(a[0]=="vs"){var sk=a[2].Split(',').Select(double.Parse).ToArray();int nn=int.Parse(a[1]);foreach(var l in a.Skip(4)){var q=l.Split('/');var A=q[0].Split(',');var B=q[1].Split(',');Console.WriteLine($"{l}: {100*sk.Select(z=>Meet(A,B,int.Parse(a[3]),nn,z,14).win).Average():0.0}");}return;}
        if(a[0]=="item")
        {   // item n skills level hero baseitems : swap value of each full item for hero, in duels against J,B,K base and in 3v3
            int nn=int.Parse(a[1]);var sk=a[2].Split(',').Select(double.Parse).ToArray();string lv=a[3],h=a[4],bas=a[5];
            string me(string x)=>h+"@L"+lv+"#"+x+(bas==""?"":","+bas); string who(string g)=>g+"@L"+lv+"#"+a[6].Split('/')["JBK".IndexOf(g[0])];
            foreach(var it in a[7].Split(',')){ string mm=me(it);
              var du=new[]{"J","B","K"}.Select(g=>100*sk.Select(z=>Meet(new[]{mm},new[]{who(g)},0,nn,z,9).win).Average()).ToArray();
              var T0=new[]{who("B"),who("J"),who("K")}; var U=T0.Select(z=>z[0]==h[0]?mm:z).ToArray(); double tt=100*sk.Select(z=>Meet(U,T0,0,nn*3,z,14).win).Average();
              Console.WriteLine($"{h,-10} {it,-10} duels {string.Join(" ",du.Select(x=>$"{x,4:0}"))}  avg {du.Average():0}   3v3 {tt:0}"); }
            return; }
        if(a[0]=="burst"){Burst();return;}
        if(a[0]=="mix"){Mix(int.Parse(a[1]),a[2].Split(',').Select(double.Parse).ToArray(),int.Parse(a[3]),a[4].Split(','));return;}
        if(a[0]=="team"){Teams(a);return;}
        int n=int.Parse(a[0]);double[] skills=a[1].Split(',').Select(double.Parse).ToArray();int rank=int.Parse(a[2]);
        Table(Ex(a[3]),Ex(a[4]),rank,n,skills,a.Length>5?double.Parse(a[5]):9);
    }
}
