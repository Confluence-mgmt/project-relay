using Relay.Sim;
using static Relay.Sim.SpecId;
using static Relay.Sim.UpgradeId;

namespace Relay.Sim.Tests.Specs
{
    /// <summary>Every number of TREES.md a second time, copied from its text and not from the code. A slip in either shows here.</summary>
    public class SpecTableTests
    {
        private static StatSheet Sheet(SpecId id, params StatBonus[] items)
        {
            var spec = SpecTable.Of(id);
            return new StatSheet(spec.Hero, 1, new StatStack[] { new(spec.Stats), new(new StatSource(true, items)) });
        }

        [Theory]
        [InlineData("Jinwoo", "Iron Body: Mountain, Reversal | Killing Blow: NoEscape, Next")]
        [InlineData("Braum", "Warrior: Shieldsplitter, Relentless | Vanguard: WarCry, Unbreakable")]
        [InlineData("Kite", "Hunter: TwinArrow, BloodTrail | Longbow: Nail, EagleEye")]
        [InlineData("Sable", "Flood: Riptide, Dam | Lance: SecondLance, LongLance")]
        [InlineData("Vex", "Hit and Run: Patience, Slip | Executioner: Arc, Bleed")]
        [InlineData("Mira", "Battlemage: Backdraft, Overload | Healer: Echo, FarSong")]
        public void Two_for_each_hero(string name, string expected)
        {
            var hero = StatTable.Heroes.Single(h => h.Name == name);
            string Text(ChoiceSide side)
            {
                var spec = SpecTable.Of(hero, side);
                Assert.Same(spec, SpecTable.Of(spec.Id));
                return $"{spec.Name}: {spec.LeftUpgrade}, {spec.RightUpgrade}";
            }
            Assert.Equal(expected, Text(ChoiceSide.Left) + " | " + Text(ChoiceSide.Right));
        }

        [Fact]
        public void Nothing_is_there_twice_or_missing()
        {
            Assert.Equal(Enum.GetValues<SpecId>().Skip(1), SpecTable.All.Select(s => s.Id).Order());
            Assert.Equal(Enum.GetValues<UpgradeId>().Skip(1), SpecTable.All.SelectMany(s => new[] { s.LeftUpgrade, s.RightUpgrade }).Order());
            foreach (var hero in StatTable.Heroes)
                Assert.Equal(new[] { ChoiceSide.Left, ChoiceSide.Right }, SpecTable.All.Where(s => s.Hero == hero).Select(s => s.Side));
            // Every spec has its build in the shop, under the same name.
            foreach (var spec in SpecTable.All) Assert.Equal((spec.Name, spec.Hero), (SpecTable.BuildOf(spec.Id).Spec, SpecTable.BuildOf(spec.Id).Hero));
            Assert.Equal(new[] { Warrior, Healer }, SpecTable.All.Where(s => s.Heals).Select(s => s.Id).Order());
            Assert.Throws<ArgumentOutOfRangeException>(() => SpecTable.Of(SpecId.None));
            Assert.Throws<ArgumentException>(() => new HeroSpec(IronBody, Next));
            Assert.Throws<ArgumentOutOfRangeException>(() => new HeroSpec(SpecId.None, Next));
        }

