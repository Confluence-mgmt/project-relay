using Relay.Sim;

namespace Relay.Sim.Tests.Stats
{
    /// <summary>Every number of STATS.md a second time, copied from its text and not from the code. A slip in either shows here.</summary>
    public class StatTableTests
    {
        /// <summary>By hero: health, armor, magic resist, attack damage, each with its growth, then attack speed a level, speed, range, hundredths of a tick between two basics, ticks of the windup.</summary>
        [Theory]
        [InlineData("Jinwoo", "880+38 25+1.5 30+1 100+3 150 5500 2000 3000 6")]
        [InlineData("Braum", "1100+45 35+2 32+1.25 92+2.5 120 5000 2200 3300 9")]
        [InlineData("Kite", "830+33 18+1.25 26+1 76+2.5 200 5400 7000 2600 6")]
        [InlineData("Sable", "865+34 18+1.25 28+1 68+2 100 5100 6000 3150 7")]
        [InlineData("Vex", "940+36 23+1.5 30+1 86+3 150 5800 1900 2700 6")]
        [InlineData("Mira", "950+36 20+1.25 30+1 79+2 100 5200 5500 2850 6")]
        public void Heroes(string name, string expected)
        {
            var hero = StatTable.Heroes.Single(h => h.Name == name);
            string Line(StatKind stat) => FormattableString.Invariant($"{hero.Of(stat).FirstHundredths / 100m:0.##}+{hero.Of(stat).PerLevelHundredths / 100m:0.##}");
            Assert.Equal(expected, string.Join(' ', Line(StatKind.Health), Line(StatKind.Armor), Line(StatKind.MagicResist), Line(StatKind.AttackDamage),
                hero.Of(StatKind.AttackSpeed).PerLevelHundredths / 100, hero.Of(StatKind.MoveSpeed).FirstHundredths / 100, hero.RangeMm, hero.BasicHundredths, hero.WindupTicks));
            // Nothing else comes from being a hero.
            foreach (var stat in new[] { StatKind.AbilityPower, StatKind.Haste, StatKind.CritChance, StatKind.Lifesteal, StatKind.Lethality, StatKind.ArmorPenetration, StatKind.MagicPenetration, StatKind.Tenacity, StatKind.HealPower })
                Assert.Equal((0, 0), (hero.Of(stat).FirstHundredths, hero.Of(stat).PerLevelHundredths));
            Assert.Equal((0, 0), (hero.Of(StatKind.AttackSpeed).FirstHundredths, hero.Of(StatKind.MoveSpeed).PerLevelHundredths));
        }

        [Theory]
        [InlineData("Jinwoo", AmountId.Jab, "Q 55 Physical BonusAttackDamage 2500")]
        [InlineData("Jinwoo", AmountId.Cross, "Q 200 Physical BonusAttackDamage 9000")]
        [InlineData("Jinwoo", AmountId.Dragon, "R 200 Magic BonusAttackDamage 12000")]
        [InlineData("Braum", AmountId.Sweep, "Q 155 Physical BonusAttackDamage 7000")]
        [InlineData("Braum", AmountId.Shoulder, "E 100 Magic HealthFromItems 800")]
        [InlineData("Braum", AmountId.Rampart, "R 170 Magic HealthFromItems 800")]
        [InlineData("Kite", AmountId.ThreadFirst, "Q 145 Physical BonusAttackDamage 8000")]
        [InlineData("Kite", AmountId.ThreadLater, "Q 95 Physical BonusAttackDamage 5000")]
        [InlineData("Kite", AmountId.Rail, "R 310 Physical BonusAttackDamage 12000")]
        [InlineData("Sable", AmountId.SableQ, "Q 165 Magic AbilityPower 7000")]
        [InlineData("Sable", AmountId.SableShield, "W 90 no AbilityPower 4000")]
        [InlineData("Sable", AmountId.SableR, "R 260 Magic AbilityPower 10000")]
        [InlineData("Vex", AmountId.VexQ, "Q 90 Physical BonusAttackDamage 4500")]
        [InlineData("Vex", AmountId.VexLeap, "E 100 Physical BonusAttackDamage 6000")]
        [InlineData("Vex", AmountId.VexR, "R 260 Magic BonusAttackDamage 11000")]
        [InlineData("Mira", AmountId.MiraBolt, "Q 140 Magic AbilityPower 6000")]
        [InlineData("Mira", AmountId.MiraBoltHeal, "Q 45 no AbilityPower 2500")]
        [InlineData("Mira", AmountId.MiraHeal, "W 70 no AbilityPower 3000")]
        [InlineData("Mira", AmountId.MiraField, "R 75 Magic AbilityPower 2500")]
        [InlineData("Mira", AmountId.MiraFieldHeal, "R 45 no AbilityPower 1500")]
        public void Abilities(string name, AmountId id, string expected)
        {
            var ability = StatTable.Heroes.Single(h => h.Name == name).Ability(id);
            Assert.Equal(expected, $"{ability.Slot} {ability.First} {ability.Hit?.ToString() ?? "no"} {ability.With} {ability.ShareBp}");
        }

