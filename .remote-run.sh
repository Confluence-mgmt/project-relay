mkdir -p /tmp/o
cat > /tmp/o/MatrixCommand.cs <<'EOFX'
using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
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

        /// <summary>Everything that a check does, for six heroes of whom three are made up. Writes nothing.</summary>
        private int Rehearse()
        {
            var watch = Stopwatch.StartNew();
            using var self = Process.GetCurrentProcess();
            var pairs = Pairs.PlayAll(Rehearsal.Six);
            MatrixPage.Write(Rehearsal.Six, pairs, Array.Empty<Verdict>());
            var open = Known.Unjudged(Array.Empty<Verdict>(), pairs);
            foreach (string line in open) _out.WriteLine(line);
            self.Refresh();
            _out.WriteLine($"{Rehearsal.Six.Count} heroes: {pairs.Count} pairs, {pairs.Sum(p => p.Played)} matches, {pairs.Count(p => p.Flags.Count > 0)} pairs with a flag, {open.Count} verdicts to give, {watch.Elapsed.TotalSeconds:0} seconds, {self.TotalProcessorTime.TotalSeconds:0} on one core");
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

EOFX
cat > /tmp/o/Pairs.cs <<'EOFX'
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Relay.Sim;

namespace Relay.Tools.Matrix
{
    /// <summary>Two buttons against each other, over every scene and every offset.</summary>
    public sealed class PairResult
    {
        public PairResult(MatrixHero a, Press pressA, MatrixHero b, Press pressB) => (A, PressA, B, PressB) = (a, pressA, b, pressB);

        public MatrixHero A { get; }
        public Press PressA { get; }
        public MatrixHero B { get; }
        public Press PressB { get; }

        /// <summary>As the verdicts and the stored fingerprints name it.</summary>
        public string Name => $"{A.Id} {PressA.Name} x {B.Id} {PressB.Name}";

        /// <summary>Simulations played for it, all helpers included.</summary>
        public int Played { get; set; }

        /// <summary>Changes when anything changes that a player could notice in any of these meetings.</summary>
        public ulong Fingerprint { get; set; }

        /// <summary>The numbers of the table. Only meetings in which both stand, aim well and are at full HP count here.</summary>
        public Tally Tally { get; } = new Tally();

        public List<Flag> Flags { get; } = new List<Flag>();
    }

    /// <summary>How the plain meetings of a pair went. By side where there are two.</summary>
    public sealed class Tally
    {
        public int Meetings { get; private set; }
        public int[] Ahead { get; } = new int[2];
        public int[] Damage { get; } = new int[2];

        /// <summary>Meetings in which something of this side was blocked, stopped by a stun, or hit nothing although it does alone.</summary>
        public int[] Blocked { get; } = new int[2];
        public int[] Stopped { get; } = new int[2];
        public int[] Wasted { get; } = new int[2];

        public void Add(Exchange e, Exchange aloneA, Exchange aloneB)
        {
            Meetings++;
            int lead = e.Damage(0) - e.Damage(1);
            if (lead != 0) Ahead[lead > 0 ? 0 : 1]++;
            for (int side = 0; side < 2; side++)
            {
                Damage[side] += e.Damage(side);
                if (e.Count(side, SimEventKind.Blocked) > 0) Blocked[side]++;
                if (e.WasStopped(side)) Stopped[side]++;
                bool hitsAlone = (side == 0 ? aloneA : aloneB).Count(side, SimEventKind.Damage) > 0;
                if (hitsAlone && e.Count(side, SimEventKind.Damage) + e.Count(side, SimEventKind.Blocked) == 0) Wasted[side]++;
            }
        }
    }

    public static class Pairs
    {
        /// <summary>Every button of every hero against every one of every hero, himself included, each pair once.</summary>
        /// <param name="only">For tests that need no more than some of the scenes. The real table has them all.</param>
        public static IReadOnlyList<PairResult> PlayAll(IReadOnlyList<MatrixHero> heroes, Func<StageSet>? stages = null, Predicate<Scene>? only = null)
        {
            var pairs = List(heroes);
            Parallel.ForEach(pairs, pair => Play(pair, stages, only));
            return pairs;
        }

        public static IReadOnlyList<PairResult> List(IReadOnlyList<MatrixHero> heroes)
        {
            var pairs = new List<PairResult>();
            for (int a = 0; a < heroes.Count; a++)
                for (int b = a; b < heroes.Count; b++)
                {
                    var ofA = Press.Of(heroes[a].Def);
                    var ofB = Press.Of(heroes[b].Def);
                    for (int i = 0; i < ofA.Count; i++)
                        for (int j = a == b ? i : 0; j < ofB.Count; j++) pairs.Add(new PairResult(heroes[a], ofA[i], heroes[b], ofB[j]));
                }
            return pairs;
        }

        /// <summary>
        /// The offsets that matter: from a press of the second that is just over when the first presses, to the other way round. Outside of
        /// that the two do not meet.
        /// </summary>
        public static (int First, int Last) Offsets(PairResult pair) => (-pair.PressB.LengthTicks(pair.B.Def), pair.PressA.LengthTicks(pair.A.Def));

        public static void Play(PairResult pair, Func<StageSet>? stages = null, Predicate<Scene>? only = null)
        {
            var hasher = new StateHasher();
            var (first, last) = Offsets(pair);
            foreach (Scene scene in Scene.All(pair.A, pair.PressA, pair.B, pair.PressB))
            {
                if (only?.Invoke(scene) == false) continue;
                scene.WriteTo(hasher);
                bool isPlain = scene == new Scene(scene.DistanceMm);
                var alone = new[] { new Dictionary<int, Exchange>(), new Dictionary<int, Exchange>() };
                var row = new List<Exchange>();
                for (int offset = first; offset <= last; offset++)
                {
                    Exchange e = Meet(offset, swapped: false);
                    Exchange aloneA = Alone(0, offset), aloneB = Alone(1, offset);
                    row.Add(e);
                    e.WriteTo(hasher);
                    pair.Flags.AddRange(Flags.Of(e, aloneA, aloneB, offset));
                    if (isPlain) pair.Tally.Add(e, aloneA, aloneB);
                    if (!e.IsSameAs(Meet(offset, swapped: true))) pair.Flags.Add(new Flag(FlagKind.SeatDecides, -1, scene, offset, 0, 0, pair.Name));
                }
                pair.Flags.AddRange(Flags.OneTick(row, first, (s, offset) => Meet(offset, swapped: false, s)));

                Exchange Meet(int offset, bool swapped, Scene? other = null)
                {
                    pair.Played++;
                    return Exchange.Play(pair.A, pair.PressA, pair.B, pair.PressB, other ?? scene, offset, swapped, stages);
                }

                // Who stands does not care when the button is pressed. Who walks is somewhere else by then.
                Exchange Alone(int side, int offset)
                {
                    int key = scene.Walk == Walk.Stands && scene.OtherWalk == Walk.Stands ? 0 : Math.Max(0, side == 0 ? -offset : offset);
                    if (alone[side].TryGetValue(key, out var known)) return known;
                    pair.Played++;
                    return alone[side][key] = Exchange.Play(pair.A, side == 0 ? pair.PressA : null, pair.B, side == 1 ? pair.PressB : null, scene, side == 0 ? -key : key, stages: stages);
                }
            }
            Causes.OwnUpToTooMany(pair);
            pair.Fingerprint = hasher.Checksum;
        }
    }
}

EOFX
T=Tools/Relay.Tools/Matrix; C=Game/Packages/com.relay.core/Runtime/Sim
mkdir /tmp/n; cp $T/MatrixCommand.cs $T/Pairs.cs /tmp/n; cp -r $C /tmp/simgood
run() { # name
  for v in o n; do cp /tmp/$v/*.cs $T/; dotnet build -c Release Tools/Relay.Tools --nologo 2>&1 | grep "error" | sort -u | head -3
    dotnet run --no-build -c Release --project Tools/Relay.Tools -- matrix rehearse > /tmp/$1.$v 2>&1; echo "$1 $v: $(tail -1 /tmp/$1.$v)"; done
  # what the old one says about pairs with a made-up hero, by kind
  for v in o n; do echo "  kinds $v: $(grep 'no verdict\|broken\|must' /tmp/$1.$v | sed 's/.*: \([A-Za-z]*\) |.*/\1/;' | cut -c1-60 | sort | uniq -c | tr '\n' ';')"; done
  cut -d'|' -f1,2 /tmp/$1.o | grep -v heroes | sort > /tmp/a; cut -d'|' -f1,2 /tmp/$1.n | grep -v heroes | sort > /tmp/b
  echo "  only old:"; comm -23 /tmp/a /tmp/b | head -14; echo "  only new:"; comm -13 /tmp/a /tmp/b | head -5
}
run good
sed -i 's/int damage = hit.Wave == WaveKind.Return/if (hit.SourceId > 3 \&\& target.Hp * 2 < target.MaxHp) takenBp = takenBp * 9 \/ 10;\n            int damage = hit.Wave == WaveKind.Return/' $C/Combat/CombatStage.cs
git diff --stat -- $C | tail -1; run seat
dotnet run --no-build -c Release --project Tools/Relay.Tools -- matrix check 2>&1 | grep -v "changed:" | cut -c1-200 | tail -4
rm -rf $C; cp -r /tmp/simgood $C
sed -i 's/BufferTicks = [0-9]*/BufferTicks = 2/' $C/Casting/CastingStage.cs; run buffer
dotnet run --no-build -c Release --project Tools/Relay.Tools -- matrix check 2>&1 | cut -c1-200 | tail -3
