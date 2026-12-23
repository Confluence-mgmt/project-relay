cat > Tools/Relay.Tools/Playtest/LhCommand.cs <<"EOFX"
using System; using System.Linq; using Relay.Sim;
namespace Relay.Tools { public sealed class LhCommand : ICliCommand { public string Name=>"lh"; public string Help=>""; public int Run(string[] a) {
 var skill = BotSkill.Find(a[0])!; 
 var r = MatchReport.Play(400, ulong.Parse(a[1]), skill, skill);
 var lanes = r.SelectMany(m => new[]{0,2,3,5}.Select(s => (m.Seed, s, Rate: m.LastHits[s]*27000.0/m.Ticks, Deaths: m.Deaths[s], Smith: m.Modes[s].GetValueOrDefault("SmithMode")/30))).OrderBy(x=>x.Rate).ToArray();
 Console.WriteLine($"{a[0]}: lanes {lanes.Length}, mean {lanes.Average(x=>x.Rate):0.0}, 1% {lanes[lanes.Length/100].Rate:0.0}, below 30: {lanes.Count(x=>x.Rate<30)}; worst {string.Join(" | ", lanes.Take(8).Select(x=>$"seed {x.Seed} seat {x.s}: {x.Rate:0.0}, deaths {x.Deaths}, smith {x.Smith} s"))}"); return 0; } } }
EOFX
sed -i '1i using System.Collections.Generic;' Tools/Relay.Tools/Playtest/LhCommand.cs
run() { dotnet build Tools/Relay.Tools -c Release --nologo -v q 2>&1 | grep -E "error" | sort -u | head -5; for l in regular; do for f in 170000 6600; do dotnet run --no-build -c Release --project Tools/Relay.Tools -- lh $l $f; done; done; }
echo now; run
git fetch -q --depth 1 origin main; rm -rf Game; git checkout FETCH_HEAD -- Game; echo main; run
