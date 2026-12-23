using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Relay.Sim;

namespace Relay.Tools.Matrix
{
    /// <summary>Every ability against every ability (docs/VISION.md, point 3). Exit code 0: fine. 1: something changed, or nobody has judged a flag. 2: wrong use.</summary>
    public sealed class MatrixCommand : ICliCommand
    {
        private const int Fine = 0, NotFine = 1, WrongUse = 2;
        private readonly TextWriter _out;
        private readonly string? _root;

        public MatrixCommand() : this(Console.Out) { }

        /// <param name="root">The project folder. Found by itself without one.</param>
        public MatrixCommand(TextWriter output, string? root = null) => (_out, _root) = (output, root);

        public string Name => "matrix";
        public string Help => "[check | accept | rehearse | show \"<pair>\" <distance mm> <offset>]  plays every ability against every other and writes docs/design/MATRIX.md";

        public int Run(string[] args)
        {
            switch (args.Length == 0 ? "" : args[0])
            {
                case "" when args.Length == 0: return WritePage();
                case "check" when args.Length == 1: return Check();
                case "accept" when args.Length == 1: return WritePage(alsoKnown: true);
                case "rehearse" when args.Length == 1: return Rehearse();
                case "show" when args.Length == 4 && int.TryParse(args[2], out int distance) && int.TryParse(args[3], out int offset): return Show(args[1], distance, offset);
                default:
                    _out.WriteLine($"usage: relay-tools {Name} {Help}");
                    return WrongUse;
            }
        }

        private string FileOf(string path) => Path.Combine(_root ?? Known.Root(), path);

        private int WritePage(bool alsoKnown = false)
        {
            string page = File.ReadAllText(FileOf(Known.PagePath));
            var verdicts = Verdict.Read(page.Split('\n'));
            var pairs = Pairs.PlayAll(Roster.All);
            if (alsoKnown)
            {
                File.WriteAllText(FileOf(Known.Path), string.Join('\n', Known.Lines(pairs)) + "\n");
                _out.WriteLine($"accepted, written to {Known.Path}");
            }
            File.WriteAllText(FileOf(Known.PagePath), MatrixPage.Put(page, MatrixPage.Write(Roster.All, pairs, verdicts)));
            _out.WriteLine($"{pairs.Count} pairs, {pairs.Sum(p => p.Played)} matches, written to {Known.PagePath}");
            var problems = Known.Unjudged(verdicts, pairs);
            foreach (string line in problems) _out.WriteLine(line);
            return problems.Count == 0 ? Fine : NotFine;
        }

        private int Check()
        {
            var problems = Known.Problems(File.ReadAllLines(FileOf(Known.Path)), File.ReadAllText(FileOf(Known.PagePath)), Roster.All, Pairs.PlayAll(Roster.All));
            foreach (string problem in problems) _out.WriteLine(problem);
            _out.WriteLine(problems.Count == 0 ? "matrix: nothing changed" : $"matrix: {problems.Count} problems. If the changes are wanted: relay-tools matrix accept");
            return problems.Count == 0 ? Fine : NotFine;
        }

        /// <summary>
        /// What three more heroes cost, before they are there. Writes nothing. It leaves out what the check does anyway: the pairs of two real heroes, and the same meeting from
        /// the other seats, which is played for the first scene only. No verdict ever comes from that one. So a real check for six costs about three times as much.
        /// </summary>
        private int Rehearse()
        {
            var watch = Stopwatch.StartNew();
            using var self = Process.GetCurrentProcess();
            var pairs = Pairs.List(Rehearsal.Six).Where(p => !Roster.All.Contains(p.A) || !Roster.All.Contains(p.B)).ToList();
            Parallel.ForEach(pairs, pair => Pairs.Play(pair, bothSeats: false));
            var open = Known.Unjudged(Array.Empty<Verdict>(), pairs);
            foreach (string line in open) _out.WriteLine(line);
            self.Refresh();
            _out.WriteLine($"{Rehearsal.Six.Count} heroes: {pairs.Count} pairs with a new one, {pairs.Sum(p => p.Played)} matches, {pairs.Count(p => p.Flags.Count > 0)} pairs with a flag, {open.Count} verdicts to give, {watch.Elapsed.TotalSeconds:0} seconds, {self.TotalProcessorTime.TotalSeconds:0} on one core");
            return Fine;
        }

        /// <summary>One plain meeting, tick by tick.</summary>
        private int Show(string name, int distance, int offset)
        {
            var pair = Pairs.List(Roster.All).FirstOrDefault(p => p.Name == name);
            if (pair == null || distance <= 0 || Math.Abs(offset) > 1_000)
            {
                _out.WriteLine($"no such meeting. The pairs are named like \"{Pairs.List(Roster.All)[0].Name}\".");
                return WrongUse;
            }
            var e = Exchange.Play(pair.A, pair.PressA, pair.B, pair.PressB, new Scene(distance), offset);
            string[] ids = { $"first ({pair.A.Id})", $"second ({pair.B.Id})" };
            foreach (var m in e.Moments)
            {
                string amount = m.Kind == SimEventKind.StatusApplied ? $" {(StatusKind)m.Amount}" : m.Kind is SimEventKind.Damage or SimEventKind.Blocked or SimEventKind.Executed ? $" {m.Amount}" : "";
                Vec2 a = e.Frames[0][m.Tick].Place, b = e.Frames[1][m.Tick].Place;
                _out.WriteLine($"tick {m.Tick,3}  {ids[m.By],-16} {m.Kind}{amount}   at {a} and {b}");
            }
            for (int side = 0; side < 2; side++) _out.WriteLine($"end       {ids[side],-16} {e.Frames[side][^1].Hp} HP at {e.LastPlace(side)}");
            return Fine;
        }
    }
}
