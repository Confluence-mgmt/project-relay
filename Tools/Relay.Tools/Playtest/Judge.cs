using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;

namespace Relay.Tools.Playtest
{
    /// <summary>One thing somebody would swear at.</summary>
    /// <param name="Name">The button, or nothing when the sentence says it all.</param>
    /// <param name="Weight">How far over the line it is. 1 is on it.</param>
    public sealed record Finding(string Name, string Says, string Compared, string Where, double Weight);

    public sealed record Verdicts(IReadOnlyList<Finding> Suspicious, IReadOnlyList<Finding> Fine);

    /// <summary>
    /// Holds a sheet against the benchmarks. It plays nothing, so an old sheet can be judged by new knowledge and the other way round.
    /// </summary>
    public static class Judge
    {
        /// <summary>From the middle one of its kind on: this many times slower, and at least a reaction's half in seconds. Or this share of its chance to hit, and at least so many points.</summary>
        private const double Slower = 1.5, SlowerSeconds = 0.12, HarderToHit = 0.5, HarderPoints = 10;

        private const double MostBodyOff = 20, MostDeadPresses = 10, MostRooted = 1.0;

        public static Verdicts Read(Sheet sheet, PlaytestData data)
        {
            var bad = new List<Finding>();
            var fine = new List<Finding>();
            void Put(bool isBad, string name, string says, string compared, string where, double weight) => (isBad ? bad : fine).Add(new Finding(name, says, compared, where, weight));

            var buttons = sheet.Names.Where(n => n.EndsWith(".press_s", StringComparison.Ordinal)).Select(n => n[..^".press_s".Length]).ToArray();
            foreach (string button in buttons)
            {
                string[] who = button.Split('.');
                string title = $"{Capital(who[0])} {who[1]}";
                string? kind = data.KindOf(who[0], who[1]);
                var others = data.Known.Where(k => k.Kind == kind).OrderBy(k => k.Press).ToArray();
                if (others.Length == 0)
                {
                    Put(true, title, "has nothing to be compared with", $"add its kind and known abilities of that kind to {PlaytestData.Path}", "", 1);
                    continue;
                }

                double press = sheet.Of($"{button}.press_s"), usual = Middle(others.Select(k => k.Press));
                Put(press > usual * Slower && press - usual >= SlowerSeconds, title, F($"takes {press:0.00} s from the press until it is out"),
                    F($"middle one of {others.Length} of its kind {usual:0.00} s: {string.Join(", ", others.Select(k => F($"{Short(k)} {k.Press:0.00}")))}"),
                    F($"tick {press * 30:0} of the cast"), press / Math.Max(usual, 0.1));

                double hit = sheet.Of($"{button}.hit_percent");
                var known = others.Select(k => (k, Chance: sheet.Of($"known.{Short(k).Replace(' ', '_')}.hit_percent"))).Where(k => !double.IsNaN(k.Chance)).ToArray();
                if (!double.IsNaN(hit) && known.Length > 0)
                {
                    double middle = Middle(known.Select(k => k.Chance));
                    Put(hit < middle * HarderToHit && middle - hit >= HarderPoints, title, F($"hits {hit:0}% of people who walk about and step aside after 0.25 s"),
                        F($"middle one of its kind {middle:0}%: {string.Join(", ", known.Select(k => F($"{Short(k.k)} {k.Chance:0}%")))}"), sheet.Where($"{button}.hit_percent"), middle / Math.Max(hit, 5));
                }

                double rooted = sheet.Of($"{button}.rooted_s");
                Put(rooted > MostRooted, title, F($"holds him on the spot for {rooted:0.00} s"), "the longest cast of the known ones is 1.00 s", "", rooted / MostRooted);

                double off = sheet.Of($"{button}.body_off_percent");
                Put(off > MostBodyOff, title, F($"for {off:0}% of its time the body looks away from the cursor"), "0% for Braum E and Fiora W of League, which are set in a direction",
                    sheet.Where($"{button}.body_off_percent"), off / MostBodyOff);

                double lasts = sheet.Of($"{button}.guard_s");
                var guards = others.Where(k => k.Lasts > 0).OrderBy(k => k.Lasts).ToArray();
                if (!double.IsNaN(lasts) && guards.Length > 0)
                    Put(lasts < guards[0].Lasts, title, F($"guards for {lasts:0.00} s{(lasts < guards[0].Lasts ? ", so it asks for split-second timing" : "")}"), string.Join(", ", guards.Select(k => F($"{Short(k)} {k.Lasts:0.00} s"))),
                        sheet.Where($"{button}.guard_s"), guards[0].Lasts / lasts);
            }

            // One cause for many buttons is one finding.
            var dead = buttons.Select(b => (Button: b, Percent: sheet.Of($"{b}.dead_press_percent"))).ToArray();
            if (dead.Length > 0)
            {
                var worst = dead.OrderByDescending(d => d.Percent).First();
                var over = dead.Where(d => d.Percent > MostDeadPresses).ToArray();
                Put(over.Length > 0, "Dead presses", over.Length == 0 ? "every button answers at any moment of his own attack"
                        : F($"{over.Length} of {dead.Length} buttons do nothing when pressed during his own blow, up to {worst.Percent:0}% of the presses ({worst.Button}). In matches that is {sheet.Of("player.dead_press_percent"):0}% of all presses, and {sheet.Of("player.locked_press_percent"):0}% more die in his own casts"),
                    "in League the new order takes the place of the windup (wiki, Basic attack), so 0%", Both(sheet.Where($"{worst.Button}.dead_press_percent"), sheet.Where("player.dead_press_percent")), worst.Percent / MostDeadPresses);
            }

            foreach (var limit in data.Limits)
            {
                if (!sheet.Has(limit.Name)) continue;
                double value = sheet.Of(limit.Name);
                bool isBad = limit.IsMost ? value > limit.Value : value < limit.Value;
                double weight = limit.IsMost ? value / limit.Value : limit.Value / Math.Max(value, limit.Value / 10);
                Put(isBad, "", InWords(limit.Says, value, sheet), F($"{(limit.IsMost ? "at most" : "at least")} {limit.Value:0.##}. {limit.Why}"), sheet.Where(limit.Name), weight);
            }
            return new Verdicts(bad.OrderByDescending(f => f.Weight).ThenBy(f => f.Says, StringComparer.Ordinal).ToArray(), fine);
        }

        /// <summary>{0} is the number itself, and {another.name} any other of the sheet.</summary>
        private static string InWords(string says, double value, Sheet sheet) => Regex.Replace(says, @"\{([\w.]+)\}",
            m => (m.Groups[1].Value == "0" ? value : sheet.Of(m.Groups[1].Value)).ToString("0.##", CultureInfo.InvariantCulture));

        private static string Both(string a, string b) => a == "" || b == "" ? a + b : $"{a}; {b}";
        private static string Short(KnownAbility known) => known.Name.Split(',')[0];
        private static string Capital(string name) => char.ToUpperInvariant(name[0]) + name[1..];
        private static string F(FormattableString text) => text.ToString(CultureInfo.InvariantCulture);

        private static double Middle(IEnumerable<double> of)
        {
            var sorted = of.OrderBy(v => v).ToArray();
            return sorted.Length % 2 == 1 ? sorted[sorted.Length / 2] : (sorted[sorted.Length / 2 - 1] + sorted[sorted.Length / 2]) / 2;
        }
    }
}
