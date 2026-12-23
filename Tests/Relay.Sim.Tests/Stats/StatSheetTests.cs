using System.Globalization;
using Relay.Sim;
using static Relay.Sim.StatKind;

namespace Relay.Sim.Tests.Stats
{
    public class StatSheetTests
    {
        private static StatSource Item(params StatBonus[] bonuses) => new(true, bonuses);
        private static StatSource Other(params StatBonus[] bonuses) => new(false, bonuses);
        private static StatBonus Flat(StatKind stat, int amount) => new(stat, amount);
        private static StatSheet Sheet(HeroStats hero, int level, params StatStack[] stacks) => new(hero, level, stacks);
        private static int[] All(StatSheet s) => Enumerable.Range(0, StatTable.StatCount).SelectMany(i => new[] { s[(StatKind)i], s.Bonus((StatKind)i), s.FromItems((StatKind)i) }).ToArray();

        /// <summary>The table for Michael in STATS.md, level 1, and level 10 worked out by hand from its growth.</summary>
        [Theory]
        [InlineData("Jinwoo", 980, 25, 30, 100, "1.00", 5500, 1322, 38, 39, 127, 1350)]
        [InlineData("Braum", 1100, 35, 32, 92, "0.91", 5000, 1505, 53, 43, 114, 1080)]
        [InlineData("Kite", 830, 18, 26, 76, "1.15", 5400, 1127, 29, 35, 98, 1800)]
        [InlineData("Sable", 865, 18, 28, 68, "0.94", 5100, 1171, 29, 37, 86, 900)]
        [InlineData("Vex", 880, 23, 30, 86, "1.11", 5800, 1204, 36, 39, 113, 1350)]
        [InlineData("Mira", 950, 20, 30, 79, "1.03", 5200, 1274, 31, 39, 97, 900)]
        public void The_six_heroes(string name, int health, int armor, int magicResist, int damage, string perSecond, int speed,
            int health10, int armor10, int magicResist10, int damage10, int attackSpeed10)
        {
            var hero = StatTable.Heroes.Single(h => h.Name == name);
            var first = Sheet(hero, 1);
            Assert.Equal(new[] { health, armor, magicResist, damage, speed, 0 }, new[] { Health, Armor, MagicResist, AttackDamage, MoveSpeed, AttackSpeed }.Select(s => first[s]));
            // Whole ticks: 0.95 and 1.05 a second are not possible with them, 32 ticks are 0.94 and 29 are 1.03.
            Assert.Equal(perSecond, (30.0 / hero.BasicTicks).ToString("0.00", CultureInfo.InvariantCulture));
            var last = Sheet(hero, 10);
            Assert.Equal(new[] { health10, armor10, magicResist10, damage10, speed, attackSpeed10 }, new[] { Health, Armor, MagicResist, AttackDamage, MoveSpeed, AttackSpeed }.Select(s => last[s]));
            Assert.All(Enumerable.Range(0, StatTable.StatCount), i => Assert.Equal((0, 0), (last.Bonus((StatKind)i), last.FromItems((StatKind)i))));
        }

        /// <summary>1.25 and 2.5 a level are kept as hundredths until the end, and then go down.</summary>
        [Fact]
        public void Quarters_are_kept()
        {
            Assert.Equal(new[] { 18, 19, 20, 21, 23, 24, 25, 26, 28, 29 }, Enumerable.Range(1, 10).Select(level => Sheet(StatTable.Kite, level)[Armor]));
            Assert.Equal(new[] { 76, 78, 81, 83, 86, 88, 91, 93, 96, 98 }, Enumerable.Range(1, 10).Select(level => Sheet(StatTable.Kite, level)[AttackDamage]));
        }

        [Fact]
        public void Order_does_not_matter()
        {
            var random = new Random(102);
            for (int round = 0; round < 300; round++)
            {
                // Items, stacks and specs with odd numbers, some beyond every limit.
                int size = round % 10 == 0 ? 1_000_000 : round % 10 == 1 ? 900_000 : 400;
                var stacks = Enumerable.Range(0, 1 + random.Next(9)).Select(_ => new StatStack(new StatSource(random.Next(2) == 0, Enumerable.Range(0, 1 + random.Next(5))
                    .Select(_ => new StatBonus((StatKind)random.Next(StatTable.StatCount), random.Next(-size, size + 1), (StatBonusKind)random.Next(4))).ToArray()), random.Next(round % 10 == 2 ? 60 : 12))).ToArray();
                var hero = StatTable.Heroes[random.Next(6)];
                int level = 1 + random.Next(10);
                var expected = All(Sheet(hero, level, stacks));
                for (int i = 0; i < 6; i++) Assert.Equal(expected, All(Sheet(hero, level, stacks.OrderBy(_ => random.Next()).ToArray())));

                // Five stacks at once, or one after another with other things in between.
                var single = stacks.SelectMany(s => Enumerable.Repeat(new StatStack(s.Source), s.Count)).OrderBy(_ => random.Next()).ToArray();
                Assert.Equal(expected, All(Sheet(hero, level, single)));
            }
        }

