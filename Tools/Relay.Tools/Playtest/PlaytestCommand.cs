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
            if (args.Length == 3 && args[0] == "dbg") { int n = int.Parse(args[2]); foreach (var t0 in Table.All(HeroSheet.All).Where(t => t.Name.StartsWith(args[1]))) foreach (var pr in new[] { new PersonProfile(), PersonProfile.Machine }) { var rs = new FeelRecord[n]; System.Threading.Tasks.Parallel.For(0, n, k => rs[k] = t0.Play(9800 + k, pr));
                double S(Func<FeelRecord, int, double> f) => rs.Average(r => t0.People.Average(s => f(r, s))); double B(Func<FeelRecord, int, double> f) => rs.Average(r => Enumerable.Range(3, 3).Average(s => f(r, s)));
                _out.WriteLine($"{t0.Name,-24} {(pr.MouseB == 0 ? "machine" : "person")} win {rs.Count(r => r.Winner == Team.Blue)}/{n} | K {S((r, s) => r.Kills[s]):0.0} D {S((r, s) => r.DeathsOf(s)):0.0} foes K {B((r, s) => r.Kills[s]):0.0} D {B((r, s) => r.DeathsOf(s)):0.0} | lh/min {S((r, s) => r.LastHits[s] * 1800.0 / r.Ticks):0.0} foes {B((r, s) => r.LastHits[s] * 1800.0 / r.Ticks):0.0} | gold5 {S((r, s) => r.Gold[Math.Min(5, r.Gold.Count - 1)][s]):0} foes {B((r, s) => r.Gold[Math.Min(5, r.Gold.Count - 1)][s]):0} | len {rs.Average(r => r.Ticks / 1800.0):0.0} press {S((r, s) => r.Presses[s]):0} dead {S((r, s) => r.DeadPresses[s]):0} foes {B((r, s) => r.Presses[s]):0}/{B((r, s) => r.DeadPresses[s]):0}"); } return 0; }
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
