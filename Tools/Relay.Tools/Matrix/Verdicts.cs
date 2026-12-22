using System;
using System.Collections.Generic;
using System.Linq;

namespace Relay.Tools.Matrix
{
    /// <summary>One judged oddity: a row of the table under "Verdicts" in docs/design/MATRIX.md. In the pair a star stands for any button of that hero, or for any hero.</summary>
    public sealed record Verdict(FlagKind Flag, string Pair, string Word)
    {
        public static readonly string[] Words = { "bug", "change", "accepted" };

        public bool Covers(FlagKind flag, PairResult pair)
        {
            if (flag != Flag) return false;
            string[] sides = Pair.Split(" x ");
            return sides.Length == 2 && Fits(sides[0], pair.A, pair.PressA) && Fits(sides[1], pair.B, pair.PressB);
        }

        private static bool Fits(string pattern, MatrixHero hero, Press press) =>
            pattern == "*" || pattern == $"{hero.Id} *" || pattern == $"{hero.Id} {press.Name}";

        /// <summary>Reads the rows out of the page. A row that starts with the name of a flag is one, and then it has to be right.</summary>
        public static List<Verdict> Read(IEnumerable<string> page)
        {
            var all = new List<Verdict>();
            foreach (string line in page)
            {
                string[] cells = line.Trim().Trim('|').Split('|').Select(c => c.Trim()).ToArray();
                if (cells.Length != 5 || !line.StartsWith('|') || !Enum.TryParse(cells[0], out FlagKind flag)) continue;
                if (!Words.Contains(cells[2])) throw new FormatException($"\"{cells[2]}\" is no verdict: {line}");
                if (cells[3].Length == 0 || cells[4].Length == 0) throw new FormatException($"Say why, and what the animation has to show: {line}");
                all.Add(new Verdict(flag, cells[1], cells[2]));
            }
            return all;
        }

        /// <summary>Flagged pairs that nobody has judged.</summary>
        public static List<string> Missing(IReadOnlyList<Verdict> verdicts, IEnumerable<PairResult> pairs) =>
            (from pair in pairs
             from kind in pair.Flags.Select(f => f.Kind).Distinct().OrderBy(k => k)
             where !verdicts.Any(v => v.Covers(kind, pair))
             select $"{kind} | {pair.Name} | {MatrixPage.Example(pair, kind)}").ToList();

        /// <summary>Rows about something that does not happen any more. Only the whole table can tell.</summary>
        public static List<string> Stale(IReadOnlyList<Verdict> verdicts, IReadOnlyList<PairResult> pairs) =>
            verdicts.Where(v => !pairs.Any(p => p.Flags.Any(f => v.Covers(f.Kind, p)))).Select(v => $"{v.Flag} | {v.Pair}").ToList();
    }
}
