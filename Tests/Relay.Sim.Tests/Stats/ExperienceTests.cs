using Relay.Sim;

namespace Relay.Sim.Tests.Stats
{
    public class ExperienceTests
    {
        private static readonly Vec2 Here = new(1_000, -2_000);

        private static ExperienceTaker Hero(int id, int awayMm = 0, bool isAlive = true, int level = 1, bool hasPart = false) =>
            new(id, id <= 3 ? Team.Blue : Team.Red, Here + new Vec2(awayMm, 0), isAlive, level, hasPart);

        private static string Text(IEnumerable<ExperienceShare> shares) => string.Join(' ', shares.Select(s => $"{s.HeroId}:{s.Hundredths}"));

        /// <summary>A melee minion 12, alone all of it, two 65% each, three 43% each.</summary>
        [Fact]
        public void A_minion_is_shared_by_who_is_near()
        {
            string Of(UnitKind kind, params ExperienceTaker[] heroes) => Text(ExperienceRules.ForMinion(kind, Team.Red, Here, heroes));
            Assert.Equal("1:1200", Of(UnitKind.MeleeMinion, Hero(1)));
            Assert.Equal("1:800", Of(UnitKind.RangedMinion, Hero(1)));
            Assert.Equal("1:2400", Of(UnitKind.SiegeRam, Hero(1)));
            Assert.Equal("1:780 3:780", Of(UnitKind.MeleeMinion, Hero(3), Hero(1)));
            Assert.Equal("1:516 2:516 3:516", Of(UnitKind.MeleeMinion, Hero(2), Hero(3), Hero(1)));
            // 12 m counts, one more millimetre does not. Neither do the dead, nor the minion's own team.
            Assert.Equal("1:1200", Of(UnitKind.MeleeMinion, Hero(1, 12_000), Hero(2, 12_001), Hero(3, isAlive: false), Hero(4), Hero(5)));
            Assert.Equal("", Of(UnitKind.MeleeMinion, Hero(1, 12_001), Hero(4)));
            // Whoever had the last hit gets his share from any distance, dead too (R119): Rail flies 14 m. He counts as one more to share with.
            Assert.Equal("1:1200", Of(UnitKind.MeleeMinion, Hero(1, 14_000, hasPart: true), Hero(2, 14_000)));
            Assert.Equal("1:780 2:780", Of(UnitKind.MeleeMinion, Hero(1, 14_000, isAlive: false, hasPart: true), Hero(2)));
            Assert.Equal("", Of(UnitKind.MeleeMinion, Hero(4, 100, hasPart: true)));
            Assert.Equal("5:1200", Text(ExperienceRules.ForMinion(UnitKind.MeleeMinion, Team.Blue, Here, new[] { Hero(1), Hero(5) })));
            foreach (var kind in new[] { UnitKind.Gate, UnitKind.Core, UnitKind.Boss }) Assert.Equal("", Of(kind, Hero(1, hasPart: true)));
            foreach (var kind in new[] { UnitKind.Hero, UnitKind.Camp, (UnitKind)99 })
                Assert.Throws<ArgumentOutOfRangeException>(() => Of(kind, Hero(1)));
        }

        /// <summary>30 and 10 for each of his levels. Whoever helped gets it from anywhere, dead too.</summary>
        [Fact]
        public void A_hero_is_shared_by_who_helped_and_who_is_near()
        {
            string Of(int level, params ExperienceTaker[] heroes) => Text(ExperienceRules.ForHero(level, Team.Red, Here, heroes));
            Assert.Equal("1:4000", Of(1, Hero(1, 40_000, hasPart: true)));
            Assert.Equal("1:2600 2:2600", Of(1, Hero(2, 12_000), Hero(1, 40_000, hasPart: true), Hero(3, 12_001), Hero(4)));
            Assert.Equal("1:1720 2:1720 3:1720", Of(1, Hero(1), Hero(2), Hero(3, isAlive: false, hasPart: true)));
            Assert.Equal("", Of(1, Hero(3, isAlive: false), Hero(1, 12_001)));
            // Each by his own level: level 5 is worth 80, 65% of it is 52. For level 1 it is 160%, for level 7 it is 80%.
            Assert.Equal("1:8320 2:4160", Of(5, Hero(1, level: 1), Hero(2, level: 7)));
        }

        [Fact]
        public void Whoever_is_behind_catches_up()
        {
            Assert.Equal(new[] { 100, 100, 120, 140, 160, 180, 200, 200, 200, 200 }, Enumerable.Range(1, 10).Select(dead => ExperienceRules.PercentApart(dead, 1)));
            Assert.Equal(new[] { 100, 100, 80, 60, 40, 40, 40, 40, 40, 40 }, Enumerable.Range(1, 10).Select(own => ExperienceRules.PercentApart(1, own)));
            Assert.Throws<ArgumentOutOfRangeException>(() => ExperienceRules.PercentApart(0, 1));
            Assert.Throws<ArgumentOutOfRangeException>(() => ExperienceRules.PercentApart(1, 11));
        }

        /// <summary>Every share is a whole number of hundredths, for every level, number of heroes and difference.</summary>
        [Fact]
        public void Nothing_is_rounded()
        {
            for (int dead = 1; dead <= 10; dead++)
                for (int own = 1; own <= 10; own++)
                    foreach (int percent in StatTable.SharePercent)
                        Assert.Equal(0, (StatTable.HeroExperience + StatTable.HeroExperiencePerLevel * dead) * percent * ExperienceRules.PercentApart(dead, own) % 100);
        }

