using Relay.Client; using Relay.DevNet; using Relay.Server; using Relay.Sim; using Relay.Tools;
using Xunit.Abstractions;
namespace Relay.Tools.Tests
{
    public class RevSnaps
    {
        readonly ITestOutputHelper O; public RevSnaps(ITestOutputHelper o)=>O=o;
        class H { public Vec2[] P=new Vec2[2]; public ActiveCast?[] C=new ActiveCast?[2]; public int[] Hp=new int[2]; }
        [Fact] public void Run()
        {
            int duels=int.Parse(Environment.GetEnvironmentVariable("DUELS")??"20"); ulong first=ulong.Parse(Environment.GetEnvironmentVariable("FIRST")??"1");
            foreach (int rt in new[]{80,140}) {
            var cats=new SortedDictionary<string,List<int>>(); int snaps=0,corr=0; long ticks=0; var ex=new List<string>(); int ownE=0, disp=0;
            for(ulong seed=first;seed<first+(ulong)duels;seed++){
                var settings=new MatchSettings{MatchId=1,Seed=seed,PracticeKit=true,TickLimit=3600};
                var host=new MatchHost(settings); var rules=new OwnHeroRules(settings.Heroes,settings.Map?.Map);
                var ps=new List<DuelPlayer>(); var hist=new Dictionary<int,H>(); var list=new List<(int s,int T,double D,int size,Vec2 pos)>();
                int k=0; foreach(int seat in new[]{0,3}){ var (near,far)=MemoryChannel.CreatePair(new LinkConditions(rt/2,5,20),seed*100+(ulong)seat); host.Add(far);
                    var p=new DuelPlayer(new MatchClient(near,1,seat,rules),seed); int me=k++; p.Client.Own!.Corrected+=c=>{corr++; if(c.IsSnap) list.Add((me,c.Tick,p.Client.Own!.Tick,c.SizeMm,p.Client.Own!.Position));}; ps.Add(p);}
                for(long now=0;host.State!=HostState.Done&&now<240000;now+=5){ foreach(var p in ps)p.Update(now); host.Advance(now);
                    int t=host.World.Tick; if(!hist.ContainsKey(t)){var h=new H(); for(int i=0;i<2;i++){var w=host.World.Heroes[i*3]; h.P[i]=w.Position;h.C[i]=w.Cast;h.Hp[i]=w.Hp;} hist[t]=h;} }
                ticks+=2*host.World.Tick;
                H At(int t){ while(t>0&&!hist.ContainsKey(t)) t--; return hist.TryGetValue(t,out var h)?h:hist.Values.First(); }
                foreach(var kv in hist) for(int i=0;i<2;i++) if(kv.Value.C[i] is ActiveCast c&&c.Slot==AbilitySlot.E&&kv.Key==c.StartTick+7){ ownE++; if(Math.Abs((kv.Value.P[i]-At(kv.Key-1).P[i]).Length-643)>60) disp++; }
                foreach(var s in list){ snaps++; int me=s.s, foe=1-me; int end=(int)s.D+1; string cat="other"; 
                    ActiveCast? Find(int who,AbilitySlot slot){ for(int t=s.T-2;t<=end;t++) if(At(t).C[who] is ActiveCast c&&c.Slot==slot) return c; return null; }
                    var e=Find(me,AbilitySlot.E); var fe=Find(foe,AbilitySlot.E); var r=Find(me,AbilitySlot.R); var q=Find(me,AbilitySlot.Q);
                    int near=(int)(At(end).P[0]-At(end).P[1]).Length;
                    if(e is ActiveCast c1){ int land=c1.StartTick+7; int gap=(int)(At(land).P[0]-At(land).P[1]).Length; bool landed=land<=end;
                        int moved=(int)(At(land).P[me]-At(land-1).P[me]).Length; bool wasDisp=Math.Abs(moved-643)>60;
                        cat= c1.StartTick>s.T-3 && !landed? "own E, start differs" : gap<1700&&landed ? (wasDisp?"own E lands, server displaced":"own E lands, server not displaced, foe<1.7m") : c1.StartTick>s.T-3?"own E, start differs, landed far":"own E other"; if(fe!=null) cat+=" +foe E"; }
                    else if(fe!=null) cat="foe E only"; else if(r!=null) cat="own R"; else if(q!=null) cat="own Q";
                    else if (At(end).Hp[me]==0) cat="dead";
                    if(!cats.TryGetValue(cat,out var l)) cats[cat]=l=new List<int>(); l.Add(s.size);
                    if(ex.Count(x=>x.StartsWith(cat))<14&&(cat=="other"||cat=="own R")) { string tr=string.Join(" ",Enumerable.Range(s.T-6,end-s.T+7).Select(t=>$"{t}:{(At(t).P[me]-At(t-1).P[me]).Length}/{(At(t).P[foe]-At(t-1).P[foe]).Length}/{(At(t).P[0]-At(t).P[1]).Length}{(At(t).C[me]?.Slot.ToString()??"")}{(At(t).C[foe] is ActiveCast z?"f"+z.Slot:"")}")); ex.Add($"{cat} seed{seed} me{me} T{s.T} D{s.D:F1} {s.size} R{r?.StartTick} | {tr}"); }
                }
            }
            O.WriteLine($"RESULT rt{rt} duels {duels} from {first}: snaps {snaps} corr {corr} playersec {ticks/30} ownE {ownE} displaced {disp}");
            foreach(var c in cats) O.WriteLine($"RESULT   {c.Value.Count,4} {c.Key}  median {c.Value.OrderBy(x=>x).ElementAt(c.Value.Count/2)}  max {c.Value.Max()}");
            foreach(var x in ex.Where(_=>rt==140)) O.WriteLine("RESULT EX "+x);
            }
        }
    }
}
