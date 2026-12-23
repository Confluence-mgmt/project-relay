using System;
using System.Globalization;
using System.IO;
using System.Linq;

namespace Relay.Tools
{
    /// <summary>
    /// "ping": does a longer line or a lag switch help anybody (rulings R90 and R95)? The long version of what the tests check every time.
    /// Exit code 0: nobody gains. 1: somebody does, or this build has no pretend network. 2: wrong options.
    /// </summary>
    public sealed class PingCommand : ICliCommand
    {
        private const int UsualDuels = 100, LongDuels = 2_000;

        private readonly TextWriter _out;

        public PingCommand() : this(Console.Out) { }

        public PingCommand(TextWriter output) => _out = output;

        public string Name => "ping";
        public string Help => $"[--duels <for each row, usually {UsualDuels}>] [--long, {LongDuels} of them] [--seed <number>]  who gains from a longer line or a lag switch, for every pair of heroes, and how often the own hero jumps at each ping";

        public int Run(string[] args)
        {
            int duels = UsualDuels;
            ulong seed = 1;
            for (int i = 0; i < args.Length; i++)
            {
                if (args[i] == "--long")
                {
                    duels = LongDuels;
                    continue;
                }
                string option = args[i], value = ++i < args.Length ? args[i] : "";
                bool isGood = option switch
                {
                    "--duels" => int.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out duels) && duels >= 2 && duels <= 100_000,
                    "--seed" => ulong.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out seed) && seed <= 1_000_000_000,
                    _ => false,
                };
                if (isGood) continue;
                _out.WriteLine($"usage: relay-tools {Name} {Help}");
                return 2;
            }
#if DEBUG
            var report = PingReport.Play(duels, seed);
            _out.WriteLine($"{duels} duels for each row. The other one always has {PingReport.GoodMs} ms. Gain: how many more of 100 duels he wins than with an equal line.");
            foreach (var row in report.Fair.Concat(report.Lines).Concat(report.Switches)) _out.WriteLine(row);
            _out.WriteLine();
            var sums = PingReport.Together(report.Lines.Concat(report.Switches));
            foreach (var sum in sums) _out.WriteLine(sum);
            _out.WriteLine();
            foreach (var band in report.Bands) _out.WriteLine(band);
            // Beyond what chance explains, and by enough to matter.
            var gains = sums.Where(s => s.Gain - s.GainError > 0 && s.Gain > 2).ToArray();
            _out.WriteLine(gains.Length == 0 ? "Nobody gains." : $"SOMEBODY GAINS: {string.Join(", ", gains.Select(g => g.Name))}");
            return gains.Length == 0 ? 0 : 1;
#else
            _out.WriteLine("This release build has no local network.");
            return 1;
#endif
        }
    }
}
