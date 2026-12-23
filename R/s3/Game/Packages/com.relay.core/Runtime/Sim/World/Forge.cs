#nullable disable
using System; using System.Collections.Generic; using System.Linq;
namespace Relay.Sim
{
    // Throwaway, T-095. Everything a hero is after level, items and spec.
    public sealed class Stats
    {
        public string Hero, Spec="", Up=""; public int Level=1, Hp, Armor, Mr, BonusArmor, BonusMr, BonusHp, Ad, BonusAd, Ap, As, Crit, CritDmg=20000, Haste, Ls, Omni, Pen, Leth, MPen, Speed, Ten, Regen=1, DmgBp=10000;
        public int BasePeriod, BaseWind; public int[] Ratio={0,0,0,0}; public bool[] Magic={false,false,false,false}; public HashSet<string> Has=new();
        public bool Is(string s)=>Spec==s; public bool U(string s)=>Up==s;
    }
    public sealed class ItemDef { public string Id; public int Cost; public string[] Parts=Array.Empty<string>(); public Action<Stats> Add; }
    public static class Forge
    {
        public static readonly Dictionary<string,int> K=new(); // knobs
        public static int V(string k,int d)=>K.TryGetValue(k,out var v)?v:d;
        public static readonly Dictionary<string,ItemDef> Items=new();
        static void I(string id,int cost,string parts,Action<Stats> add)=>Items[id]=new ItemDef{Id=id,Cost=cost,Parts=parts==""?Array.Empty<string>():parts.Split('+'),Add=add};
        static Forge()
        {
            I("p.ad",200,"",s=>s.BonusAd+=V("p.ad",6)); I("p.hp",200,"",s=>s.BonusHp+=V("p.hp",45)); I("p.ar",200,"",s=>s.BonusArmor+=V("p.ar",7)); I("p.mr",200,"",s=>s.BonusMr+=V("p.ar",7));
            I("p.as",200,"",s=>s.As+=V("p.as",800)); I("p.crit",200,"",s=>s.Crit+=800); I("p.haste",200,"",s=>s.Haste+=5); I("p.ls",200,"",s=>s.Ls+=400); I("p.leth",200,"",s=>s.Leth+=8); I("p.ms",200,"",s=>s.Speed+=200);
            I("b.armor",400,"p.ms",s=>{s.Speed+=400;s.BonusArmor+=12;}); I("b.mr",400,"p.ms",s=>{s.Speed+=400;s.BonusMr+=12;s.Ten+=2000;}); I("b.as",400,"p.ms",s=>{s.Speed+=400;s.As+=1400;}); I("b.haste",400,"p.ms",s=>{s.Speed+=400;s.Haste+=8;});
            void F(string id,string parts,Action<Stats> a)=>I(id,800,parts,s=>{a(s);s.Has.Add(id);});
            F("grudge","p.ad+p.hp",s=>{s.BonusAd+=V("grudge.ad",14);s.BonusHp+=V("grudge.hp",100);});
            F("counter","p.ad+p.haste",s=>{s.BonusAd+=V("counter.ad",20);s.Haste+=8;});
            F("sash","p.hp+p.ad",s=>{s.BonusHp+=V("sash.hp",100);s.BonusAd+=V("sash.ad",14);});
            F("nettle","p.ar+p.hp",s=>{s.BonusArmor+=V("nettle.ar",20);s.BonusHp+=V("nettle.hp",80);});
            F("hush","p.mr+p.hp",s=>{s.BonusMr+=26;s.BonusHp+=110;});
            F("heart","p.hp+p.hp",s=>{s.BonusHp+=V("heart.hp",300);});
            F("banner","p.ar+p.mr",s=>{s.BonusArmor+=16;s.BonusMr+=16;s.Haste+=8;});
            F("storm","p.as+p.ad",s=>{s.As+=V("storm.as",1800);s.BonusAd+=V("storm.ad",10);});
            F("deadeye","p.crit+p.ad",s=>{s.Crit+=V("deadeye.c",2500);s.BonusAd+=V("deadeye.ad",12);s.CritDmg=Math.Max(s.CritDmg,V("deadeye.d",23000));});
            F("thread","p.ls+p.ad",s=>{s.Ls+=V("thread.ls",1000);s.BonusAd+=V("thread.ad",20);});
            F("giant","p.ad+p.leth",s=>{s.BonusAd+=V("giant.ad",18);s.Pen+=V("giant.pen",2500);});
            F("ambush","p.leth+p.ad",s=>{s.Leth+=V("ambush.l",12);s.BonusAd+=V("ambush.ad",15);});
            F("cloak","p.ad+p.haste",s=>{s.BonusAd+=V("cloak.ad",22);s.Haste+=10;});
            F("rust","p.ad+p.hp",s=>{s.BonusAd+=V("rust.ad",18);s.BonusHp+=V("rust.hp",100);});
        }
        public static int CostOf(string id)=>Items[id].Cost;
        // hero.spec.up @level # items,with,commas
        static readonly Dictionary<string,HeroDef> cache=new();
        public static HeroDef Get(string key){lock(cache){if(cache.TryGetValue(key,out var d))return d;return cache[key]=Make(key);}}
        public static string Key(string who,int level,IEnumerable<string> items)=>who+"@"+level+"#"+string.Join(",",items.OrderBy(x=>x,StringComparer.Ordinal));
        static HeroDef Make(string key)
        {
            var a=key.Split('#');var b=a[0].Split('@');var id=b[0].Split('.');var s=new Stats{Hero=id[0],Spec=id.Length>1?id[1]:"",Up=id.Length>2?id[2]:"",Level=b.Length>1?int.Parse(b[1]):1};
            if(a.Length>1&&a[1]!="")foreach(var it in a[1].Split(','))Items[it].Add(s);
            int L=s.Level-1; int hp=0,ar=0,mr=0,ad=0,sp=0;
            switch(s.Hero){
              case "J": hp=V("J.hp",880)+V("J.hpl",38)*L; ar=25+L*3/2; mr=30+L; ad=V("J.ad",100)+3*L; s.As+=150*L; sp=5500; s.BasePeriod=30;s.BaseWind=6; s.Ratio=new[]{25,0,0,120}; s.Magic[3]=true; break;
              case "B": hp=V("B.hp",1100)+V("B.hpl",45)*L; ar=35+2*L; mr=32+L*5/4; ad=92+L*5/2; s.As+=120*L; sp=5000; s.BasePeriod=33;s.BaseWind=9; s.Ratio=new[]{70,0,0,0}; s.Magic[2]=true; s.Magic[3]=true; break;
              case "K": hp=V("K.hp",830)+V("K.hpl",33)*L; ar=18+L*5/4; mr=26+L; ad=76+L*5/2; s.As+=200*L; sp=5400; s.BasePeriod=26;s.BaseWind=6; s.Ratio=new[]{80,0,0,120}; break;
              default: throw new Exception(key);}
            bool iron=s.Is("iron"),kill=s.Is("kill"),van=s.Is("vanguard"),war=s.Is("warrior"),hun=s.Is("hunter"),lon=s.Is("longbow");
            if(kill)hp=hp*V("kill.hp",92)/100;
            if(war)hp=hp*V("war.hp",96)/100;
            if(kill)s.BonusAd=s.BonusAd*V("kill.ad",120)/100; if(iron)s.BonusAd=s.BonusAd*V("iron.ad",80)/100;
            if(van){s.DmgBp=V("van.dmg",8500);s.BonusArmor=s.BonusArmor*V("van.res",110)/100;s.BonusMr=s.BonusMr*V("van.res",110)/100; s.BonusArmor+=V("van.ar",0);s.BonusMr+=V("van.ar",0);}
            if(lon){s.As-=V("long.as",1000);}
            if(hun)hp=hp*V("hun.hp",100)/100;
            s.Hp=hp+s.BonusHp;s.Armor=ar+s.BonusArmor;s.Mr=mr+s.BonusMr;s.Ad=ad+s.BonusAd;s.Speed+=sp;
            int A(int bas,int ratio)=>bas*(100+V("abl",4)*L)/100+ratio*s.BonusAd/100;
            int cd(int t)=>(t*100+99+s.Haste)/(100+s.Haste);
            int un=s.Level>=3||V("ropen",0)>0?0:1<<28; int rl=s.Level>=9?25:s.Level>=6?12:0; // R grows on 6 and 9
            HeroDef d;
            if(s.Hero=="J"){
              int step=kill&&V("kill.fast",1)>0?7:9,first=step==7?4:5,cross=step==7?37:48,ctl=step==7?45:57;
              int jab=A(iron?V("iron.jab",46):V("kill.jab",52),25),cr=A(iron?V("iron.cross",150):kill?V("kill.cross",200):200,90);
              if(iron)cr+=V("iron.res",30)*(s.BonusArmor+s.BonusMr)/100;
              var q=new AbilityDef(cd(210),ctl,strikes:new StrikeDef(first,4,step,jab,2800,40),finisher:new StrikeDef(cross,1,0,cr,s.U("lunge")?V("lunge",4700):3200,40),walkingBp:10000);
              var w=new AbilityDef(cd(300),75,ticksBetweenCasts:8,walkingBp:5000,guard:new GuardDef(75,60,75,1000,V("J.wmax",4000),210,isHeld:true));
              var e=new AbilityDef(cd(240),7,charges:2,ticksBetweenCasts:9,dash:new DashDef(0,7,4500));
              var r=new AbilityDef(cd(1650),24,dash:new DashDef(3,9,2000,stopsAtBodies:true),shot:new ShotDef(12,A(V("J.r",200),V("J.rr",120))+V("J.r",200)*rl/100,2000,15000,18000,false,iron?V("iron.exec",1500):1500),unlockTick:un);
              d=new HeroDef(s.Hp,s.Speed,500,new BasicAttackDef(s.Ad,2000,30,6,0),q,w,e,r);
            } else if(s.Hero=="B"){
              var q=new AbilityDef(cd(180),12,strikes:new StrikeDef(6,1,0,A(155,war?V("war.ratio",90):70),3200,55,status:new HitStatus(StatusKind.Slow,2500,36),campBp:18000));
              bool brace=!war;
              var w=brace?new AbilityDef(cd(van?V("van.cd",360):300),30,walkingBp:5000,guard:new GuardDef(6,60,brace:new BraceDef(24,6500))):new AbilityDef(cd(300),0,guard:new GuardDef(6,60));
              var e=new AbilityDef(cd(360),17,dash:new DashDef(3,9,4000,hit:new DashHitDef(A(100,0)+s.BonusHp*8/100,new HitStatus(StatusKind.Stun,0,15))));
              d=new HeroDef(s.Hp,s.Speed,500,new BasicAttackDef(s.Ad,2200,33,9,0),q,w,e,null);
            } else {
              int range=lon?V("long.reach",7750):hun?V("hun.reach",6500):7000, wind=lon?9:6; s.BaseWind=wind;
              int thr=lon?13000:10000;
              var q=new AbilityDef(cd(180),12,shot:new ShotDef(6,A(145,80),1000,thr,20000,true,0,laterDamage:A(95,50),hitsMinionsAndCamps:true));
              var w=new AbilityDef(cd(330),0,guard:new GuardDef(6,60,haste:new HasteDef(2500,30)));
              var e=new AbilityDef(cd(300),13,dash:new DashDef(0,8,lon?3000:3800),nextBasic:hun||lon?null:new NextBasicDef(68,1000));
              var r=new AbilityDef(cd(1500),30,shot:new ShotDef(24,A(310,120)+310*rl/100,1000,14000,20000,false,0,hitsMinionsAndCamps:true),unlockTick:un);
              d=new HeroDef(s.Hp,s.Speed,500,new BasicAttackDef(s.Ad*(lon?V("long.ad",106):100)/100,range,26,wind,22000),q,w,e,r);
            }
            d.S=s; return d;
        }
    }
    public sealed class Dyn
    {
        public int Layers,LayersEnd,Rage,RageEnd,Grudge,GrudgeEnd,Storm,StormEnd,Crit,ChainCast,AtkCarry,Hunts,Heads,AntiHealEnd,CounterEnd,SashReady,HushReady,LastCombat=-9999,HuntsLeft,TauntHits;
        public int[] ChainHits=new int[7], LastHitOn={-9999,-9999,-9999,-9999,-9999,-9999,-9999}; public Dictionary<int,int> Slot=new(); public HashSet<int> Crits=new(); public int TakedownQ=-9999, HealK, HeadsEver, GateHits, Top, KillEnd; public List<int> HeadOrder=new();
        public int MendCarry; public long Dealt,Healed; public int XpTotal,Spent; public List<string> Bag=new(); public int NextBuy; public int FullItems; public List<int> DoneAt=new(); public int ShopTrips; public string Who; public int[] Kills=new int[7]; public List<int> TakeLog=new();
    }
}