        [Fact]
        public void The_order_of_the_heroes_does_not_matter()
        {
            var heroes = new[] { Hero(1, 500, level: 4), Hero(2, 13_000, hasPart: true), Hero(3, 12_000, level: 9), Hero(4, 1), Hero(6, 2) };
            string minion = Text(ExperienceRules.ForMinion(UnitKind.SiegeRam, Team.Red, Here, heroes)), hero = Text(ExperienceRules.ForHero(6, Team.Red, Here, heroes));
            var random = new Random(7);
            for (int i = 0; i < 50; i++)
            {
                var other = heroes.OrderBy(_ => random.Next()).ToArray();
                Assert.Equal(minion, Text(ExperienceRules.ForMinion(UnitKind.SiegeRam, Team.Red, Here, other)));
                Assert.Equal(hero, Text(ExperienceRules.ForHero(6, Team.Red, Here, other)));
            }
        }

        [Fact]
        public void A_camp_pays_who_killed_it() => Assert.Equal((4_800, 2_400), (ExperienceRules.ForCamp(), ExperienceRules.ForCamp(isShared: true)));

        [Fact]
        public void Levels()
        {
            int[] needs = { 0, 60, 140, 240, 360, 500, 660, 840, 1_040, 1_260 };
            for (int level = 2; level <= 10; level++)
            {
                Assert.Equal((level - 1, level), (LevelRules.LevelOf(100 * needs[level - 1] - 1), LevelRules.LevelOf(100 * needs[level - 1])));
                Assert.Equal(20 + 20 * level, needs[level - 1] - needs[level - 2]); // 60, 80, 100 and so on
            }
            Assert.Equal((1, 10), (LevelRules.LevelOf(0), LevelRules.LevelOf(int.MaxValue)));
            Assert.Equal((false, true), (LevelRules.HasUltimate(2), LevelRules.HasUltimate(3)));

            var hero = new HeroLevel();
            Assert.Equal(1, hero.Level);
            foreach (var (more, gained, level) in new[] { (5_999, 0, 1), (1, 1, 2), (30_000, 3, 5), (int.MaxValue, 5, 10), (int.MaxValue, 0, 10) })
            {
                var up = hero.Add(more);
                hero = up.Next;
                Assert.Equal((gained, level), (up.Gained, hero.Level));
            }
            Assert.Equal(126_000, hero.Hundredths);
            Assert.Throws<ArgumentOutOfRangeException>(() => hero.Add(-1));
            Assert.Throws<ArgumentOutOfRangeException>(() => LevelRules.LevelOf(-1));
        }

        [Fact]
        public void Abilities_grow_with_the_level()
        {
            Assert.Equal(new[] { 10_000, 10_400, 10_800, 11_200, 11_600, 12_000, 12_400, 12_800, 13_200, 13_600 }, Enumerable.Range(1, 10).Select(level => LevelRules.AbilityBp(level, false)));
            // 12% more from level 6, 25% in place of it from level 9.
            Assert.Equal(new[] { 10_000, 10_400, 10_800, 11_200, 11_600, 13_200, 13_600, 14_000, 15_700, 16_100 }, Enumerable.Range(1, 10).Select(level => LevelRules.AbilityBp(level, true)));
        }

        /// <summary>
        /// The level times of STATS.md come from whole bot matches, so here is only what the rules alone can say. On the waves of the real
        /// schedule, whose minions fall one after the other from 24 s after it left, 4 s apart: whoever stands alone in a lane and misses nothing is a little faster than that
        /// table on every level, and whoever misses every third wave is slower.
        /// </summary>
        [Fact]
        public void Level_times()
        {
            var measured = new[] { 50, 100, 165, 240, 330, 430, 520, 610, 690 }; // 0:50, 1:40, 2:45, 4:00, 5:30, 7:10, 8:40, 10:10, 11:30
            int[] best = Times(misses: _ => false), sloppy = Times(misses: wave => wave % 3 == 1);
            Assert.Equal(9, best.Length);
            for (int i = 0; i < 9; i++)
                Assert.True(best[i] <= measured[i] && (i >= sloppy.Length || measured[i] <= sloppy[i]) && best[i] >= measured[i] * 3 / 4, $"level {i + 2}: {best[i]}, {measured[i]}, {sloppy.ElementAtOrDefault(i)} s");
            // Two in one lane: 65% each, so each is slower than one alone, and together they get more.
            int[] pair = Times(_ => false, heroes: 2);
            Assert.All(pair.Zip(best), t => Assert.True(t.First >= t.Second));
            Assert.True(pair[4] > best[4]);

            static int[] Times(Func<int, bool> misses, int heroes = 1)
            {
                var hero = new HeroLevel();
                var near = Enumerable.Range(1, heroes).Select(id => Hero(id)).ToArray();
                var times = new List<int>();
                int waves = 0;
                for (int tick = 0; tick < MatchClock.OvertimeTick; tick++)
                {
                    if (WaveSchedule.At(tick) is not Wave wave || misses(waves++)) continue;
                    int fallen = 0;
                    foreach (var (kind, count) in new[] { (UnitKind.MeleeMinion, wave.Melee), (UnitKind.RangedMinion, wave.Ranged), (UnitKind.SiegeRam, wave.Rams) })
                        for (int i = 0; i < count; i++) {
                            var up = hero.Add(ExperienceRules.ForMinion(kind, Team.Red, Here, near)[0].Hundredths);
                            hero = up.Next;
                            for (int gained = up.Gained; gained > 0; gained--) times.Add(tick / Simulation.TicksPerSecond + 24 + 4 * fallen);
                            fallen++;
                        }
                }
                return times.ToArray();
            }
        }
    }
}
