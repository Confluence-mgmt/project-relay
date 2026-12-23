using Relay.Sim;
public static class Kits
{
    // who/build@minute  or  who@Llevel#items
    public static readonly Dictionary<string,string[]> Builds=new(){
      ["none"]=new string[0],
      ["mauls"]="b.haste,m.maul,m.maul,m.maul,m.maul,m.maul".Split(','), ["bigh"]="b.armor,m.heart,m.heart,m.heart,m.heart,m.heart".Split(','), ["axes"]="b.armor,m.axe,m.axe,m.axe,m.axe,m.axe".Split(','), ["coat"]="b.armor,m.ring,m.heart,m.ring,m.heart,m.heart".Split(','), ["kmaul"]="b.as,m.maul,m.maul,m.maul,m.maul,m.maul".Split(','), ["ktwin"]="b.as,m.twin,m.maul,m.twin,m.maul,m.maul".Split(','), ["spikes"]="b.haste,p.ad,p.ad,p.ad,p.ad,p.ad".Split(','), ["ambspikes"]="b.haste,ambush,p.ad,p.ad,p.ad,p.ad".Split(','), ["spikes5n"]="p.ad,p.ad,p.ad,p.ad,p.ad,p.ms".Split(','),
      ["hearts"]="b.armor,p.hp,p.hp,p.hp,p.hp,p.hp".Split(','), ["nethearts"]="b.armor,nettle,p.hp,p.hp,p.hp,p.hp".Split(','), ["netmix"]="b.armor,nettle,p.hp,p.hp,p.ar,p.ar".Split(','), ["mix"]="b.armor,p.hp,p.hp,p.ar,p.ar,p.ad".Split(','),
      ["pbraum"]="b.armor,p.ar,p.hp,p.hp,p.hp,p.ar".Split(','), ["pwar"]="b.haste,p.ad,p.hp,p.ad,p.hp,p.hp".Split(','), ["piron"]="b.armor,p.ad,p.hp,p.ar,p.hp,p.hp".Split(','), ["pkill"]="b.haste,p.ad,p.ad,p.leth,p.ad,p.ad".Split(','), ["pkite"]="b.as,p.as,p.ad,p.ad,p.ad,p.as".Split(','), ["plong"]="b.as,p.ad,p.crit,p.ad,p.ad,p.crit".Split(','),
      ["kspikes"]="b.as,p.ad,p.ad,p.ad,p.ad,p.ad".Split(','), ["dspikes"]="b.as,deadeye,p.ad,p.ad,p.ad,p.ad".Split(','), ["kmix"]="b.as,p.ad,p.ad,p.as,p.as,p.ad".Split(','), ["warspikes"]="b.haste,p.ad,p.ad,p.hp,p.hp,p.ad".Split(','), ["wargrudge"]="b.haste,grudge,p.ad,p.ad,p.hp,p.hp".Split(','),
      ["crit"]="b.as,deadeye,storm,giant,thread".Split(','), ["b_sash"]="ambush,b.haste,sash,cloak,giant".Split(','),["b_sasharm"]="ambush,b.armor,sash,cloak,giant".Split(','),["b_cloak"]="ambush,b.haste,cloak,giant,sash".Split(','),["b_count"]="counter,b.haste,ambush,cloak,sash".Split(','),["b_cs"]="cloak,b.haste,sash,ambush,giant".Split(','),["b_rust"]="ambush,b.haste,rust,cloak,sash".Split(','),["b_grud"]="ambush,b.armor,grudge,sash,cloak".Split(','),["burstdead"]="b.haste,ambush,deadeye,cloak,giant,sash".Split(','),["burst"]="b.haste,ambush,sash,cloak,giant,deadeye".Split(','),["antitank"]="b.haste,giant,rust,deadeye,ambush".Split(','),
      ["ad"]="b.haste,grudge,giant,cloak,rust".Split(','),
      ["bruiser"]="b.armor,sash,nettle,grudge,hush,heart".Split(','), ["iron"]="b.armor,nettle,grudge,hush,heart".Split(','),
      ["counter"]="b.haste,counter,grudge,sash,rust".Split(','),
      ["tank"]="b.armor,nettle,heart,hush,banner".Split(','), ["tankmr"]="b.mr,hush,heart,nettle,banner".Split(','),
      ["war"]="b.haste,sash,grudge,rust,counter,nettle".Split(','),
      ["speed"]="b.as,storm,deadeye,thread,giant,sash".Split(','), ["far"]="b.as,deadeye,giant,storm,thread,sash".Split(','), ["life"]="b.as,thread,storm,deadeye,giant".Split(','),["safe"]="b.armor,storm,sash,thread,deadeye".Split(','),
    };
    static string[] Of(string n)=>Builds.TryGetValue(n,out var b)?b:n.Split('+');
    public static (int level,int gold) At(int m)=>m switch{1=>(1,500),3=>(3,Forge.V("g3",2400)),6=>(6,Forge.V("g6",4270)),10=>(8,Forge.V("g10",7000)),15=>(10,Forge.V("g15",10700)),_=>throw new Exception()};
    public static List<string> Buy(string[] plan,int gold)
    {
        var bag=new List<string>();
        if(plan.All(x=>x[0]=='p'||x[0]=='m'||x[0]=='b')&&plan.Length>2){ // only parts: the same one again and again until the slots are full
            foreach(var id in plan){int had=bag.Count;var one=new List<string>();int g=gold;if(g<Forge.Items[id].Cost)break;gold-=Forge.Items[id].Cost;bag.Add(id);} return bag;}
        Forge.Shop(bag,ref gold,plan);
        return bag;
    }
    static readonly Dictionary<string,HeroDef> all=new();
    public static HeroDef Get(string n){lock(all){if(all.TryGetValue(n,out var d))return d;
        if(n.Contains('@')&&n.Contains("@L"))return all[n]=Forge.Get(n.Replace("@L","@"));
        var a=n.Split('@');int m=int.Parse(a[1]);var b=a[0].Split('/');var (lv,g)=At(m); return all[n]=Forge.Get(Forge.Key(b[0],lv,Buy(Of(b.Length>1?b[1]:"none"),g)));}}
}
