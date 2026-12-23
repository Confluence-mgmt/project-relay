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
        /// <param name="bothSeats">See <see cref="Play"/>.</param>
        public static IReadOnlyList<PairResult> PlayAll(IReadOnlyList<MatrixHero> heroes, Func<StageSet>? stages = null, Predicate<Scene>? only = null, bool bothSeats = true)
        {
            var pairs = List(heroes);
            Parallel.ForEach(pairs, pair => Play(pair, stages, only, bothSeats));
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

        /// <param name="bothSeats">False: every meeting is played once, and only those of the first scene also from the other seats. So it costs half, and all that can be
        /// missing is a <see cref="FlagKind.SeatDecides"/>, which may never happen anyway.</param>
        public static void Play(PairResult pair, Func<StageSet>? stages = null, Predicate<Scene>? only = null, bool bothSeats = true)
        {
            var hasher = new StateHasher();
            var (first, last) = Offsets(pair);
            bool swaps = true;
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
                    if (swaps && !e.IsSameAs(Meet(offset, swapped: true))) pair.Flags.Add(new Flag(FlagKind.SeatDecides, -1, scene, offset, 0, 0, pair.Name));
                }
                swaps = bothSeats;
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
