using System;
using System.Collections.Generic;
using System.Linq;

namespace Relay.Tools.Matrix
{
    /// <summary>
    /// One judged cause: a row of the table under "Verdicts" in docs/design/MATRIX.md. It holds for this flag from this cause, whoever stands on the
    /// other side, and only as far as it says. Whatever is worse than that is open again.
    /// </summary>
    /// <param name="Cause">As <see cref="Matrix.Flag.Cause"/> names it.</param>
    /// <param name="UpTo">The worst amount that was judged, in the unit of the flag. 0 for a flag that counts nothing.</param>
    public sealed record Verdict(FlagKind Flag, string Cause, int UpTo, string Word)
    {
        public static readonly string[] Words = { "bug", "change", "accepted" };

        public bool Covers(Flag flag) => IsAbout(flag) && !Flags.IsWorse(Flag, flag.Amount, UpTo);

        public bool IsAbout(Flag flag) => flag.Kind == Flag && flag.Cause == Cause;

        /// <summary>Reads the rows out of the page. A row of six cells that starts with the name of a flag is one, and then it has to be right.</summary>
        public static List<Verdict> Read(IEnumerable<string> page)
        {
            var all = new List<Verdict>();
            foreach (string line in page)
            {
                string[] cells = line.Trim().Trim('|').Split('|').Select(c => c.Trim()).ToArray();
                if (cells.Length != 6 || !line.StartsWith('|') || !Enum.TryParse(cells[0], out FlagKind flag)) continue;
                if (!Words.Contains(cells[3])) throw new FormatException($"\"{cells[3]}\" is no verdict: {line}");
                if (cells[4].Length == 0 || cells[5].Length == 0) throw new FormatException($"Say why, and what the animation has to show: {line}");
                bool counts = Flags.Rule(flag).Unit != "";
                int upTo = 0;
                if (counts && !int.TryParse(cells[2].Split(' ')[0], out upTo)) throw new FormatException($"Say how far it goes, as a number of {Flags.Rule(flag).Unit}: {line}");
                if (all.Any(v => v.Flag == flag && v.Cause == cells[1])) throw new FormatException($"There already is a verdict for this: {line}");
                all.Add(new Verdict(flag, cells[1], upTo, cells[3]));
            }
            return all;
        }
    }

    /// <summary>All flags of one kind from one cause, in however many pairs. This is what gets a verdict.</summary>
    public sealed class CauseGroup
    {
        private CauseGroup(FlagKind kind, string cause, List<(PairResult Pair, Flag Flag)> all) => (Kind, Cause, All) = (kind, cause, all);

        public FlagKind Kind { get; }
        public string Cause { get; }
        public IReadOnlyList<(PairResult Pair, Flag Flag)> All { get; }

        public IReadOnlyList<PairResult> Pairs => All.Select(a => a.Pair).Distinct().ToList();

        public int Worst => All.Select(a => a.Flag.Amount).Aggregate((a, b) => Flags.IsWorse(Kind, a, b) ? a : b);

        public static IReadOnlyList<CauseGroup> Of(IEnumerable<PairResult> pairs) =>
            pairs.SelectMany(p => p.Flags.Select(f => (Pair: p, Flag: f))).GroupBy(a => (a.Flag.Kind, a.Flag.Cause)).OrderBy(g => g.Key.Kind)
                .Select(g => new CauseGroup(g.Key.Kind, g.Key.Cause, g.ToList())).ToList();

        /// <summary>What is left for a person to look at. Without a verdict the whole cause in one line. With one only the pairs that go beyond it, each alone.</summary>
        public IEnumerable<string> Open(IReadOnlyList<Verdict> verdicts)
        {
            var verdict = verdicts.FirstOrDefault(v => v.IsAbout(All[0].Flag));
            if (verdict == null)
            {
                yield return $"no verdict yet: {Kind} | {Cause} | {Amount(Worst)} | {Pairs.Count} pairs, the simplest: {MatrixPage.Example(All)}";
                yield break;
            }
            foreach (var pair in All.Where(a => !verdict.Covers(a.Flag)).GroupBy(a => a.Pair))
                yield return $"goes beyond its verdict: {Kind} | {Cause} | judged up to {Amount(verdict.UpTo)} | {MatrixPage.Example(pair.ToList())}";
        }

        public string Amount(int amount) => $"{amount} {Flags.Rule(Kind).Unit}".TrimEnd();
    }
}
