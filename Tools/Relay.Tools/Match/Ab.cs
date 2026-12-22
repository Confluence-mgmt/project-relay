using System; using System.Linq; using Relay.Sim; using Relay.Content;
namespace Relay.Tools { public sealed class AbCommand : ICliCommand { public string Name=>"ab"; public string Help=>""; 
 public int Run(string[] a){ MatchMaps.FullCrossroads.Map.MakeAll(); int n=int.Parse(a[0]);
  void One(BotSkill x, BotSkill y){ var r=MatchReport.Play(n,7000,x,y); int dec=r.Count(m=>m.Winner!=null), w=r.Count(m=>m.Winner is Team t&&m.Crews[(int)t].Name=="a"); var l=r.Select(m=>m.Ticks).OrderBy(t=>t).ToArray();
   Console.WriteLine($"{x} v {y}: wins {100*w/dec}% | core {100*r.Count(m=>m.CoreFell)/n}%, a quarter over {l[n/4]/1800.0:0.0}, half {l[n/2]/1800.0:0.0}, gates {r.Average(m=>m.Gates.Count):0.0}, more ranks at 8 wins {100*r.Count(m=>m.Ranks.Count>9&&m.RankLead(8)*(m.Winner==Team.Blue?1:-1)>0)/Math.Max(1,r.Count(m=>m.Ranks.Count>9&&m.RankLead(8)!=0))}%"); }
  var b=BotSkill.Beginner; var g=BotSkill.Regular; var s=BotSkill.Strong;
  foreach(int v in new[]{0,2,4}){ One(s.V(v),b); One(g.V(v),g); One(g.V(v),g.V(v)); } return 0; } } }
