using Relay.Sim;
using F = Relay.Sim.StatFormulas;

namespace Relay.Sim.Tests.Stats
{
    public class StatFormulaTests
    {
        private const int Full = 10_000;
        private static int Hit(int before, int resist) => F.Damage(before, Full, Full, resist);

        /// <summary>STATS.md: 25 armor lets 80% through, 100 armor half, a gate at 10:00 with 120 armor 45%. It is League's 100 / (100 + armor).</summary>
        [Theory]
        [InlineData(100, 0, 100)]
        [InlineData(100, 25, 80)]
        [InlineData(100, 100, 50)]
        [InlineData(100, 120, 45)]
        [InlineData(1000, 300, 250)]
        [InlineData(55, 35, 41)]    // a jab on Braum is 40.7: to the nearest and not down
        [InlineData(100, 35, 74)]   // 74.07
        [InlineData(3, 100, 2)]     // a half goes up
        [InlineData(1, 100, 1)]
        [InlineData(1, 101, 1)]     // under a half, but never 0
        public void Damage(int before, int resist, int expected) => Assert.Equal(expected, Hit(before, resist));

        /// <summary>"Each point is worth 1% more health." Jinwoo with 880 health and 25 armor stands as much as 1,100 health without.</summary>
        [Fact]
        public void A_point_of_armor_is_one_percent_of_health()
        {
            Assert.Equal(880, Hit(1_100, 25));
            for (int armor = 0; armor <= 400; armor++) Assert.Equal(1_000, Hit(1_000 + 10 * armor, armor));
        }

        [Fact]
        public void All_of_it_is_divided_once()
        {
            // A block's 40%, a brace's 65%, 38 armor: 127 * 1.4 * 0.65 / 1.38 = 83.7. Rounded down at each step it would be 82.
            Assert.Equal(84, F.Damage(127, 14_000, 6_500, 38));
            for (int before = 1; before < 300; before += 7)
                for (int attacker = 7_000; attacker <= 16_000; attacker += 1_111)
                    for (int resist = 0; resist < 200; resist += 13)
                        Assert.Equal(Math.Max(1, (int)Math.Round(before * (decimal)attacker * 6_500 / (1_000_000m * (100 + resist)), MidpointRounding.AwayFromZero)), F.Damage(before, attacker, 6_500, resist));
        }

        /// <summary>League's order: the share first, lethality second. The other way round 100 armor against 25% and 12 would be 66.</summary>
        [Theory]
        [InlineData(100, 2_500, 12, 63)]
        [InlineData(100, 0, 0, 100)]
        [InlineData(100, 3_000, 0, 70)]
        [InlineData(35, 2_500, 0, 26)]  // 26.25
        [InlineData(10, 2_500, 12, 0)]  // never below 0
        [InlineData(100, 10_000, 0, 0)]
        [InlineData(-40, 0, 0, 0)]
        public void Penetration(int resist, int shareBp, int lethality, int expected) => Assert.Equal(expected, F.ResistThatCounts(resist, shareBp, lethality));

        [Fact]
        public void Each_kind_meets_its_own_resist()
        {
            StatSheet With(HeroStats hero, params StatBonus[] bonuses) => new(hero, 1, new StatStack[] { new(new StatSource(true, bonuses)) });
            var braum = With(StatTable.Braum); // 35 armor, 32 magic resist
            var jinwoo = With(StatTable.Jinwoo);
            Assert.Equal((741, 758, 1_000), (F.Damage(1_000, HitKind.Physical, jinwoo, braum), F.Damage(1_000, HitKind.Magic, jinwoo, braum), F.Damage(1_000, HitKind.True, jinwoo, braum)));
            // 12 lethality helps only the physical hit (23 left), 50% magic penetration only the magic one (16 left).
            var sharp = With(StatTable.Jinwoo, new(StatKind.Lethality, 12), new(StatKind.MagicPenetration, 5_000));
            Assert.Equal((813, 862, 1_000), (F.Damage(1_000, HitKind.Physical, sharp, braum), F.Damage(1_000, HitKind.Magic, sharp, braum), F.Damage(1_000, HitKind.True, sharp, braum)));
            var tank = With(StatTable.Jinwoo, new StatBonus(StatKind.ArmorPenetration, 2_000));
            Assert.Equal(781, F.Damage(1_000, HitKind.Physical, tank, braum)); // 28 left
            Assert.Equal(1_094, F.Damage(1_000, HitKind.Physical, tank, braum, attackerBp: 14_000)); // 1,093.75
            Assert.Throws<ArgumentOutOfRangeException>(() => F.Damage(1, (HitKind)0, tank, braum));
        }

