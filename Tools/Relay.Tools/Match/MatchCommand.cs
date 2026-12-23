using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using Relay.Sim;

namespace Relay.Tools
{
    /// <summary>
    /// "match": six bots play whole matches on the full map, and this prints the curves. Exit code 0: all of them ended by the rules.
    /// </summary>
    public sealed class MatchCommand : ICliCommand
    {
        private const int Most = 10_000;

        private readonly TextWriter _out;

        public MatchCommand() : this(Console.Out) { }

        public MatchCommand(TextWriter output) => _out = output;

        public string Name => "match";
        public string Help => "[--count <matches>] [--seed <number>] [--skill <beginner, casual, regular or strong>] [--against <the same>] [--heroes <solo,jungle,carry>] [--other-heroes <the same>]  bots play whole matches: length, gold, levels, gates, deaths, comebacks";

        public int Run(string[] args)
        {
            int count = 20;
            ulong seed = 1;
            BotSkill? skill = BotSkill.Regular;
            BotSkill? against = null;
            IReadOnlyList<HeroSheet>? heroes = null, others = null;
            for (int i = 0; i < args.Length; i += 2)
            {
                string value = i + 1 < args.Length ? args[i + 1] : "";
                bool isGood = args[i] switch
                {
                    "--count" => int.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out count) && count >= 1 && count <= Most,
                    "--seed" => ulong.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out seed) && seed < ulong.MaxValue - Most,
                    "--skill" => (skill = BotSkill.Find(value)) != null,
                    "--against" => (against = BotSkill.Find(value)) != null,
                    "--heroes" => (heroes = HeroSheet.Three(value)) != null,
                    "--other-heroes" => (others = HeroSheet.Three(value)) != null,
                    _ => false,
                };
                if (isGood) continue;
                _out.WriteLine($"usage: relay-tools {Name} {Help}");
                return 2;
            }
            MatchReport.Print(_out, MatchReport.Play(count, seed, skill!, against ?? skill!, heroes, others));
            return 0;
        }
    }
}
