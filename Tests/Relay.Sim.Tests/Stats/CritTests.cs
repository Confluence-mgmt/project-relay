using Relay.Sim;

namespace Relay.Sim.Tests.Stats
{
    /// <summary>Crits by chance (ruling R123).</summary>
    public class CritTests
    {
        private static bool[] Throw(ulong seed, int hero, int chance, int count)
        {
            var dice = new CritDice();
            var crits = new bool[count];
            for (int i = 0; i < count; i++) (dice, crits[i]) = dice.Release(seed, hero, chance);
            return crits;
        }

        /// <summary>The sheet says 25%, so one of four it is, for every hero, every seed and every chance.</summary>
        [Fact]
        public void In_the_long_run_the_sheet_is_right()
        {
            foreach (int chance in new[] { 100, 1_000, 2_500, 5_000, 7_500, 9_900 })
                for (int hero = 1; hero <= 6; hero++)
                {
                    int crits = Enumerable.Range(1, 40).Sum(seed => Throw((ulong)seed, hero, chance, 1_000).Count(c => c));
                    Assert.InRange(crits, 4 * chance - 250, 4 * chance + 250); // of 40,000
                }
        }

        [Fact]
        public void None_and_all()
        {
            Assert.DoesNotContain(true, Throw(1, 1, 0, 1_000));
            Assert.DoesNotContain(false, Throw(1, 1, 10_000, 1_000));
            Assert.DoesNotContain(false, Throw(1, 1, 25_000, 1_000)); // more than all is all
            Assert.Throws<ArgumentOutOfRangeException>(() => new CritDice().Release(1, 1, -1));
            foreach (int id in new[] { 0, 7, 101 }) Assert.Throws<ArgumentOutOfRangeException>(() => new CritDice().Release(1, id, 2_500));
        }

        /// <summary>Nobody can count them out: the gaps differ, two in a row happen, and so do long waits. But both are rarer than with plain dice.</summary>
        [Fact]
        public void It_is_luck_and_not_only_luck()
        {
            var gaps = new List<int>();
            for (ulong seed = 1; seed <= 200; seed++)
            {
                int last = -1;
                var crits = Throw(seed, 1, 2_500, 400);
                for (int i = 0; i < crits.Length; i++)
                {
                    if (!crits[i]) continue;
                    if (last >= 0) gaps.Add(i - last);
                    last = i;
                }
            }
            double Share(Func<int, bool> of) => 100.0 * gaps.Count(of) / gaps.Count;
            // Plain dice: 25% come at once and 5.6% take longer than ten.
            Assert.InRange(Share(g => g == 1), 8, 20);
            Assert.InRange(Share(g => g > 10), 0.1, 2.5);
            Assert.All(new[] { 2, 3, 4, 5, 6 }, gap => Assert.InRange(Share(g => g == gap), 5, 30));
        }

        /// <summary>By hand: 25%, and a fifth of what is owed on top. Five misses are as much as it looks back.</summary>
        [Fact]
        public void Misses_help_and_a_crit_costs()
        {
            var dice = new CritDice();
            Assert.Equal(2_500, dice.ChanceBp(2_500));
            ulong unlucky = Enumerable.Range(1, 100_000).Select(s => (ulong)s).First(s => !Throw(s, 1, 2_500, 8).Contains(true));
            var chances = new List<int>();
            for (int i = 0; i < 8; i++)
            {
                chances.Add(dice.ChanceBp(2_500));
                dice = dice.Release(unlucky, 1, 2_500).Next;
            }
            Assert.Equal(new[] { 2_500, 3_000, 3_500, 4_000, 4_500, 5_000, 5_000, 5_000 }, chances);

            ulong lucky = Enumerable.Range(1, 1_000).Select(s => (ulong)s).First(s => Throw(s, 1, 2_500, 1)[0]);
            dice = new CritDice().Release(lucky, 1, 2_500).Next;
            Assert.Equal((-7_500, 1_000), (dice.OwedBp, dice.ChanceBp(2_500)));

            // He sells the item: nothing is thrown, and nothing is forgotten.
            Assert.Equal((dice, false), dice.Release(lucky, 1, 0));
        }

        /// <summary>The same match gives the same crits. Another seed, another hero or another basic does not.</summary>
        [Fact]
        public void A_replay_has_the_same_crits()
        {
            Assert.Equal(Throw(7, 3, 2_500, 500), Throw(7, 3, 2_500, 500));
            Assert.NotEqual(Throw(7, 3, 2_500, 500), Throw(8, 3, 2_500, 500));
            Assert.NotEqual(Throw(7, 3, 2_500, 500), Throw(7, 4, 2_500, 500));

            // Pinned, so that a server and a replay on another computer mean the same.
            Assert.Equal("0 5 12 15 18 25 26 27 35 36 40 46 48 54 55", string.Join(' ', Throw(20_261_223, 1, 2_500, 60).Select((c, i) => (c, i)).Where(x => x.c).Select(x => x.i)));
        }
    }
}