        /// <summary>What each spec makes of the same items: 100 health, 20 armor, 20 magic resist, 50 attack damage, 50 ability power.</summary>
        [Theory]
        [InlineData(IronBody, 980, 45, 50, 140, 50, 0)]      // 880, and 80% of 50
        [InlineData(KillingBlow, 892, 45, 50, 160, 50, 0)]   // 880 * 0.9 = 792, 120%
        [InlineData(Warrior, 1156, 55, 52, 142, 50, 0)]      // 1,100 * 0.96
        [InlineData(Vanguard, 1200, 57, 54, 142, 50, 0)]     // 22 in place of 20
        [InlineData(Hunter, 930, 38, 46, 126, 50, 0)]
        [InlineData(Longbow, 930, 38, 46, 126, 50, -1000)]
        [InlineData(Flood, 965, 38, 48, 118, 50, 0)]
        [InlineData(Lance, 965, 38, 48, 118, 55, 0)]         // 110%
        [InlineData(HitAndRun, 1115, 43, 50, 136, 50, 0)]     // 940 * 1.08 = 1015.2
        [InlineData(Executioner, 983, 43, 50, 141, 50, 0)]   // 940 * 0.94 = 883.6, 110%
        [InlineData(Healer, 1000, 40, 50, 122, 50, 0)]
        [InlineData(Battlemage, 1000, 40, 50, 122, 50, 0)]
        public void Sheets(SpecId id, int health, int armor, int magicResist, int attack, int ability, int speed)
        {
            var sheet = Sheet(id, new(StatKind.Health, 100), new(StatKind.Armor, 20), new(StatKind.MagicResist, 20), new(StatKind.AttackDamage, 50), new(StatKind.AbilityPower, 50));
            Assert.Equal((health, armor, magicResist, attack, ability, speed), (sheet[StatKind.Health], sheet[StatKind.Armor], sheet[StatKind.MagicResist],
                sheet[StatKind.AttackDamage], sheet[StatKind.AbilityPower], sheet[StatKind.AttackSpeed]));
        }

        private static int Amount(SpecId id, AmountId amount, params StatBonus[] items) => SpecRules.AmountOf(new HeroSpec(id), Sheet(id, items), amount);

        [Fact]
        public void Amounts_at_level_1()
        {
            Assert.Equal((46, 150, 200), (Amount(IronBody, AmountId.Jab), Amount(IronBody, AmountId.Cross), Amount(IronBody, AmountId.Dragon)));
            Assert.Equal((52, 200, 200), (Amount(KillingBlow, AmountId.Jab), Amount(KillingBlow, AmountId.Cross), Amount(KillingBlow, AmountId.Dragon)));
            Assert.Equal((155, 155, 100), (Amount(Warrior, AmountId.Sweep), Amount(Vanguard, AmountId.Sweep), Amount(Vanguard, AmountId.Shoulder)));
            Assert.Equal((145, 145), (Amount(Hunter, AmountId.ThreadFirst), Amount(Longbow, AmountId.ThreadFirst)));
            Assert.Equal((165, 230, 260, 380), (Amount(Flood, AmountId.SableQ), Amount(Lance, AmountId.SableQ), Amount(Flood, AmountId.SableR), Amount(Lance, AmountId.SableR)));
            Assert.Equal((80, 160, 90), (Amount(HitAndRun, AmountId.VexLeap), Amount(Executioner, AmountId.VexLeap), Amount(Executioner, AmountId.VexQ)));
            Assert.Equal((60, 65, 70, 50, 45), (Amount(Healer, AmountId.MiraBolt), Amount(Healer, AmountId.MiraBoltHeal), Amount(Healer, AmountId.MiraHeal), Amount(Healer, AmountId.MiraField), Amount(Healer, AmountId.MiraFieldHeal)));
            // Battlemage heals nobody.
            Assert.Equal((165, 0, 0, 110, 0), (Amount(Battlemage, AmountId.MiraBolt), Amount(Battlemage, AmountId.MiraBoltHeal), Amount(Battlemage, AmountId.MiraHeal), Amount(Battlemage, AmountId.MiraField), Amount(Battlemage, AmountId.MiraFieldHeal)));
        }