        /// <summary>100 haste is half the time, 25 a fifth less, 50 a third less: League's 100 / (100 + haste). Up to a whole tick.</summary>
        [Theory]
        [InlineData(300, 0, 300)]
        [InlineData(300, 100, 150)]
        [InlineData(300, 25, 240)]
        [InlineData(300, 50, 200)]
        [InlineData(300, 7, 281)]   // 280.4
        [InlineData(1_650, 20, 1_375)]
        [InlineData(1, 500, 1)]
        [InlineData(0, 50, 0)]
        public void Haste(int ticks, int haste, int expected) => Assert.Equal(expected, F.CooldownTicks(ticks, haste));

        /// <summary>Each point of haste is worth the same: 1% more casts in the same time.</summary>
        [Fact]
        public void Every_point_of_haste_is_worth_the_same()
        {
            for (int haste = 0; haste <= 300; haste++) Assert.Equal(1_000, F.CooldownTicks(10 * (100 + haste), haste));
        }

        [Theory]
        [InlineData(2_600, 0, 2_600)]
        [InlineData(3_150, 0, 3_150)]   // Sable, 31 ticks and a half
        [InlineData(2_600, 300, 2_524)]    // 3% is 0.76 of a tick, and counts
        [InlineData(3_000, 1_400, 2_631)]  // 2,631.57 down
        [InlineData(3_000, 10_000, 1_500)]
        [InlineData(3_000, 15_000, 1_200)] // 2.5 a second, the cap
        [InlineData(2_600, 90_000, 1_200)]
        [InlineData(2_600, -1_500, 3_058)] // the Longbow
        [InlineData(3_000, int.MinValue, 30_000)]
        public void Attack_speed(int hundredths, int bp, int expected) => Assert.Equal(expected, F.BasicHundredths(hundredths, bp));

        [Theory]
        [InlineData(6, 0, 6)]
        [InlineData(6, 200, 6)]        // Kite at level 2: 5.88
        [InlineData(6, 900, 6)]        // 5.504
        [InlineData(6, 910, 5)]        // 5.4995
        [InlineData(9, 2_000, 8)]      // 7.5, a half goes up
        [InlineData(9, 1_400, 8)]      // 7.89
        [InlineData(6, 15_000, 3)]
        [InlineData(9, 1_000_000, 3)]
        [InlineData(6, -1_500, 7)]
        public void Windup(int ticks, int bp, int expected) => Assert.Equal(expected, F.WindupTicks(ticks, bp));

        /// <summary>Over 100 attacks no hundredth is lost, and no single wait is off by a tick or more.</summary>
        [Theory]
        [InlineData(2_600, 300)]
        [InlineData(2_600, 100)]
        [InlineData(3_000, 1_350)]
        [InlineData(3_300, 1_080)]
        [InlineData(3_150, 0)]
        [InlineData(2_600, 60_000)]
        public void Hundredths_add_up(int hundredths, int bp)
        {
            int each = F.BasicHundredths(hundredths, bp), sum = 0;
            var pace = new AttackPace();
            for (int i = 1; i <= 100; i++)
            {
                int wait;
                (pace, wait) = pace.Attack(each, isUnbroken: true);
                Assert.InRange(wait, each / 100, each / 100 + 1);
                Assert.True(wait >= 12);
                sum += wait;
                Assert.Equal(i * each / 100, sum);
            }
            Assert.Equal(each, sum);
        }

