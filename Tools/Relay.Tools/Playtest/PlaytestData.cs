using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;

namespace Relay.Tools.Playtest
{
    /// <summary>An ability of another game. Seconds, and distances in the unit of that game.</summary>
    /// <param name="Press">From the key to the moment it leaves or lands.</param>
    /// <param name="Speed">0: it lands everywhere at once.</param>
    /// <param name="Width">0: not known, so its chance to hit is not worked out.</param>
    /// <param name="Lasts">Of a guard.</param>
    public sealed record KnownAbility(string Kind, string Game, string Name, double Press, double Width, double Speed, double Range, double Lasts, string Source);

    /// <summary>How fast people walk there, how wide half of them is, and from how far they still throw something.</summary>
    public sealed record KnownWorld(string Game, double Walk, double Body, double Far);

    /// <summary>From where on a number is suspicious, and why there.</summary>
    public sealed record Limit(string Name, bool IsMost, double Value, string Says, string Why);

    /// <summary>Everything the playtest compares with. It is a text file, so a new hero or a new benchmark is a line and no code.</summary>
    public sealed class PlaytestData
    {
        public const string Path = "Tools/Relay.Tools/Playtest/playtest.txt";

        private readonly Dictionary<(string Hero, string Button), string> _kinds = new();
        private readonly Dictionary<string, KnownWorld> _worlds = new();
        private readonly Dictionary<string, Limit> _limits = new();

        public List<KnownAbility> Known { get; } = new();
        public IReadOnlyCollection<Limit> Limits => _limits.Values;

        public static PlaytestData Load(string root) => Read(File.ReadAllLines(System.IO.Path.Combine(root, Path)));

        public static PlaytestData Read(IEnumerable<string> lines)
        {
            var data = new PlaytestData();
            foreach (string line in lines)
            {
                if (line.Trim().Length == 0 || line.StartsWith('#')) continue;
                string[] part = line.Split('|', StringSplitOptions.TrimEntries);
                try
                {
                    switch (part[0])
                    {
                        case "ability": data._kinds.Add((part[1], part[2]), part[3]); break;
                        case "world": data._worlds.Add(part[1], new KnownWorld(part[1], Number(part[2]), Number(part[3]), Number(part[4]))); break;
                        case "limit": data._limits.Add(part[1], new Limit(part[1], Is(part[2], "most", "least"), Number(part[3]), part[4], part[5])); break;
                        case "known":
                            var facts = part[4].Split(' ').Select(f => f.Split('=')).ToDictionary(f => f[0], f => Number(f[1]));
                            data.Known.Add(new KnownAbility(part[1], part[2], part[3], facts["press"], facts.GetValueOrDefault("width"), facts.GetValueOrDefault("speed"),
                                facts.GetValueOrDefault("range"), facts.GetValueOrDefault("lasts"), part[5]));
                            break;
                        default: throw new FormatException("unknown word");
                    }
                }
                catch (Exception e) when (e is FormatException or IndexOutOfRangeException or KeyNotFoundException or ArgumentException)
                {
                    throw new FormatException($"{Path} has a line that cannot be read: {line}", e);
                }
            }
            return data;
        }

        /// <summary>Null when nobody has said it yet.</summary>
        public string? KindOf(string hero, string button) => _kinds.GetValueOrDefault((hero, button));

        public KnownWorld? WorldOf(string game) => _worlds.GetValueOrDefault(game);

        internal static double Number(string text) => double.Parse(text, NumberStyles.Float, CultureInfo.InvariantCulture);

        private static bool Is(string word, string yes, string no) => word == yes || (word == no ? false : throw new FormatException(word));
    }

    /// <summary>What was measured: a name, a number, and where to look. As text it can be kept and judged again without playing.</summary>
    public sealed class Sheet
    {
        private readonly SortedDictionary<string, (double Value, string Where)> _readings = new(StringComparer.Ordinal);

        public string Rules { get; set; } = "";
        public IEnumerable<string> Names => _readings.Keys;

        public void Set(string name, double value, string where = "") => _readings[name] = (value, where);
        public bool Has(string name) => _readings.ContainsKey(name);
        public double Of(string name) => _readings.TryGetValue(name, out var r) ? r.Value : double.NaN;
        public string Where(string name) => _readings.TryGetValue(name, out var r) ? r.Where : "";

        public IEnumerable<string> Lines()
        {
            yield return $"rules {Rules}";
            foreach (var (name, r) in _readings) yield return $"{name} {r.Value.ToString("0.####", CultureInfo.InvariantCulture)} | {r.Where}".TrimEnd(' ', '|');
        }

        public static Sheet Read(IEnumerable<string> lines)
        {
            var sheet = new Sheet();
            foreach (string line in lines.Where(l => l.Trim().Length > 0 && !l.StartsWith('#')))
            {
                string[] half = line.Split('|', 2, StringSplitOptions.TrimEntries), words = half[0].Split(' ');
                if (words[0] == "rules") sheet.Rules = words[1];
                else sheet.Set(words[0], PlaytestData.Number(words[1]), half.Length > 1 ? half[1] : "");
            }
            return sheet;
        }
    }
}