        [Fact]
        public void Amounts_with_items()
        {
            StatBonus ad = new(StatKind.AttackDamage, 50), armor = new(StatKind.Armor, 30), charm = new(StatKind.MagicResist, 25);
            // Iron Body: 80% of 50 is 40. A jab 46 + 10, the cross 150 + 36 + 40% of 55.
            Assert.Equal((56, 208), (Amount(IronBody, AmountId.Jab, ad, armor, charm), Amount(IronBody, AmountId.Cross, ad, armor, charm)));
            // Armor of stacks does not count for it, only that of items.
            var layers = new StatSheet(StatTable.Jinwoo, 1, new StatStack[] { new(SpecTable.Of(IronBody).Stats), new(new StatSource(false, new StatBonus(StatKind.Armor, 20))) });
            Assert.Equal((45, 150), (layers[StatKind.Armor], SpecRules.AmountOf(new HeroSpec(IronBody), layers, AmountId.Cross)));
            // Killing Blow has 60 of 50: 52 + 15, 200 + 54. Armor does nothing for it.
            Assert.Equal((67, 254), (Amount(KillingBlow, AmountId.Jab, ad, armor), Amount(KillingBlow, AmountId.Cross, ad, armor)));
            // Sweep 155 + 90% or 70% of 50.
            Assert.Equal((200, 190), (Amount(Warrior, AmountId.Sweep, ad), Amount(Vanguard, AmountId.Sweep, ad)));
            // A plain hero has the amounts of his table, and so has every button that a spec does not name.
            var plain = new StatSheet(StatTable.Jinwoo, 1, new StatStack[] { new(new StatSource(true, ad)) });
            Assert.Equal(plain.AmountOf(StatTable.Jinwoo.Ability(AmountId.Cross)), SpecRules.AmountOf(default, plain, AmountId.Cross));
            Assert.Throws<ArgumentException>(() => Amount(IronBody, AmountId.Sweep));
        }

        /// <summary>On minions, camps and gates both do 55 and 200, with what their items add. Every other button is the same on all.</summary>
        [Fact]
        public void Hundred_fists_on_units()
        {
            StatBonus ad = new(StatKind.AttackDamage, 50), armor = new(StatKind.Armor, 30);
            int Unit(SpecId id, AmountId amount) => SpecRules.AmountOf(new HeroSpec(id), Sheet(id, ad, armor), amount, onHero: false);
            Assert.Equal((65, 248), (Unit(IronBody, AmountId.Jab), Unit(IronBody, AmountId.Cross))); // 55 + 10, 200 + 36 + 12
            Assert.Equal((70, 254), (Unit(KillingBlow, AmountId.Jab), Unit(KillingBlow, AmountId.Cross))); // 55 + 15, 200 + 54
            foreach (var spec in SpecTable.All)
                foreach (var ability in spec.Hero.Abilities)
                    if (ability.Id != AmountId.Jab && ability.Id != AmountId.Cross) Assert.Equal(Amount(spec.Id, ability.Id, ad, armor), Unit(spec.Id, ability.Id));
        }

        [Fact]
        public void Reach_and_windup()
        {
            (int, int) Of(HeroStats hero, SpecId id) => (SpecRules.ReachMm(hero, new HeroSpec(id)), SpecRules.WindupTicks(hero, new HeroSpec(id)));
            Assert.Equal(((7_000, 6), (6_500, 6), (7_750, 9)), (Of(StatTable.Kite, SpecId.None), Of(StatTable.Kite, Hunter), Of(StatTable.Kite, Longbow)));
            Assert.Equal((2_200, 9), Of(StatTable.Braum, Vanguard));
        }