        [Fact]
        public void A_pause_forgets_the_hundredths()
        {
            var first = new AttackPace().Attack(2_560, true);
            Assert.Equal((60, 25), (first.Next.LeftHundredths, first.Ticks));
            var paused = first.Next.Attack(2_560, false); // carried on it would be 26
            Assert.Equal((60, 25), (paused.Next.LeftHundredths, paused.Ticks));
            var unbroken = first.Next.Attack(2_560, true);
            Assert.Equal((20, 26), (unbroken.Next.LeftHundredths, unbroken.Ticks));
            Assert.Throws<ArgumentOutOfRangeException>(() => new AttackPace().Attack(0, true));
        }

        /// <summary>25% is every fourth hit, 50% every second one, and nobody is ever surprised.</summary>
        [Theory]
        [InlineData(0, "")]
        [InlineData(2_500, "4 8 12 16 20")]
        [InlineData(5_000, "2 4 6 8 10 12 14 16 18 20")]
        [InlineData(1_200, "9 17")]             // 108, 100 after eight more
        [InlineData(3_700, "3 6 9 11 14 17 19")]
        [InlineData(10_000, "1 2 3 4 5 6 7 8 9 10 11 12 13 14 15 16 17 18 19 20")]
        [InlineData(25_000, "1 2 3 4 5 6 7 8 9 10 11 12 13 14 15 16 17 18 19 20")]
        public void Crit_meter(int chance, string crits)
        {
            var meter = new CritMeter();
            var seen = new List<int>();
            for (int i = 1; i <= 20; i++)
            {
                bool glows = meter.IsNext(chance);
                bool isCrit;
                (meter, isCrit) = meter.Release(chance);
                Assert.Equal(glows, isCrit);
                if (glows) seen.Add(i);
                Assert.InRange(meter.FilledBp, 0, 9_999);
            }
            Assert.Equal(crits, string.Join(' ', seen));
        }

        [Fact]
        public void The_meter_keeps_what_is_left_when_the_chance_changes()
        {
            var meter = new CritMeter();
            for (int i = 0; i < 3; i++) meter = meter.Release(2_500).Next;
            Assert.False(meter.IsNext(0)); // sold it
            meter = meter.Release(0).Next;
            Assert.Equal(7_500, meter.FilledBp);
            var last = meter.Release(3_000);
            Assert.Equal((500, true), (last.Next.FilledBp, last.IsCrit));
            Assert.Throws<ArgumentOutOfRangeException>(() => meter.Release(-1));
        }

        [Fact]
        public void Crit()
        {
            Assert.Equal(200, F.Crit(100));
            Assert.Equal(232, F.Crit(101, 23_000)); // 232.3
            Assert.Equal(160, Hit(F.Crit(100), 25));
        }

        [Fact]
        public void Lifesteal_and_healing()
        {
            Assert.Equal(7, F.Lifesteal(79, 1_000)); // 7.9
            Assert.Equal(0, F.Lifesteal(9, 1_000));
            Assert.Equal(0, F.Lifesteal(0, 10_000));
            Assert.Equal((70, 42, 84, 50), (F.Healing(70, 0, false), F.Healing(70, 0, true), F.Healing(70, 2_000, false), F.Healing(70, 2_000, true)));
            // One division: 9 * 1.2 * 0.6 = 6.48. Two would be 10 * 0.6 = 6 as well, but 14 * 1.2 * 0.6 = 10.08 and not 9.
            Assert.Equal(10, F.Healing(14, 2_000, true));
            Assert.Equal(0, F.Healing(1, 0, true));
        }