        [Fact]
        public void Items_stacks_and_specs()
        {
            var spike = Item(Flat(AttackDamage, 10));
            var mail = Item(Flat(Armor, 20), Flat(Health, 80));
            var grudge = Other(Flat(AttackDamage, 2));

            var plain = Sheet(StatTable.Jinwoo, 1, new(spike), new(mail), new(grudge, 5));
            Assert.Equal((120, 20, 10), (plain[AttackDamage], plain.Bonus(AttackDamage), plain.FromItems(AttackDamage)));
            Assert.Equal((45, 20, 20), (plain[Armor], plain.Bonus(Armor), plain.FromItems(Armor)));
            Assert.Equal((1060, 80, 80), (plain[Health], plain.Bonus(Health), plain.FromItems(Health)));

            // 120% of what items give, but not of stacks, and 6% less of the health of the level: 980 * 0.94 = 921.2, with 80 more 1,001.
            var glassCannon = Other(new(AttackDamage, 2_000, StatBonusKind.OfItems), new(Health, -600, StatBonusKind.OfLevel));
            var spec = Sheet(StatTable.Jinwoo, 1, new(spike, 2), new(mail), new(grudge, 5), new(glassCannon));
            Assert.Equal((134, 34, 24), (spec[AttackDamage], spec.Bonus(AttackDamage), spec.FromItems(AttackDamage)));
            Assert.Equal((1001, 21, 80), (spec[Health], spec.Bonus(Health), spec.FromItems(Health)));

            // Everything: (76 + 10) * 1.16 = 99.76. The archer who shoots 15% slower.
            var longbow = Sheet(StatTable.Kite, 1, new(spike), new(Other(new(AttackDamage, 1_600, StatBonusKind.OfAll), new(AttackSpeed, -1_500))));
            Assert.Equal((99, 23, -1_500), (longbow[AttackDamage], longbow.Bonus(AttackDamage), longbow[AttackSpeed]));

            // Two shares of one kind are added, not multiplied: 100 * 1.4 and not 1.44. And one rounding, not one for each source.
            var share = Other(new StatBonus(AttackDamage, 2_000, StatBonusKind.OfAll));
            Assert.Equal(140, Sheet(StatTable.Jinwoo, 1, new(share), new(share))[AttackDamage]);
            var third = Item(Flat(Armor, 1));
            Assert.Equal(25 + 3, Sheet(StatTable.Jinwoo, 1, new(third, 3), new(Other(new StatBonus(Armor, 3_300, StatBonusKind.OfItems))))[Armor]); // 3.99
        }

        [Fact]
        public void Abilities_grow_with_level_and_items()
        {
            StatSheet Jinwoo(int level) => Sheet(StatTable.Jinwoo, level, new StatStack(Item(Flat(AttackDamage, 30))));
            int Of(StatSheet sheet, AmountId id) => sheet.AmountOf(sheet.Hero.Ability(id));

            // Each jab 55 +25% AD, the cross 200 +90%, the dragon 300 +120%. The AD of the level is not in it.
            Assert.Equal(new[] { 62, 227, 336 }, new[] { AmountId.Jab, AmountId.Cross, AmountId.Dragon }.Select(n => Of(Jinwoo(1), n)));
            // Level 5: 116%, so 63.8 + 7.5, 232 + 27, 348 + 36. Rounded once: 71.3 and not 63 + 7.
            Assert.Equal(new[] { 71, 259, 384 }, new[] { AmountId.Jab, AmountId.Cross, AmountId.Dragon }.Select(n => Of(Jinwoo(5), n)));
            Assert.Equal(new[] { 300, 312, 324, 336, 348, 396, 408, 420, 471, 483 }, Enumerable.Range(1, 10).Select(level => Of(Sheet(StatTable.Jinwoo, level), AmountId.Dragon)));
            // The steps at 6 and 9 are for R alone. The cross of Q goes on with 4% a level.
            Assert.Equal(new[] { 200, 208, 216, 224, 232, 240, 248, 256, 264, 272 }, Enumerable.Range(1, 10).Select(level => Of(Sheet(StatTable.Jinwoo, level), AmountId.Cross)));
            Assert.Equal(new[] { 100, 116, 120, 136 }, new[] { 1, 5, 6, 10 }.Select(level => Of(Sheet(StatTable.Braum, level), AmountId.Shoulder)));

            // Stacks and specs count for AD too, not only items: 55 + 25% of 40 is 65.
            Assert.Equal(65, Of(Sheet(StatTable.Jinwoo, 1, new(Item(Flat(AttackDamage, 30))), new(Other(Flat(AttackDamage, 2)), 5)), AmountId.Jab));

            // Braum's magic counts health from items: not from the level and not from stacks. 8% of 180 is 14.4.
            var braum = Sheet(StatTable.Braum, 1, new(Item(Flat(Health, 180))), new(Other(Flat(Health, 500))));
            Assert.Equal(new[] { 114, 184, 155 }, new[] { AmountId.Shoulder, AmountId.Rampart, AmountId.Sweep }.Select(n => Of(braum, n)));
            // 165 +70% of 50, a shield of 90 +40%.
            var sable = Sheet(StatTable.Sable, 1, new StatStack(Item(Flat(AbilityPower, 50))));
            Assert.Equal(new[] { 200, 110 }, new[] { AmountId.SableQ, AmountId.SableShield }.Select(n => Of(sable, n)));
            Assert.Throws<ArgumentException>(() => StatTable.Kite.Ability(AmountId.Jab));
        }

