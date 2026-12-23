using Relay.Sim;
public static class Kits
{
    // who/build@minute  or  who@Llevel#items
    public static readonly Dictionary<string,string[]> Builds=new(){
      ["none"]=new string[0],
      ["spikes"]="b.haste,p.ad,p.ad,p.ad,p.ad,p.ad".Split(','), ["ambspikes"]="b.haste,ambush,p.ad,p.ad,p.ad,p.ad".Split(','), ["spikes5n"]="p.ad,p.ad,p.ad,p.ad,p.ad,p.ms".Split(','),
      ["hearts"]="b.armor,p.hp,p.hp,p.hp,p.hp,p.hp".Split(','), ["nethearts"]="b.armor,nettle,p.hp,p.hp,p.hp,p.hp".Split(','), ["netmix"]="b.armor,nettle,p.hp,p.hp,p.ar,p.ar".Split(','), ["mix"]="b.armor,p.hp,p.hp,p.ar,p.ar,p.ad".Split(','),
      ["pbraum"]="b.armor,p.ar,p.hp,p.hp,p.hp,p.ar".Split(','), ["pwar"]="b.haste,p.ad,p.hp,p.ad,p.hp,p.hp".Split(','), ["piron"]="b.armor,p.ad,p.hp,p.ar,p.hp,p.hp".Split(','), ["pkill"]="b.haste,p.ad,p.ad,p.leth,p.ad,p.ad".Split(','), ["pkite"]="b.as,p.as,p.ad,p.ad,p.ad,p.as".Split(','), ["plong"]="b.as,p.ad,p.crit,p.ad,p.ad,p.crit".Split(','),
      ["kspikes"]="b.as,p.ad,p.ad,p.ad,p.ad,p.ad".Split(','), ["dspikes"]="b.as,deadeye,p.ad,p.ad,p.ad,p.ad".Split(','), ["kmix"]="b.as,p.ad,p.ad,p.as,p.as,p.ad".Split(','), ["warspikes"]="b.haste,p.ad,p.ad,p.hp,p.hp,p.ad".Split(','), ["wargrudge"]="b.haste,grudge,p.ad,p.ad,p.hp,p.hp".Split(','),
      ["crit"]="b.as,deadeye,storm,giant,thread".Split(','), ["burst"]="b.haste,ambush,deadeye,cloak,giant".Split(','),["antitank"]="b.haste,giant,rust,deadeye,ambush".Split(','),
      ["ad"]="b.haste,grudge,giant,cloak,rust".Split(','),
      ["bruiser"]="b.armor,grudge,sash,nettle,hush".Split(','), ["iron"]="b.armor,nettle,grudge,hush,heart".Split(','),
      ["counter"]="b.haste,counter,grudge,sash,rust".Split(','),
      ["tank"]="b.armor,nettle,heart,hush,banner".Split(','), ["tankmr"]="b.mr,hush,heart,nettle,banner".Split(','),
      ["war"]="b.haste,grudge,sash,rust,counter".Split(','),
      ["speed"]="b.as,storm,deadeye,thread,giant".Split(','), ["far"]="b.as,deadeye,giant,storm,thread".Split(','), ["life"]="b.as,thread,storm,deadeye,giant".Split(','),["safe"]="b.armor,storm,sash,thread,deadeye".Split(','),
    };
    static string[] Of(string n)=>Builds.TryGetValue(n,out var b)?b:n.Split('+');
    public static (int level,int gold) At(int m)=>m switch{1=>(1,200),3=>(3,750),6=>(6,1370),10=>(8,2230),15=>(10,3300),_=>throw new Exception()};
    public static List<string> Buy(string[] plan,int gold)
    {
        var bag=new List<string>();
        foreach(var id in plan){var it=Forge.Items[id]; if(gold>=it.Cost){gold-=it.Cost;bag.Add(id);continue;} foreach(var p in it.Parts)if(gold>=200){gold-=200;bag.Add(p);} break;}
        return bag;
    }
    static readonly Dictionary<string,HeroDef> all=new();
    public static HeroDef Get(string n){lock(all){if(all.TryGetValue(n,out var d))return d;
        if(n.Contains('@')&&n.Contains("@L"))return all[n]=Forge.Get(n.Replace("@L","@"));
        var a=n.Split('@');int m=int.Parse(a[1]);var b=a[0].Split('/');var (lv,g)=At(m); return all[n]=Forge.Get(Forge.Key(b[0],lv,Buy(Of(b.Length>1?b[1]:"none"),g)));}}
}