        [Fact]
        public void Tenacity()
        {
            Assert.Equal((15, 12, 16, 0), (F.HeldTicks(15, 0), F.HeldTicks(15, 2_000), F.HeldTicks(21, 2_000), F.HeldTicks(15, 10_000))); // 16.8
        }

        [Fact]
        public void Health_when_the_most_changes()
        {
            // An item of 100 health heals by 100, a level by what it adds. A dead hero stays dead, and remembers it all the same.
            Assert.Equal(((590, 980), (918, 918), (0, 980)), (F.HealthAfterChange(490, 880, 980), F.HealthAfterChange(880, 880, 918), F.HealthAfterChange(0, 880, 980)));
            // Less only cuts off what is above it.
            Assert.Equal(((827, 880), (500, 880), (1, 880)), (F.HealthAfterChange(880, 880, 827), F.HealthAfterChange(500, 880, 827), F.HealthAfterChange(1, 880, 827)));
            // Up again: only what is above the highest of this life counts.
            Assert.Equal(((500, 880), (520, 900)), (F.HealthAfterChange(500, 880, 880), F.HealthAfterChange(500, 880, 900)));
            // The Smith: 15% of Jinwoo is 132, 12% back 105.6.
            Assert.Equal((132, 105), (F.OfHealth(880, StatTable.SmithStrikeBp), F.OfHealth(880, StatTable.SmithReturnBp)));
        }

        /// <summary>With shares, two hundred changes of a spec that costs 6% once healed a hero from 100 to 312.</summary>
        [Fact]
        public void Nobody_heals_by_changing_to_and_fro()
        {
            var random = new Random(95);
            for (int round = 0; round < 200; round++)
            {
                int start = 1 + random.Next(1_000), health = start, highest = 1_000, first = 1_000;
                for (int i = 0; i < 200; i++)
                {
                    int max = 1 + random.Next(1_500);
                    int before = highest;
                    (health, highest) = F.HealthAfterChange(health, highest, max);
                    Assert.InRange(health, 1, max);
                    Assert.Equal(Math.Max(before, max), highest);
                    // All he ever got is what the highest grew by.
                    Assert.True(health <= start + highest - first);
                }
            }
            var spec = (Health: 100, Highest: 1_000);
            for (int i = 0; i < 200; i++) spec = F.HealthAfterChange(spec.Health, spec.Highest, i % 2 == 0 ? 940 : 1_000);
            Assert.Equal((100, 1_000), spec);
        }

