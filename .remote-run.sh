cat > Tools/Relay.Tools/Playtest/SeatCommand.cs <<"EOFX"
using System; using System.Collections.Generic; using System.Linq; using Relay.Sim;
namespace Relay.Tools { public sealed class SeatCommand : ICliCommand { public string Name=>"seat"; public string Help=>""; public int Run(string[] a) {
 var skill = BotSkill.Find("regular")!;
 for (int i = 0; i < 8; i++) { var x=new BotCrewSheet("a",skill); var y=new BotCrewSheet("b",skill); var hits=new int[6,17]; var smith=new int[6,17];
  Relay.Content.MatchMaps.FullCrossroads.Map.MakeAll();
  var r = WholeMatch.Play((ulong)(6600+i), i%2==0?x:y, i%2==0?y:x, (sim, t) => { foreach (var d in t.Deaths) if (LaneNumbers.IsMinion(d.Kind) && EntityIds.IsHero(d.KillerId)) hits[d.KillerId-1, sim.World.Tick/1800]++; });
  Console.WriteLine($"seed {6600+i} " + string.Join(" ", new[]{0,2,3,5}.Select(s=>$"{r.LastHits[s]*27000/r.Ticks}")));
  foreach (int s in new[]{0,2,3,5}) if (r.LastHits[s] < 2*(r.Ticks/1800)+4) Console.WriteLine($"  seat {s}: by minute {string.Join(",", Enumerable.Range(0,16).Select(m=>hits[s,m]))}, deaths {r.Deaths[s]}, {string.Join(" ", r.Modes[s].OrderByDescending(m=>m.Value).Select(m=>m.Key+" "+m.Value/30+"s"))} | foe of the lane {r.LastHits[(s+3)%6]}"); }
 return 0; } } }
EOFX
run() { dotnet build Tools/Relay.Tools -c Release --nologo -v q 2>&1 | grep -E "error" | sort -u | head -5; dotnet run --no-build -c Release --project Tools/Relay.Tools -- seat; }
run; git fetch -q --depth 1 origin main; rm -rf Game; git checkout FETCH_HEAD -- Game; echo main; run
