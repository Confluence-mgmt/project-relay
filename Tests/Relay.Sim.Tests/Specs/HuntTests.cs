using Relay.Sim;

namespace Relay.Sim.Tests.Specs
{
    /// <summary>"The hunt, in full" of TREES.md, line by line. Kite is hero 3, her enemies are 4, 5 and 6.</summary>
    public class HuntTests
    {
        private static HuntState After(HuntState hunt, params int[] fallen) => hunt.After(fallen, false);
        private static HuntState Died(HuntState hunt, params int[] fallen) => hunt.After(fallen, true);
        private static (int, int) Of(HuntState hunt) => (hunt.Finished, hunt.Heads);

        /// <summary>A Kite of her own, asked as the match will do it.</summary>
        private sealed class Hunter
        {
            public SpecMemory Memory { get; } = new();

            public void Tick(params int[] fallen) => SpecRules.EndTick(At(), fallen, false);
            public void Die() => SpecRules.EndTick(At(), Array.Empty<int>(), true);
            public int Attack => At().Sheet[StatKind.AttackDamage] - 76;

            private SpecHero At()
            {
                var spec = new HeroSpec(SpecId.Hunter);
                var stats = new List<StatStack>();
                SpecRules.AddStats(spec, Memory, 0, stats);
                return new SpecHero(3, spec, new StatSheet(StatTable.Kite, 1, stats), Memory);
            }
        }

        /// <summary>5 for each head, 20 for each finished hunt, and at most 60.</summary>
        [Fact]
        public void Three_different_heads_finish_it()
        {
            var kite = new Hunter();
            var seen = new List<(int, int, int)>();
            foreach (int id in new[] { 4, 4, 6, 4, 5, 5, 6, 4, 4, 5, 6, 5 })
            {
                kite.Tick(id);
                seen.Add((kite.Memory.Hunt.Finished, kite.Memory.Hunt.Heads, kite.Attack));
            }
            Assert.Equal(new[] { (0, 1, 5), (0, 1, 5), (0, 2, 10), (0, 2, 10), (1, 0, 20), (1, 1, 25), (1, 2, 30), (2, 0, 40), (2, 1, 45), (2, 2, 50), (3, 0, 60), (3, 0, 60) }, seen);
            Assert.True(kite.Memory.Hunt.IsOver);
            // Then there is nothing left to lose either.
            kite.Die();
            Assert.Equal(((3, 0), 60), (Of(kite.Memory.Hunt), kite.Attack));
        }

        [Fact]
        public void Her_death_takes_the_last_head()
        {
            var hunt = After(After(After(After(new HuntState(), 4, 5, 6), 5), 4));
            Assert.Equal(((1, 2), true, true, false), (Of(hunt), hunt.Has(4), hunt.Has(5), hunt.Has(6)));
            hunt = Died(hunt);
            Assert.Equal(((1, 1), false, true), (Of(hunt), hunt.Has(4), hunt.Has(5))); // the 4 came last
            hunt = Died(hunt);
            Assert.Equal((1, 0), Of(hunt));
            Assert.Equal((1, 0), Of(Died(hunt)));
        }

        [Fact]
        public void Whoever_falls_with_her_gives_no_head()
        {
            var hunt = After(After(new HuntState(), 6), 4);
            var after = Died(hunt, 5);
            Assert.Equal(((0, 1), true), (Of(after), after.Has(6)));
        }

        /// <summary>Two of one tick are judged by the hunt as it was, in whatever order they come.</summary>
        [Fact]
        public void Several_on_one_tick()
        {
            foreach (var order in new[] { new[] { 4, 5 }, new[] { 5, 4 } })
            {
                // Both are heads. The higher number is the last one, for both teams alike.
                var two = After(new HuntState(), order);
                Assert.Equal((0, 2), Of(two));
                Assert.True(Died(two).Has(4));
                // With 4 and 6 in hand, 5 finishes it. 4 was no head of that hunt and is none of the next.
                Assert.Equal((1, 0), Of(After(After(After(new HuntState(), 4), 6), order)));
            }
            Assert.Equal((1, 0), Of(After(new HuntState(), 6, 4, 5)));
            // Four and five finish it together: no head is left over.
            Assert.Equal((1, 0), Of(After(After(new HuntState(), 6), 5, 4)));
            Assert.Equal((0, 0), Of(After(new HuntState())));
        }

        [Fact]
        public void The_last_missing_one_is_warned()
        {
            bool[] Bows(HuntState hunt) => new[] { 4, 5, 6 }.Select(hunt.IsLastMissing).ToArray();
            var hunt = After(new HuntState(), 5);
            Assert.Equal(new[] { false, false, false }, Bows(hunt));
            Assert.Equal(new[] { true, false, false }, Bows(After(hunt, 6)));
            Assert.Equal(new[] { false, false, false }, Bows(After(hunt, 6, 4)));
        }

        /// <summary>As the gold is shared: she killed him, or had a part in it in the last 8 s.</summary>
        [Fact]
        public void What_is_a_part()
        {
            HeroContact Hit(int hero, int tick, bool isDamage = true) => new(hero, tick, isDamage);
            bool Part(int killer, params HeroContact[] contacts) => HuntState.HadPart(3, 1_000, killer, contacts);
            Assert.True(Part(3));
            Assert.True(Part(1, Hit(3, 761), Hit(1, 1_000)));
            Assert.False(Part(1, Hit(3, 760), Hit(1, 1_000)));
            Assert.True(Part(1, Hit(3, 900, isDamage: false))); // a slow is a part
            Assert.False(Part(1, Hit(2, 900)));
            // A gate had the last blow: it belongs to whoever hurt him.
            Assert.True(Part(EntityIds.None, Hit(3, 900)));
            Assert.True(Part(EntityIds.None, Hit(3, 900), Hit(1, 950)));
            // Without anybody's damage there is no kill, so a slow alone is no head. The gold says the same.
            Assert.False(Part(EntityIds.None, Hit(3, 900, isDamage: false)));
        }

        [Fact]
        public void Nonsense_is_refused() => Assert.Throws<ArgumentOutOfRangeException>(() => After(new HuntState(), 101));
    }
}