        [Fact]
        public void Extremes()
        {
            int[] any = { 0, 1, 2, 99, 9_999, 10_000, 65_535, 999_999, 1_000_000, 1_000_001, int.MaxValue - 1, int.MaxValue };
            foreach (int a in any)
                foreach (int b in any)
                {
                    foreach (int c in any)
                    {
                        foreach (int d in any)
                        {
                            Assert.InRange(F.Damage(a, b, c, d), 1, 1_000_000);
                            Assert.InRange(F.BeforeDefence(a, b, c, d), 1, 1_000_000);
                        }
                        Assert.InRange(F.ResistThatCounts(a, b, c), 0, Math.Min(a, 1_000_000));
                        // More resist never makes a hit worse for the target, more damage never better.
                        if (a <= b) Assert.True(F.Damage(c, 10_000, 10_000, a) >= F.Damage(c, 10_000, 10_000, b) && F.Damage(a, 10_000, 10_000, c) <= F.Damage(b, 10_000, 10_000, c));
                    }
                    Assert.InRange(F.Healing(a, b, true), 0, F.Healing(a, b, false));
                    Assert.InRange(F.Lifesteal(a, b), 0, 1_000_000);
                    Assert.InRange(F.Crit(a, b), 1, 1_000_000);
                    Assert.InRange(F.CooldownTicks(a, b), a == 0 ? 0 : 1, Math.Max(a, 1));
                    Assert.InRange(F.HeldTicks(a, b), 0, a);
                    if (a == 0) continue;
                    foreach (int speed in new[] { b, -b })
                    {
                        Assert.InRange(F.BasicHundredths(a, speed), 1_200, int.MaxValue);
                        Assert.InRange(F.WindupTicks(a, speed), 3, int.MaxValue);
                        var pace = new AttackPace();
                        for (int i = 0; i < 3; i++)
                        {
                            int ticks;
                            (pace, ticks) = pace.Attack(F.BasicHundredths(a, speed), true);
                            Assert.InRange(ticks, 12, int.MaxValue);
                        }
                    }
                    if (b >= 1) Assert.Equal((b, Math.Max(a, b)), F.HealthAfterChange(a, a, b)); // full stays full
                }

            // A resist below zero is none, so nobody is hurt more for it. Every other number below zero is a mistake.
            Assert.Equal(100, Hit(100, int.MinValue));
            Assert.Equal(0, F.ResistThatCounts(int.MinValue, int.MaxValue, int.MinValue));
            Assert.Throws<ArgumentOutOfRangeException>(() => Hit(-1, 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => F.Damage(1, -1, Full, 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => F.Damage(1, Full, -1, 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => F.Lifesteal(-1, 100));
            Assert.Throws<ArgumentOutOfRangeException>(() => F.Healing(-1, 0, false));
            Assert.Throws<ArgumentOutOfRangeException>(() => F.CooldownTicks(100, -1));
            Assert.Throws<ArgumentOutOfRangeException>(() => F.HealthAfterChange(11, 10, 20));
            Assert.Throws<ArgumentOutOfRangeException>(() => F.HealthAfterChange(1, 0, 9));
            Assert.Throws<ArgumentOutOfRangeException>(() => F.HealthAfterChange(1, 10, 0));
        }

        /// <summary>STATS.md: minions 4% a minute, camps 5% health and 4% damage, gates 12 armor. At 10:00 a gate takes 45% of a hit.</summary>
        [Fact]
        public void Units_grow_each_full_minute()
        {
            const int minute = 1_800;
            Assert.Equal((0, 4, 40), (UnitGrowth.ExtraHealthPercent(UnitKind.MeleeMinion, minute - 1), UnitGrowth.ExtraHealthPercent(UnitKind.RangedMinion, minute), UnitGrowth.ExtraHealthPercent(UnitKind.SiegeRam, 10 * minute)));
            Assert.Equal((50, 0, 0), (UnitGrowth.ExtraHealthPercent(UnitKind.Camp, 10 * minute), UnitGrowth.ExtraHealthPercent(UnitKind.Gate, 10 * minute), UnitGrowth.ExtraHealthPercent(UnitKind.Core, 10 * minute)));
            Assert.Equal((0, 120), (UnitGrowth.GateArmor(minute - 1, 12), UnitGrowth.GateArmor(10 * minute, 12)));
            Assert.Equal(45, Hit(100, UnitGrowth.GateArmor(10 * minute, 12)));
            // 700 health and 40% more fall to as many hits of 98 as 700 health to hits of 70.
            Assert.Equal(70, Hit(98, UnitGrowth.ExtraHealthPercent(UnitKind.MeleeMinion, 10 * minute)));
            Assert.Equal((25, 28, 36), (UnitGrowth.DamageToHero(UnitKind.Camp, 25, 0), UnitGrowth.DamageToHero(UnitKind.Gate, 25, 3 * minute), UnitGrowth.DamageToHero(UnitKind.MeleeMinion, 26, 10 * minute))); // 36.4
            Assert.InRange(UnitGrowth.DamageToHero(UnitKind.Core, 1_000_000, int.MaxValue), 1, 1_000_000);
            Assert.Throws<ArgumentOutOfRangeException>(() => UnitGrowth.ExtraHealthPercent(UnitKind.Hero, 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => UnitGrowth.DamageToHero(UnitKind.Boss, 1, 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => UnitGrowth.GateArmor(-1));
        }
    }
}
