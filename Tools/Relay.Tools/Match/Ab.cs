using System; using System.Linq; using System.Threading.Tasks; using Relay.Sim; using Relay.Content;
namespace Relay.Tools { public sealed class AbCommand : ICliCommand { public string Name=>"ab"; public string Help=>""; 
 public int Run(string[] a){ MatchMaps.FullCrossroads.Map.MakeAll(); int n=int.Parse(a[0]); int bas=int.Parse(a[1]); var skill=BotSkill.Find(a[2])!;
  foreach(var v in a.Skip(3).Select(int.Parse)){ var r=MatchReport.Play(n,7000,skill.V(v),skill.V(bas)); int dec=r.Count(x=>x.Winner!=null), w=r.Count(x=>x.Winner is Team t&&x.Crews[(int)t].Name=="a");
   var self=MatchReport.Play(n,9000,skill.V(v),skill.V(v)); var l=self.Select(x=>x.Ticks).OrderBy(x=>x).ToArray();
   Console.WriteLine($"variant {v} v {bas}: wins {100.0*w/dec:0}% of {dec} | against itself: core {self.Count(x=>x.CoreFell)*100/n}%, half over {l[n/2]/1800.0:0.0}, gates {self.Average(x=>x.Gates.Count):0.0}, first gate median {self.Where(x=>x.Gates.Count>0).Select(x=>x.Gates[0].Tick/1800.0).OrderBy(x=>x).Skip(self.Count(x=>x.Gates.Count>0)/2).FirstOrDefault():0.0} in {self.Count(x=>x.Gates.Count>0)*100/n}%, kills {self.Average(x=>x.Kills.Sum()):0.0}, rank lead 8 wins {100*self.Count(x=>x.Ranks.Count>9&&x.RankLead(8)*(x.Winner==Team.Blue?1:-1)>0)/Math.Max(1,self.Count(x=>x.Ranks.Count>9&&x.RankLead(8)!=0))}%"); }
  return 0; } } }
