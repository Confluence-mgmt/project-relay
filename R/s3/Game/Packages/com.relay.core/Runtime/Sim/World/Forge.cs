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
            I("p.ad",350,"",s=>{s.BonusAd+=V("p.ad.BonusAd",3);});
            I("p.hp",400,"",s=>{s.BonusHp+=V("p.hp.BonusHp",25);});
            I("p.ar",300,"",s=>{s.BonusArmor+=V("p.ar.BonusArmor",3);});
            I("p.mr",400,"",s=>{s.BonusMr+=V("p.mr.BonusMr",4);});
            I("p.ms",300,"",s=>{s.Speed+=V("p.ms.Speed",200);});
            I("p.crit",600,"",s=>{s.Crit+=V("p.crit.Crit",1_000);});
            I("p.haste",250,"",s=>{s.Haste+=V("p.haste.Haste",2);});
            I("p.ls",900,"p.ad",s=>{s.Ls+=V("p.ls.Ls",400);s.BonusAd+=V("p.ls.BonusAd",5);});
            I("p.leth",1_000,"p.ad+p.ad",s=>{s.Leth+=V("p.leth.Leth",5);s.BonusAd+=V("p.leth.BonusAd",7);});
            I("p.as",250,"",s=>{s.As+=V("p.as.As",400);});
            I("m.maul",875,"p.ad",s=>{s.BonusAd+=V("m.maul.BonusAd",8);});
            I("m.heart",900,"p.hp",s=>{s.BonusHp+=V("m.heart.BonusHp",55);});
            I("m.ring",800,"p.ar",s=>{s.BonusArmor+=V("m.ring.BonusArmor",8);});
            I("m.cloak",850,"p.mr",s=>{s.BonusMr+=V("m.cloak.BonusMr",10);});
            I("m.hammer",1_050,"p.ad+p.ad+p.haste",s=>{s.BonusAd+=V("m.hammer.BonusAd",7);s.Haste+=V("m.hammer.Haste",3);});
            I("m.axe",1_100,"p.ad+p.hp",s=>{s.BonusAd+=V("m.axe.BonusAd",6);s.BonusHp+=V("m.axe.BonusHp",35);});
            I("m.twin",700,"p.as+p.as",s=>{s.As+=V("m.twin.As",1_200);});
            I("b.armor",1_200,"p.ms+p.ar",s=>{s.Speed+=V("b.armor.Speed",400);s.BonusArmor+=V("b.armor.BonusArmor",12);});
            I("b.mr",1_250,"p.ms+p.mr",s=>{s.Speed+=V("b.mr.Speed",400);s.BonusMr+=V("b.mr.BonusMr",12);s.Ten+=V("b.mr.Ten",2_000);});
            I("b.as",1_100,"p.ms+p.as+p.as",s=>{s.Speed+=V("b.as.Speed",400);s.As+=V("b.as.As",1_400);});
            I("b.haste",900,"p.ms+p.haste",s=>{s.Speed+=V("b.haste.Speed",400);s.Haste+=V("b.haste.Haste",8);});
            I("grudge",3_000,"m.axe+p.ad+p.ad+p.hp",s=>{s.BonusAd+=V("grudge.BonusAd",14);s.BonusHp+=V("grudge.BonusHp",100);s.Has.Add("grudge");});
            I("counter",3_100,"m.hammer+m.maul+p.ad",s=>{s.BonusAd+=V("counter.BonusAd",21);s.Haste+=V("counter.Haste",8);s.Has.Add("counter");});
            I("sash",3_200,"m.axe+m.maul+p.hp",s=>{s.BonusHp+=V("sash.BonusHp",110);s.BonusAd+=V("sash.BonusAd",15);s.Has.Add("sash");});
            I("nettle",2_450,"m.ring+p.ar+p.hp+p.hp",s=>{s.BonusArmor+=V("nettle.BonusArmor",17);s.BonusHp+=V("nettle.BonusHp",65);s.Has.Add("nettle");});
            I("hush",2_900,"m.cloak+m.cloak+p.hp",s=>{s.BonusMr+=V("hush.BonusMr",25);s.BonusHp+=V("hush.BonusHp",105);s.Has.Add("hush");});
            I("heart",3_100,"m.heart+m.heart+p.hp",s=>{s.BonusHp+=V("heart.BonusHp",310);s.Has.Add("heart");});
            I("banner",2_200,"m.ring+p.mr+p.haste",s=>{s.BonusArmor+=V("banner.BonusArmor",12);s.BonusMr+=V("banner.BonusMr",12);s.Haste+=V("banner.Haste",6);s.Has.Add("banner");});
            I("storm",3_000,"m.twin+m.maul+p.as",s=>{s.As+=V("storm.As",1_800);s.BonusAd+=V("storm.BonusAd",10);s.Has.Add("storm");});
            I("deadeye",3_500,"m.maul+m.maul+p.crit",s=>{s.Crit+=V("deadeye.Crit",2_500);s.BonusAd+=V("deadeye.BonusAd",16);s.Has.Add("deadeye");s.CritDmg=Math.Max(s.CritDmg,V("deadeye.d",23000));});
            I("thread",3_400,"p.ls+m.maul+m.maul",s=>{s.Ls+=V("thread.Ls",1_000);s.BonusAd+=V("thread.BonusAd",21);s.Has.Add("thread");});
            I("giant",3_300,"p.leth+m.maul+p.ad",s=>{s.BonusAd+=V("giant.BonusAd",20);s.Pen+=V("giant.Pen",2_500);s.Has.Add("giant");});
            I("ambush",2_800,"p.leth+p.ad+p.ad",s=>{s.Leth+=V("ambush.Leth",11);s.BonusAd+=V("ambush.BonusAd",14);s.Has.Add("ambush");});
            I("cloak",3_000,"m.hammer+m.maul+p.ad",s=>{s.BonusAd+=V("cloak.BonusAd",22);s.Haste+=V("cloak.Haste",10);s.Has.Add("cloak");});
            I("rust",2_800,"m.axe+m.maul+p.hp",s=>{s.BonusAd+=V("rust.BonusAd",17);s.BonusHp+=V("rust.BonusHp",95);s.Has.Add("rust");});
        }
        public static int CostOf(string id)=>Items[id].Cost;
        public static bool Foot(string id)=>id[0]=='b'&&id[1]=='.'||id=="p.ms";
        public static bool Full(string id)=>Items[id].Cost>=2000;
        // what is owned of it, at any depth, taken out of the bag
        static int Take(List<string> bag,string id){int sum=0;var miss=new List<string>();foreach(var p in Items[id].Parts)if(bag.Remove(p))sum+=Items[p].Cost;else miss.Add(p);foreach(var p in miss)sum+=Take(bag,p);return sum;}
        static bool Buy(List<string> bag,ref int gold,string id){var left=new List<string>(bag);int cost=Items[id].Cost-Take(left,id);if(cost>gold||!Foot(id)&&left.Count(x=>!Foot(x))>=5)return false;gold-=cost;bag.Clear();bag.AddRange(left);bag.Add(id);return true;}
        static bool Step(List<string> bag,ref int gold,string id){if(Buy(bag,ref gold,id))return true;var have=new List<string>(bag);foreach(var p in Items[id].Parts){if(have.Remove(p))continue;if(Step(bag,ref gold,p))return true;}return false;}
        /// everything he can buy of this plan now. Says how many full items were finished
        public static int Shop(List<string> bag,ref int gold,IEnumerable<string> plan){int full=0;foreach(var id in plan){while(!(bag.Contains(id)||id=="p.ms"&&bag.Any(Foot))){int n=bag.Count(Full);if(!Step(bag,ref gold,id))return full;full+=bag.Count(Full)-n;}}return full;}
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
            if(kill)hp=hp*V("kill.hp",94)/100;
            if(war)hp=hp*V("war.hp",96)/100;
            if(kill)s.BonusAd=s.BonusAd*V("kill.ad",120)/100; if(iron)s.BonusAd=s.BonusAd*V("iron.ad",80)/100;
            if(van){s.DmgBp=V("van.dmg",7500);s.BonusArmor=s.BonusArmor*V("van.res",120)/100;s.BonusMr=s.BonusMr*V("van.res",120)/100; s.BonusArmor+=V("van.ar",0);s.BonusMr+=V("van.ar",0);}
            if(lon){s.As-=V("long.as",1500);}
            if(hun)hp=hp*V("hun.hp",100)/100;
            s.Hp=hp+s.BonusHp;s.Armor=ar+s.BonusArmor;s.Mr=mr+s.BonusMr;s.Ad=ad+s.BonusAd;s.Speed+=sp;
            int A(int bas,int ratio)=>bas*(100+V("abl",4)*L)/100+ratio*s.BonusAd/100;
            int cd(int t)=>(t*100+99+s.Haste)/(100+s.Haste);
            int un=s.Level>=3||V("ropen",0)>0?0:1<<28; int rl=s.Level>=9?25:s.Level>=6?12:0; // R grows on 6 and 9
            HeroDef d;
            if(s.Hero=="J"){
              int step=kill&&V("kill.fast",1)>0?7:9,first=step==7?4:5,cross=step==7?37:48,ctl=step==7?45:57;
              int jab=A(iron?V("iron.jab",42):V("kill.jab",52),25),cr=A(iron?V("iron.cross",125):kill?V("kill.cross",200):200,90);
              if(iron)cr+=V("iron.res",40)*(s.BonusArmor+s.BonusMr)/100;
              var q=new AbilityDef(cd(210),ctl,strikes:new StrikeDef(first,4,step,jab,2800,40),finisher:new StrikeDef(cross,1,0,cr,s.U("lunge")?4700:3200,40),walkingBp:10000);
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
        public int[] ChainHits=new int[7], LastHitOn={-9999,-9999,-9999,-9999,-9999,-9999,-9999}; public Dictionary<int,int> Slot=new(); public HashSet<int> Crits=new(); public CritDice Dice; public int TakedownQ=-9999, HealK, HeadsEver, GateHits, Top, KillEnd; public List<int> HeadOrder=new();
        public bool Worth; public int MendCarry; public long Dealt,Healed; public int XpTotal,Spent; public List<string> Bag=new(); public int NextBuy; public int FullItems; public List<int> DoneAt=new(); public int ShopTrips; public string Who; public int[] Kills=new int[7]; public List<int> TakeLog=new();
    }
}
