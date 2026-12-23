export PATH=/opt/dotnet:$HOME/.dotnet:$PATH
cat > Tests/Relay.Tools.Tests/Match/ZzCamps.cs <<'X'
using Relay.Sim; using Relay.Tools; using Xunit; using Xunit.Abstractions; using System.Linq;
namespace Relay.Tools.Tests.Match { public class ZzCamps { readonly ITestOutputHelper _o; public ZzCamps(ITestOutputHelper o) => _o = o;
 [Fact] public void N() { foreach (int from in new[] { 6_600, 71_000 }) { var all = MatchReport.Play(200, (ulong)from, BotSkill.Regular, BotSkill.Regular); var c = all.SelectMany(r => new[] { 1, 4 }.Select(s => (r.Camps[s], M: r.Ticks / 1800))).ToArray();
  _o.WriteLine($"CAMPS from {from}: average {c.Average(x => (double)x.Item1):0.00}, under 1 in 4: {c.Count(x => x.Item1 * 4 < x.M)}, under 1 in 8: {c.Count(x => x.Item1 * 8 < x.M)} of {c.Length}; fewest " + string.Join(" ", c.OrderBy(x => (double)x.Item1 / x.M).Take(5).Select(x => $"{x.Item1}/{x.M}min")) + $"; first 8 average {all.Take(8).Average(r => (r.Camps[1] + r.Camps[4]) / 2.0):0.0}"); } } } }
X
go(){ dotnet test Tests/Relay.Tools.Tests --logger "console;verbosity=detailed" --filter "FullyQualifiedName~ZzCamps" 2>&1 | grep -E "CAMPS|error CS" | sort -u | cut -c1-400; }
echo "== joined"; go
git fetch -q --depth=1 https://github.com/Confluence-mgmt/project-relay 7c64754b379061f633804f03cec25851043259a6
for f in Combat/CombatStage.cs; do git show FETCH_HEAD:Game/Packages/com.relay.core/Runtime/Sim/$f > Game/Packages/com.relay.core/Runtime/Sim/$f; done
echo "== main"; go
