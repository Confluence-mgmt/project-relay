using System;
using System.Globalization;
using System.Linq;
using System.Text;

namespace Relay.Tools.Playtest
{
    /// <summary>What was found, for someone who has one minute: what is suspicious first, the worst on top.</summary>
    public static class PlaytestPage
    {
        public static string Write(Sheet sheet, PlaytestData data)
        {
            var verdicts = Judge.Read(sheet, data);
            var page = new StringBuilder();
            void Line(string text = "") => page.Append(text).Append('\n');

            Line($"**{sheet.Rules}: {verdicts.Suspicious.Count} things are suspicious, {verdicts.Fine.Count} are fine.** {sheet.Of("matches"):0} matches, {sheet.Where("matches")}.");
            Line();
            Line("| Suspicious, worst first | Compared with | Look at |");
            Line("|---|---|---|");
            foreach (var f in verdicts.Suspicious) Line($"| {(f.Name == "" ? "" : $"**{f.Name}** ")}{f.Says} | {f.Compared} | {f.Where} |");
            Line();
            Line("To see a tick of a match: `relay-tools playtest watch <kind> <seed> m.replay`, then `relay-tools replay-page m.replay m.html`.");
            Line();
            Line("| Average player | Wins | Kills | Deaths | Matches without a kill of his |");
            Line("|---|---:|---:|---:|---:|");
            foreach (string who in sheet.Names.Where(n => n.EndsWith(".win_percent", StringComparison.Ordinal)).Select(n => n[..^".win_percent".Length]))
                Line(string.Create(CultureInfo.InvariantCulture, $"| {Title(who)} | {sheet.Of($"{who}.win_percent"):0}% of {sheet.Where($"{who}.win_percent")} | {sheet.Of($"{who}.kills"):0.0} | {sheet.Of($"{who}.deaths"):0.0} | {sheet.Of($"{who}.no_kill_percent"):0}% |"));
            Line();
            Line("| Two equal teams of average people | 3:00 | 5:00 | 8:00 | 11:00 |");
            Line("|---|---:|---:|---:|---:|");
            foreach (var (name, title) in new[] { ("gold_gap_percent", "Gold between the teams, in % of what a team has"), ("lane_level_gap", "Levels between the two in a lane"), ("leader_wins_percent", "Who has more gold wins, in %") })
                Line($"| {title} | {string.Join(" | ", new[] { "03", "05", "08", "11" }.Select(m => sheet.Of($"match.{name}.{m}").ToString("0.0", CultureInfo.InvariantCulture)))} |");
            Line();
            Line("Fine:");
            Line();
            foreach (var group in verdicts.Fine.GroupBy(f => f.Name)) Line($"- {(group.Key == "" ? "" : $"**{group.Key}** ")}{string.Join(", ", group.Select(f => f.Says))}");
            return page.ToString();
        }

        private static string Title(string who)
        {
            string[] part = who.Split('.');
            if (part[0] == "machine") return $"The same three with a machine's hands against {part[1]} bots";
            return $"{(part[0] == "alone" ? "One" : "Three")}{(part.Length > 2 ? $", as {part[2]}," : "")} with and against {part[1]} bots".Replace("Three with and against", "Three against", StringComparison.Ordinal);
        }
    }
}
