using System;
using System.Globalization;
using System.IO;
using System.Linq;
using Relay.Sim;

namespace Relay.Tools.Playtest
{
    /// <summary>Asks what a player with ten years of League would ask (docs/design/PLAYTEST.md). Exit code 0: it ran, whatever it found. 2: wrong use.</summary>
    public sealed class PlaytestCommand : ICliCommand
    {
        private const int Fine = 0, WrongUse = 2, Most = 2_000;
        private readonly TextWriter _out;

        public PlaytestCommand() : this(Console.Out) { }

        public PlaytestCommand(TextWriter output) => _out = output;

        public string Name => "playtest";
        public string Help => "[<matches of each kind>] | judge <sheet> | watch <kind of match> <seed> <out.replay>  plays as an average person and says what feels wrong";

        public int Run(string[] args)
        {
            var data = PlaytestData.Load(Matrix.Known.Root());
            if (args.Length == 0) return Play(data, 40);
            if (args.Length == 1 && int.TryParse(args[0], NumberStyles.None, CultureInfo.InvariantCulture, out int count) && count is >= 1 and <= Most) return Play(data, count);
            if (args.Length == 2 && args[0] == "judge" && File.Exists(args[1]))
            {
                _out.Write(PlaytestPage.Write(Sheet.Read(File.ReadAllLines(args[1])), data));
                return Fine;
            }
            if (args.Length == 4 && args[0] == "watch" && int.TryParse(args[2], NumberStyles.None, CultureInfo.InvariantCulture, out int seed)
                && Table.All(HeroSheet.All).FirstOrDefault(t => t.Name == args[1]) is Table table)
            {
                table.Play(seed, new PersonProfile(), recorder => File.WriteAllBytes(args[3], recorder.ToReplay().ToBytes()));
                _out.WriteLine($"written to {args[3]}. To see it: relay-tools replay-page {args[3]} match.html");
                return Fine;
            }
            if (args.Length >= 3 && args[0] == "dbg") { int n = int.Parse(args[1]); foreach (string what in args.Skip(2)) {
                if (what.Contains(':')) { var ab = what.Split(':'); BotSkill A = BotSkill.Find(ab[0])!, B = BotSkill.Find(ab[1])!; var h = HeroSheet.Three("jinwoo,braum,kite"); var rs2 = MatchReport.Play(n, 5000, A, B, h, h); int w = rs2.Count(r => r.Winner is Team t && r.Crews[(int)t].Name == "a");
                    _out.WriteLine($"{what,-18} {100.0 * w / n:0}% | takedowns {rs2.Average(r => r.Takedowns.Sum()):0.0} len {rs2.Average(r => r.Ticks / 1800.0):0.0} core {rs2.Count(r => r.CoreFell) * 100 / n}%"); continue; }
                foreach (var t0 in Table.All(HeroSheet.All).Where(t => t.Name.StartsWith(what, StringComparison.Ordinal))) { var rs = new FeelRecord[n]; System.Threading.Tasks.Parallel.For(0, n, k => rs[k] = t0.Play(9800 + k, new PersonProfile()));
                double S(Func<FeelRecord, int, double> f) => rs.Average(r => t0.People.Average(s => f(r, s))); double B(Func<FeelRecord, int, double> f) => rs.Average(r => Enumerable.Range(3, 3).Average(s => f(r, s)));
                _out.WriteLine($"{t0.Name,-24} win {rs.Count(r => r.Winner == Team.Blue) * 100 / n}% | K {S((r, s) => r.Kills[s]):0.0} D {S((r, s) => r.DeathsOf(s)):0.0} foes K {B((r, s) => r.Kills[s]):0.0} D {B((r, s) => r.DeathsOf(s)):0.0} | lh {S((r, s) => r.LastHits[s] * 1800.0 / r.Ticks):0.0} foes {B((r, s) => r.LastHits[s] * 1800.0 / r.Ticks):0.0} | gold5 {S((r, s) => r.Gold[Math.Min(5, r.Gold.Count - 1)][s]):0} foes {B((r, s) => r.Gold[Math.Min(5, r.Gold.Count - 1)][s]):0} | len {rs.Average(r => r.Ticks / 1800.0):0.0}"); } } return 0; }
            _out.WriteLine($"usage: relay-tools {Name} {Help}");
            _out.WriteLine($"kinds of match: {string.Join(", ", Table.All(HeroSheet.All).Select(t => t.Name))}");
            return WrongUse;
        }

        private int Play(PlaytestData data, int count)
        {
            var sheet = Measure(data, count);
            _out.Write(PlaytestPage.Write(sheet, data));
            _out.WriteLine();
            _out.WriteLine("SHEET");
            foreach (string line in sheet.Lines()) _out.WriteLine(line);
            return Fine;
        }

        public static Sheet Measure(PlaytestData data, int count, int seed = 9_800)
        {
            var sheet = new Sheet { Rules = RulesVersion.Current };
            var person = new PersonProfile();
            ButtonBench.Measure(sheet, HeroSheet.All, data, person);
            MatchBench.Measure(sheet, HeroSheet.All, person, count, seed);
            return sheet;
        }
    }
}
