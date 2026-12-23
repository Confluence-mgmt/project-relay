using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace Relay.Tools.Matrix
{
    /// <summary>Writes the played part of docs/design/MATRIX.md. Everything outside of the two marks is written by people and stays.</summary>
    public static class MatrixPage
    {
        public const string Begin = "<!-- played: do not edit, relay-tools matrix writes this -->", End = "<!-- end of played -->";

        public static string Put(string page, string played)
        {
            int begin = page.IndexOf(Begin, StringComparison.Ordinal), end = page.IndexOf(End, StringComparison.Ordinal);
            if (begin < 0 || end < begin) throw new FormatException("The page has lost its two marks.");
            return page[..(begin + Begin.Length)] + "\n\n" + played + "\n" + page[end..];
        }

        /// <summary>The simplest meeting with this flag, so that anyone can play it again.</summary>
        public static string Example(PairResult pair, FlagKind kind)
        {
            Flag f = pair.Flags.Where(f => f.Kind == kind).OrderBy(f => f.Scene == new Scene(f.Scene.DistanceMm) ? 0 : 1).ThenBy(f => Math.Abs(f.Offset)).First();
            string press = f.Offset == 0 ? "both press on tick 0" : f.Offset > 0 ? $"the second presses {f.Offset} later" : $"the first presses {-f.Offset} later";
            string unit = Flags.Rule(kind).Unit;
            return $"{f.Scene}, {press}, seen on tick {f.Tick}" + (unit == "" ? "" : $": {f.Amount} {unit}");
        }

        public static string Write(IReadOnlyList<MatrixHero> heroes, IReadOnlyList<PairResult> pairs, IReadOnlyList<Verdict> verdicts)
        {
            var text = new StringBuilder();
            void Line(string line = "") => text.Append(line).Append('\n');

            Line($"{pairs.Count} pairs, {pairs.Sum(p => p.Played):N0} matches.");
            Line();
            Line("### The rules for a flag");
            Line();
            Line("| Flag | What the player would say | |");
            Line("|---|---|---|");
            foreach (var kind in Enum.GetValues<FlagKind>()) Line($"| `{kind}` | {Flags.Rule(kind).Rule} | {(Flags.IsBroken(kind) ? "broken: may never happen" : "janky: needs a verdict")} |");
            Line();
            Line("### Who comes out ahead");
            Line();
            Line("Average damage lead of the row's hero over all offsets and distances, both standing and aiming well. `!` means: something is flagged.");
            for (int a = 0; a < heroes.Count; a++)
                for (int b = a; b < heroes.Count; b++)
                {
                    var rows = Press.Of(heroes[a].Def);
                    var columns = Press.Of(heroes[b].Def);
                    Line();
                    Line($"| {heroes[a].Id} \\ {heroes[b].Id} | {string.Join(" | ", columns.Select(c => c.Name))} |");
                    Line($"|---|{string.Concat(columns.Select(_ => "---:|"))}");
                    foreach (var row in rows)
                        Line($"| **{row.Name}** | {string.Join(" | ", columns.Select(column => CellOf(heroes[a], row, heroes[b], column)))} |");
                }

            Line();
            Line("### Frame advantage of every hit");
            Line();
            Line("Ticks of 33 ms. \"Ahead\" is how much earlier than the foe the attacker can act again. Several numbers: it depends on the distance, or on when the guard was pressed. For sure: it lands before the other one can press anything, if he is in reach.");
            Line();
            var hits = FrameData.Hits(heroes);
            var guards = hits[0].Blocked.Select(b => b.Hero).ToList();
            Line($"| Hit | Lands on | Damage | Ahead on hit | {string.Join(" | ", guards.Select(g => $"Ahead when {g} blocks"))} | Then lands for sure | The foe hit by it lands for sure |");
            Line($"|---|---|---:|---:|{string.Concat(guards.Select(_ => "---:|"))}---|---|");
            foreach (var h in hits)
            {
                string then = h.AlwaysThen != "" ? h.AlwaysThen : h.FromFarThen != "" ? $"only from the end of its reach: {h.FromFarThen}" : "nothing";
                Line($"| {h.Hero.Id} {h.Press.Name} {(hits.Count(o => o.Hero == h.Hero && o.Press == h.Press) > 1 ? $"#{h.Number}" : "")} | {Range(h.FirstTick, h.LastTick)} | {h.Damage} | {Signed(h.LeastAhead, h.MostAhead)} | "
                    .Replace("  |", " |") + string.Join(" | ", h.Blocked.Select(b => b.Ahead is (int least, int most) ? Signed(least, most) : "never blocked")) + $" | {then} | {(h.FoeThen == "" ? "nothing" : h.FoeThen)} |");
            }

            Line();
            Line("### Can a guard still answer after seeing it?");
            Line();
            Line($"The last tick on which the guard may be pressed and still take the first hit. From tick {Flags.ReactionTicks} on a person can do it by looking (200 ms to react, 80 ms on the way). Before that it is a guess.");
            Line();
            Line("| Attack | Guard of | Distance | Last press for the first hit | By looking? | Last press for any hit | Presses in between that block nothing |");
            Line("|---|---|---:|---:|---|---:|---:|");
            foreach (var r in FrameData.Answers(heroes))
                Line($"| {r.Attacker.Id} {r.Press.Name} | {r.Guard.Id} | {Metres(r.DistanceMm)} | {(r.LatestTick < 0 ? "none" : r.LatestTick)} | {(!r.LandsAlone ? "it does not even hit someone who stands there" : r.CanReact ? "yes" : "no, a guess")} | {(r.LatestAny < 0 ? "none" : r.LatestAny)} | {r.Holes} |");

            Line();
            Line("### Who can still hit someone who just walks away?");
            Line();
            Line("The foe walks straight away from the press on, and does nothing else. The furthest distance from which at least one hit lands.");
            Line();
            Line($"| Attack | {string.Join(" | ", heroes.Select(h => $"{h.Id} walks away"))} | Reach |");
            Line($"|---|{string.Concat(heroes.Select(_ => "---:|"))}---:|");
            foreach (var r in FrameData.Chases(heroes))
                Line($"| {r.Hero.Id} {r.Press.Name} | {string.Join(" | ", r.FurthestMm.Select(f => f == 0 ? "**never**" : Metres(f)))} | {Metres(r.Press.ReachMm(r.Hero.Def))} |");

            Line();
            Line("### Every flagged pair");
            Line();
            Line("| Pair | Flag | Times | Simplest scene | Verdict |");
            Line("|---|---|---:|---|---|");
            foreach (var pair in pairs)
                foreach (var kind in pair.Flags.GroupBy(f => f.Kind).OrderBy(g => g.Key))
                    Line($"| {pair.Name} | {kind.Key} | {kind.Count()} | {Example(pair, kind.Key)} | {verdicts.FirstOrDefault(v => v.Covers(kind.Key, pair))?.Word ?? "**open**"} |");

            Line();
            Line("### Every pair");
            Line();
            Line("Shares of all plain meetings, first / second. Blocked, stopped and wasted count what happened to that one's own button. Wasted: it hits when nobody answers, and here it hit nothing.");
            Line();
            Line("| Pair | Ahead % | Damage | Blocked % | Stopped % | Wasted % |");
            Line("|---|---:|---:|---:|---:|---:|");
            foreach (var pair in pairs)
            {
                Tally t = pair.Tally;
                string Share(int[] count) => $"{count[0] * 100 / t.Meetings} / {count[1] * 100 / t.Meetings}";
                Line($"| {pair.Name} | {Share(t.Ahead)} | {t.Damage[0] / t.Meetings} / {t.Damage[1] / t.Meetings} | {Share(t.Blocked)} | {Share(t.Stopped)} | {Share(t.Wasted)} |");
            }
            return text.ToString();

            string CellOf(MatrixHero a, Press pressA, MatrixHero b, Press pressB)
            {
                var pair = pairs.FirstOrDefault(p => p.A == a && p.B == b && p.PressA == pressA && p.PressB == pressB);
                bool isTurned = pair == null; // a hero against himself is played once for both
                pair ??= pairs.First(p => p.A == b && p.B == a && p.PressA == pressB && p.PressB == pressA);
                int lead = (pair.Tally.Damage[0] - pair.Tally.Damage[1]) / pair.Tally.Meetings * (isTurned ? -1 : 1);
                return $"{lead:+0;-0;0}{(pair.Flags.Count > 0 ? " !" : "")}";
            }
        }

        private static string Metres(int mm) => $"{mm / 1000}.{mm % 1000 / 100} m";
        private static string Range(int least, int most) => least == most ? $"{least}" : $"{least} to {most}";
        private static string Signed(int least, int most) => least == most ? $"{least:+0;-0;0}" : $"{least:+0;-0;0} to {most:+0;-0;0}";
    }
}