        /// <summary>So a new ability cannot come in without a line above.</summary>
        [Fact]
        public void Nothing_is_left_out()
        {
            Assert.Equal(new[] { "Jinwoo", "Braum", "Kite", "Sable", "Vex", "Mira" }, StatTable.Heroes.Select(h => h.Name));
            Assert.Equal(Enum.GetValues<AmountId>(), StatTable.Heroes.SelectMany(h => h.Abilities).Select(a => a.Id));
            var tested = typeof(StatTableTests).GetMethod(nameof(Abilities))!.GetCustomAttributesData().Where(a => a.AttributeType == typeof(InlineDataAttribute))
                .Select(a => (AmountId)(int)((IReadOnlyList<System.Reflection.CustomAttributeTypedArgument>)a.ConstructorArguments[0].Value!)[1].Value!);
            Assert.Equal(Enum.GetValues<AmountId>(), tested);
        }

        [Fact]
        public void Constants()
        {
            Assert.Equal((10_000, 12, 3, 20_000, 6_000, 1), (StatTable.FullBp, StatTable.LeastBasicTicks, StatTable.LeastWindupTicks, StatTable.CritBp, StatTable.HealingCutBp, StatTable.HealthPerSecond));
            Assert.Equal((1_500, 1_200), (StatTable.SmithStrikeBp, StatTable.SmithReturnBp));
            Assert.Equal((10, 3, 400), (StatTable.MostLevel, StatTable.UltimateLevel, StatTable.AbilityPerLevelBp));
            Assert.Equal((12_000, 12, 8, 24, 48), (StatTable.ExperienceRangeMm, StatTable.MeleeExperience, StatTable.RangedExperience, StatTable.RamExperience, StatTable.CampExperience));
            Assert.Equal((30, 10, 20, 40, 200), (StatTable.HeroExperience, StatTable.HeroExperiencePerLevel, StatTable.PercentPerLevelApart, StatTable.LeastPercentApart, StatTable.MostPercentApart));
            Assert.Equal(new[] { 100, 65, 43 }, StatTable.SharePercent);
            Assert.Equal(new[] { 0, 60, 140, 240, 360, 500, 660, 840, 1_040, 1_260 }, StatTable.ExperienceForLevel);

            // Health and damage in percent a minute, one unit after the other, with a first damage of 100 after one minute.
            const int minute = 1_800;
            foreach (var (kind, health, damage) in new[] { (UnitKind.MeleeMinion, 4, 104), (UnitKind.RangedMinion, 4, 104), (UnitKind.SiegeRam, 4, 104), (UnitKind.Camp, 5, 104), (UnitKind.Gate, 0, 104), (UnitKind.Core, 0, 104) })
                Assert.Equal((health, damage), (UnitGrowth.ExtraHealthPercent(kind, minute), UnitGrowth.DamageToHero(kind, 100, minute)));
            Assert.Equal((12, 0), (UnitGrowth.GateArmor(minute, StatTable.GateArmorWithItems), UnitGrowth.GateArmor(minute))); // none until all that items do is alive (T-123)
        }

        /// <summary>What a match remembers goes into its checksum: another value, another checksum.</summary>
        [Fact]
        public void The_memory_is_in_the_checksum()
        {
            static ulong Sum(Action<StateHasher> write)
            {
                var hasher = new StateHasher();
                write(hasher);
                return hasher.Checksum;
            }
            Assert.Equal(3, new[] { new AttackPace(), new AttackPace().Attack(2_501, true).Next, new AttackPace().Attack(2_502, true).Next }.Select(p => Sum(p.WriteTo)).Distinct().Count());
            Assert.Equal(3, new[] { new CritDice(), new CritDice().Release(1, 1, 1).Next, new CritDice().Release(1, 1, 2_500).Next }.Select(m => Sum(m.WriteTo)).Distinct().Count());
            // Four basics at 25% with one crit owe nothing, as before the first. But the next throw is another one.
            var dice = new CritDice();
            ulong seed = Enumerable.Range(1, 1_000).Select(i => (ulong)i).First(i => Thrown(i).OwedBp == 0);
            Assert.Equal((4, 0), (Thrown(seed).Thrown, Thrown(seed).OwedBp));
            Assert.NotEqual(Sum(dice.WriteTo), Sum(Thrown(seed).WriteTo));
            static CritDice Thrown(ulong seed) => Enumerable.Range(0, 4).Aggregate(new CritDice(), (d, _) => d.Release(seed, 1, 2_500).Next);
            Assert.Equal(3, new[] { new HeroLevel(), new HeroLevel().Add(1).Next, new HeroLevel().Add(6_000).Next }.Select(l => Sum(l.WriteTo)).Distinct().Count());
        }
    }
}
