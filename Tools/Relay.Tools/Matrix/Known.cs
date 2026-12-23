using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace Relay.Tools.Matrix
{
    /// <summary>
    /// What the whole table gave when someone last looked at it, one line for each pair. The words beside the fingerprint are there so that a
    /// change can be read in the diff.
    /// </summary>
    public static class Known
    {
        public const string Path = "Tools/Relay.Tools/Matrix/known.txt", PagePath = "docs/design/MATRIX.md";

        /// <summary>From anywhere inside the project.</summary>
        public static string Root()
        {
            foreach (string start in new[] { Directory.GetCurrentDirectory(), AppContext.BaseDirectory })
                for (var folder = new DirectoryInfo(start); folder != null; folder = folder.Parent)
                    if (File.Exists(System.IO.Path.Combine(folder.FullName, "Relay.slnx"))) return folder.FullName;
            throw new InvalidOperationException("Run this inside the project.");
        }

        public static string LineOf(PairResult pair)
        {
            Tally t = pair.Tally;
            var flags = pair.Flags.GroupBy(f => f.Kind).OrderBy(g => g.Key).Select(g => $"{g.Key} {g.Count()}");
            return $"{pair.Name} | {pair.Fingerprint:x16} | damage {t.Damage[0]} / {t.Damage[1]}, blocked {t.Blocked[0]} / {t.Blocked[1]}, stopped {t.Stopped[0]} / {t.Stopped[1]}, wasted {t.Wasted[0]} / {t.Wasted[1]} | {string.Join(", ", flags)}".TrimEnd();
        }

        public static string[] Lines(IEnumerable<PairResult> pairs) => pairs.Select(LineOf).ToArray();

        /// <summary>What a reader has to know about each pair that is not as before. Empty when all is the same.</summary>
        public static List<string> Changes(IEnumerable<string> known, IEnumerable<string> now)
        {
            static string NameOf(string line) => line.Split(" | ")[0];
            var before = known.Where(l => l.Length > 0).ToDictionary(NameOf);
            var after = now.ToDictionary(NameOf);
            var changes = new List<string>();
            foreach (var (name, line) in after)
            {
                if (!before.TryGetValue(name, out string? old)) changes.Add($"new:     {line}");
                else if (old != line) changes.Add($"before:  {old}\n   now:  {line}");
            }
            changes.AddRange(before.Where(b => !after.ContainsKey(b.Key)).Select(b => $"gone:    {b.Value}"));
            return changes;
        }

        /// <summary>Causes without a verdict, pairs that go beyond theirs, and verdicts that say more than what happens. Only the whole table can tell.</summary>
        public static List<string> Unjudged(IReadOnlyList<Verdict> verdicts, IReadOnlyList<PairResult> pairs)
        {
            var groups = CauseGroup.Of(pairs);
            var problems = groups.SelectMany(g => g.Open(verdicts)).ToList();
            foreach (var verdict in verdicts)
            {
                var group = groups.FirstOrDefault(g => verdict.IsAbout(g.All[0].Flag));
                if (group == null) problems.Add($"does not happen any more, take the row out: {verdict.Flag} | {verdict.Cause}");
                else if (Flags.IsWorse(verdict.Flag, verdict.UpTo, group.Worst)) problems.Add($"goes further than anything does, say {group.Amount(group.Worst)}: {verdict.Flag} | {verdict.Cause}");
            }
            return problems;
        }

        /// <summary>
        /// All that the check asks: every pair plays as it did, everything flagged is judged and nothing else is, and the page says what
        /// was played and not what someone has typed into it.
        /// </summary>
        public static List<string> Problems(IEnumerable<string> known, string page, IReadOnlyList<MatrixHero> heroes, IReadOnlyList<PairResult> pairs)
        {
            var problems = Changes(known, Lines(pairs));
            var verdicts = Verdict.Read(page.Split('\n'));
            problems.AddRange(Unjudged(verdicts, pairs));
            string right = MatrixPage.Put(page, MatrixPage.Write(heroes, pairs, verdicts));
            if (right == page) return problems;
            string[] written = page.Split('\n'), should = right.Split('\n');
            int line = Enumerable.Range(0, Math.Min(written.Length, should.Length)).FirstOrDefault(i => written[i] != should[i], Math.Min(written.Length, should.Length));
            string At(string[] lines) => line < lines.Length ? lines[line] : "(nothing)";
            problems.Add($"{PagePath} line {line + 1} is not what was played.\n   page: {At(written)}\n   now:  {At(should)}");
            return problems;
        }
    }
}