        [Fact]
        public void Constants()
        {
            // Jinwoo and Braum.
            Assert.Equal((10, 120, 4_000, 4, 15_000), (SpecTable.IronMostLayers, SpecTable.IronTicks, SpecTable.IronCrossOfResistBp, SpecTable.ChainJabs, SpecTable.ChainCritBp));
            Assert.Equal((4, 7, 37, 45, 4_700), (SpecTable.KillingFirstTick, SpecTable.KillingEveryTicks, SpecTable.KillingCrossTick, SpecTable.KillingControlTick, SpecTable.NoEscapeReachMm));
            Assert.Equal((10, 150, 6_000, 3_500, 60), (SpecTable.RageMostStacks, SpecTable.RageTicks, SpecTable.RageSweepHealBp, SpecTable.ShieldsplitterBp, SpecTable.RelentlessTicks));
            Assert.Equal((-2_500, 10, 1_000), (SpecTable.VanguardDamageBp, SpecTable.StingDamage, SpecTable.StingOfArmorBp));
            Assert.Equal((12, 360, 3_500, 5_000, 20, 800, 90), (SpecTable.ShoutTick, SpecTable.ShoutCooldownTicks, SpecTable.ShoutRadiusMm, SpecTable.WarCryRadiusMm, SpecTable.TauntTicks, SpecTable.UnbreakableOfHealthBp, SpecTable.UnbreakableTicks));
            // Kite.
            Assert.Equal((3, 60, 68, 5_000), (SpecTable.HuntMost, SpecTable.HunterLeapSoonerTicks, SpecTable.TwinArrowTicks, SpecTable.TwinArrowBp));
            Assert.Equal((2_000, 10_000, 600, 3_500, -2_000), (SpecTable.BloodTrailSpeedBp, SpecTable.BloodTrailRangeMm, SpecTable.LongbowArrowBp, SpecTable.LongbowNearMm, SpecTable.LongbowNearBp));
            Assert.Equal((13_000, 3_000, 3_000, 30, 7_000, 2_000), (SpecTable.LongbowThreadMm, SpecTable.LongbowVaultMm, SpecTable.NailSlowBp, SpecTable.NailTicks, SpecTable.EagleEyeFromMm, SpecTable.EagleEyePenetrationBp));
            // Sable.
            Assert.Equal((-2_000, 3_000, 3_500, 5_000, 30, 3), (SpecTable.FloodDamageBp, SpecTable.FloodQWidthMm, SpecTable.FloodGlyphMm, SpecTable.FloodEclipseMm, SpecTable.UndertowTicks, SpecTable.UndertowMostHeroes));
            Assert.Equal((18, 45, 3_000, 3, 150), (SpecTable.RiptideRootTicks, SpecTable.DamTicks, SpecTable.DamWidthMm, SpecTable.PiercedMostStacks, SpecTable.PiercedTicks));
            Assert.Equal((10_000, 600, 1_500, 21, 2_000), (SpecTable.LanceReachMm, SpecTable.LanceWidthMm, SpecTable.LanceTrapMm, SpecTable.LanceTrapRootTicks, SpecTable.LanceEclipseMm));
            Assert.Equal((60, 5_000, 14_000, 15), (SpecTable.SecondLanceTicks, SpecTable.SecondLanceBp, SpecTable.LongLanceReachMm, SpecTable.LongLanceWindupTicks));
            // Vex.
            Assert.Equal((30, 60, 3_000, 30), (SpecTable.WayBackTicks, SpecTable.PatienceMostTicks, SpecTable.GhostStepSpeedBp, SpecTable.GhostStepTicks));
            Assert.Equal((3, 100, 2_500, 90, 3_000, 3_000, 3, 30), (SpecTable.BloodStepPercent, SpecTable.BloodStepBp, SpecTable.BloodMostBp, SpecTable.ExecutionTicks, SpecTable.ArcMm, SpecTable.BleedBp, SpecTable.BleedPulses, SpecTable.BleedEveryTicks));
            // Mira.
            Assert.Equal((2, 120, 3_000, 4_000, 30, 5_000), (SpecTable.BlessingMostStacks, SpecTable.BlessingTicks, SpecTable.SongMm, SpecTable.FarSongMm, SpecTable.EchoTicks, SpecTable.EchoBp));
            Assert.Equal((3, 2_000, 2_000, 30, 3_000, 30, 60, 5_000), (SpecTable.ChargeBolts, SpecTable.ChargeBurstMm, SpecTable.ChargeSpeedBp, SpecTable.ChargeSpeedTicks, SpecTable.BackdraftSlowBp, SpecTable.BackdraftTicks, SpecTable.OverloadTicks, SpecTable.OverloadBp));
            var mira = new StatSheet(StatTable.Mira, 1, new StatStack[] { new(new StatSource(true, new StatBonus(StatKind.AbilityPower, 50))) });
            Assert.Equal((110, 80, 100), (mira.AmountOf(SpecTable.SongHeal), mira.AmountOf(SpecTable.ChargeBurst), mira.AmountOf(SpecTable.SwapBurst)));
        }
    }
}
