# run in a worktree: builds R/ping from its own PingDuel with tracing
mkdir -p R/ping; sed 's/Relay.Tools.csproj/Relay.Tools.csproj/' R/live/live.csproj > R/ping/ping.csproj
sed -e 's/namespace Relay.Tools$/namespace Bench/' -e 's/^using Relay.Tools.Matrix;/using Relay.Tools.Matrix; using Relay.Tools;/' -e 's/^#if DEBUG//' -e 's/^#endif//' \
 -e 's/public sealed record PingSide.*//' \
 -e 's/public int Blocks { get; internal set; }/public int Blocks { get; internal set; } public int[] Casts = new int[4]; public List<(int Tick,string What)> Log = new List<(int,string)>();/' \
 -e 's/Outcome.Blocks = host.Tally.PaidGuards(_client.Seat);/Outcome.Blocks = host.Tally.PaidGuards(_client.Seat); for (int i = 0; i < 4; i++) Outcome.Casts[i] = host.Tally.Casts(_client.Seat, (AbilitySlot)i);/' \
 -e 's/bool isOwn = happened!.SourceId == _client.HeroId;/bool isOwn = happened!.SourceId == _client.HeroId; Outcome.Log.Add(((int)happened.Tick, (isOwn ? "me " : "he ") + happened.Kind + (happened.Kind == SimEventKind.CastStarted ? " " + (AbilitySlot)happened.Amount : "")));/' \
 Tools/Relay.Tools/Ping/PingDuel.cs > R/ping/Duel.cs
cat > R/ping/Program.cs <<'C'
using Relay.Client; using Relay.Tools.Matrix; using Relay.Tools; using PingDuel = Bench.PingDuel; using PingOutcome = Bench.PingOutcome;
foreach (int ms in new[] { 80, 140 }) {
 var side = new PingSide(Roster.All[0], ms); int n = 2000;
 var ds = Enumerable.Range(1, n).AsParallel().Select(s => PingDuel.Play(side, side, (ulong)s)).ToList();
 double min = ds.Sum(d => d.Ticks) / 1800.0;
 var os = ds.SelectMany(d => new[] { d.A, d.B }).ToList();
 var big = os.SelectMany(o => o.Corrections.Where(c => c.SizeMm >= 500).Select(c => (o, c))).ToList();
 Console.WriteLine($"{ms} ms: {min:0} min, duel {min * 60 / n:0.0} s, big/min {big.Count / 2.0 / min:0.00}, casts/min {string.Join(" ", Enumerable.Range(0, 4).Select(i => (os.Sum(o => o.Casts[i]) / 2.0 / min).ToString("0.0")))}");
 string Cause((PingOutcome o, OwnCorrection c) x) { var l = x.o.Log.Where(e => e.Tick <= x.c.Tick && e.Tick > x.c.Tick - 14 && !e.What.Contains("Attack") && !e.What.Contains("Miss")).Select(e => e.What).ToList(); return l.Count == 0 ? "-" : string.Join(", ", l.TakeLast(2)); }
 foreach (var g in big.GroupBy(Cause).OrderByDescending(g => g.Count()).Take(12)) Console.WriteLine($"   {g.Count() / 2.0 / min:0.00}  {g.Key}");
}
C
export PATH=/opt/dotnet:$PATH; dotnet run --project R/ping -p:Optimize=true 2>&1 | tail -40