        [Fact]
        public void Every_stat_has_its_ends()
        {
            StatSheet Extreme(int amount) => Sheet(StatTable.Braum, 10, Enumerable.Range(0, StatTable.StatCount)
                .SelectMany(i => new[] { Item(Flat((StatKind)i, amount)), Other(Flat((StatKind)i, amount)), Other(new[] { StatBonusKind.OfAll, StatBonusKind.OfItems, StatBonusKind.OfLevel }.Select(k => new StatBonus((StatKind)i, amount, k)).ToArray()) })
                .Select(s => new StatStack(s, 1_000_000)).ToArray());
            int[] shares = { (int)CritChance, (int)ArmorPenetration, (int)MagicPenetration, (int)Tenacity };
            Assert.All(Enumerable.Range(0, StatTable.StatCount), i => Assert.Equal(shares.Contains(i) ? 10_000 : 1_000_000, Extreme(1_000_000)[(StatKind)i]));
            var worst = Extreme(-1_000_000);
            Assert.All(Enumerable.Range(0, StatTable.StatCount), i => Assert.Equal(i switch { (int)Health => 1, _ => 0 }, worst[(StatKind)i]));
            Assert.Equal(1, worst.Basic);
            // Down is down below zero too: 1% slower and that a third more is 1.33%, so 1.34.
            Assert.Equal(-134, Sheet(StatTable.Kite, 1, new(Other(Flat(AttackSpeed, -100))), new(Other(new StatBonus(AttackSpeed, 3_333, StatBonusKind.OfAll))))[AttackSpeed]);
            // More than all, and then less again: the limit is only for the sum, or the order would matter.
            int[] much = { 900_000, 900_000, -900_000 };
            Assert.All(new[] { much, much.Reverse() }, order => Assert.Equal(900_000, Sheet(StatTable.Kite, 1, order.Select(a => new StatStack(Item(Flat(AbilityPower, a)))).ToArray())[AbilityPower]));
            // Without a share that takes everything away, the slowest is a tenth of his attacks.
            Assert.Equal(-9_000, Sheet(StatTable.Kite, 1, new StatStack(Item(Flat(AttackSpeed, -50_000))))[AttackSpeed]);
        }

        [Fact]
        public void Nonsense_is_refused()
        {
            var none = Array.Empty<StatStack>();
            Assert.Throws<ArgumentOutOfRangeException>(() => new StatSheet(StatTable.Kite, 0, none));
            Assert.Throws<ArgumentOutOfRangeException>(() => new StatSheet(StatTable.Kite, 11, none));
            Assert.Throws<ArgumentNullException>(() => new StatSheet(null!, 1, none));
            Assert.Throws<ArgumentNullException>(() => new StatSheet(StatTable.Kite, 1, null!));
            Assert.Throws<ArgumentException>(() => new StatSheet(StatTable.Kite, 1, new StatStack[1]));
            Assert.Throws<ArgumentOutOfRangeException>(() => new StatBonus((StatKind)StatTable.StatCount, 1));
            Assert.Throws<ArgumentOutOfRangeException>(() => new StatBonus(Armor, 1, (StatBonusKind)4));
            Assert.Throws<ArgumentOutOfRangeException>(() => new StatBonus(Armor, 1_000_001));
            Assert.Throws<ArgumentOutOfRangeException>(() => new StatBonus(Armor, -1_000_001));
            Assert.Throws<ArgumentOutOfRangeException>(() => new StatStack(Item(), -1));
            Assert.Throws<ArgumentOutOfRangeException>(() => new StatStack(Item(), 1_000_001));
        }

        [Fact]
        public void The_table_knows_every_stat() => Assert.Equal(Enumerable.Range(0, StatTable.StatCount).Select(i => (StatKind)i), Enum.GetValues<StatKind>());
    }
}
