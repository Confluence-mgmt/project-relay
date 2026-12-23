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

        public static Sheet Measure(PlaytestData data, int count, int seed = 75_000)
        {
            var sheet = new Sheet { Rules = RulesVersion.Current };
            var person = new PersonProfile();
            ButtonBench.Measure(sheet, HeroSheet.All, data, person);
            MatchBench.Measure(sheet, HeroSheet.All, person, count, seed);
            return sheet;
        }
    }
}
