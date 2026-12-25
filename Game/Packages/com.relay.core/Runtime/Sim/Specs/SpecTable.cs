using System;
using System.Collections.Generic;
using static Relay.Sim.SpecId;
using static Relay.Sim.StatBonusKind;
using static Relay.Sim.StatKind;

namespace Relay.Sim
{
    /// <summary>
    /// Every number of docs/design/TREES.md, and nothing else. The rules are in <see cref="SpecRules"/>. Times are ticks, 30 a second, lengths
    /// millimetres, "Bp" is a share of 10,000. A number that no rule here uses is for the button of the ticket that connects it.
    /// <para>All are measured with bots but Sable's, which are only thought through.</para>
    /// </summary>
    public static class SpecTable
    {
        // ---- Jinwoo ------------------------------------------------------------------------------------------------------------------

        public const int IronMostLayers = 10, IronTicks = 120;
        internal static readonly StatSource IronLayer = Plain(new StatBonus(Armor, 2), new StatBonus(MagicResist, 2));

        /// <summary>The cross of Iron Body also does this share of his armor and magic resist from items.</summary>
        public const int IronCrossOfResistBp = 4_000;

        public const int ChainJabs = 4, ChainCritBp = 15_000;

        /// <summary>Hundred Fists of Killing Blow: jabs on 4, 11, 18 and 25, the cross on 37, free on 45.</summary>
        public const int KillingFirstTick = 4, KillingEveryTicks = 7, KillingCrossTick = 37, KillingControlTick = 45;

        public const int NoEscapeReachMm = 4_700;

        // ---- Braum -------------------------------------------------------------------------------------------------------------------

        public const int RageMostStacks = 10, RageTicks = 150;
        internal static readonly StatSource RageStack = Plain(new StatBonus(AttackDamage, 3));

        /// <summary>What Sweep gives back with full Rage, of the health it took from heroes.</summary>
        public const int RageSweepHealBp = 6_000;

        public const int ShieldsplitterBp = 3_500;
        public const int RelentlessTicks = 60;

        /// <summary>To heroes only.</summary>
        public const int VanguardDamageBp = -2_500;
        public const int StingDamage = 10, StingOfArmorBp = 1_000;

        /// <summary>The shout comes on this tick of his W, whose cooldown is longer.</summary>
        public const int ShoutTick = 12, ShoutCooldownTicks = 360;

        public const int ShoutRadiusMm = 3_500, WarCryRadiusMm = 5_000, TauntTicks = 20;
        public const int UnbreakableOfHealthBp = 800, UnbreakableTicks = 90;

        // ---- Kite --------------------------------------------------------------------------------------------------------------------

        public const int HuntMost = 3;
        internal static readonly StatSource HuntHead = Plain(new StatBonus(AttackDamage, 5)), HuntFinished = Plain(new StatBonus(AttackDamage, 20));

        public const int HunterReachMm = -500, HunterLeapSoonerTicks = 60;

        /// <summary>The arrow after a leap may start so long after the press, as the plain hero's longer one.</summary>
        public const int TwinArrowTicks = 68, TwinArrowBp = 5_000;

        public const int BloodTrailSpeedBp = 2_000, BloodTrailRangeMm = 10_000, BloodTrailHalfAngleDegrees = 60;

        public const int LongbowReachMm = 750, LongbowWindupTicks = 9, LongbowArrowBp = 600;
        public const int LongbowNearMm = 3_500, LongbowNearBp = -2_000;
        public const int LongbowThreadMm = 13_000, LongbowVaultMm = 3_000;
        public const int NailSlowBp = 3_000, NailTicks = 30;
        public const int EagleEyeFromMm = 7_000, EagleEyePenetrationBp = 2_000;

        // ---- Sable, only thought through -----------------------------------------------------------------------------------------------

        public const int FloodDamageBp = -2_000, FloodQWidthMm = 3_000, FloodGlyphMm = 3_500, FloodEclipseMm = 5_000;
        public const int UndertowTicks = 30, UndertowMostHeroes = 3;
        public const int RiptideRootTicks = 18, DamTicks = 45, DamWidthMm = 3_000;

        public const int PiercedMostStacks = 3, PiercedTicks = 150;
        internal static readonly StatSource Pierced = Plain(new StatBonus(MagicResist, -6));
        public const int LanceReachMm = 10_000, LanceWidthMm = 600, LanceTrapMm = 1_500, LanceTrapRootTicks = 21, LanceTrapFirstTick = 17, LanceSpeedMm = 20_000, LanceEclipseMm = 2_000;
        public const int SecondLanceTicks = 60, SecondLanceBp = 5_000, LongLanceReachMm = 14_000, LongLanceWindupTicks = 15, LanceWindupTicks = 6, LanceRecoveryTicks = 6;
        public const int DamThickMm = 500;

        // ---- Vex ----------------------------------------------------------------------------------------------------------------------

        public const int WayBackTicks = 30, PatienceMostTicks = 60, GhostStepSpeedBp = 3_000, GhostStepTicks = 30;

        /// <summary>So much more damage for each so many percent of his health that the target is missing.</summary>
        public const int BloodStepPercent = 3, BloodStepBp = 100, BloodMostBp = 2_500;

        public const int ExecutionTicks = 90, ArcMm = 3_000;
        public const int BleedBp = 3_000, BleedPulses = 3, BleedEveryTicks = 30;

        // ---- Mira ---------------------------------------------------------------------------------------------------------------------

        public const int BlessingMostStacks = 2, BlessingTicks = 120;
        internal static readonly StatSource Blessing = Plain(new StatBonus(Armor, 5), new StatBonus(MagicResist, 5));
        public const int SongMm = 3_000, FarSongMm = 4_000, EchoTicks = 30, EchoBp = 5_000;

        /// <summary>What the beacon heals when the Healer uses it up. The plain hero has no such amount, so it has no name.</summary>
        public static readonly AbilityAmount SongHeal = new AbilityAmount(AbilitySlot.E, 0, 80, null);

        public const int ChargeBolts = 3, ChargeBurstMm = 2_000, ChargeSpeedBp = 2_000, ChargeSpeedTicks = 30;
        public static readonly AbilityAmount ChargeBurst = new AbilityAmount(AbilitySlot.Q, 0, 60, HitKind.Magic, ScalesWith.AbilityPower, 4_000);
        public static readonly AbilityAmount SwapBurst = new AbilityAmount(AbilitySlot.E, 0, 100, HitKind.Magic);
        public const int BackdraftSlowBp = 3_000, BackdraftTicks = 30, OverloadTicks = 60, OverloadBp = 5_000;

        // ------------------------------------------------------------------------------------------------------------------------------

        /// <summary>For each hero the left one first.</summary>
        public static readonly IReadOnlyList<SpecDef> All = new[]
        {
            new SpecDef(IronBody, "Iron Body", StatTable.Jinwoo, ChoiceSide.Left, UpgradeId.Mountain, UpgradeId.Reversal,
                Plain(new StatBonus(AttackDamage, -2_000, OfItems)),
                Changed(StatTable.Jinwoo, AmountId.Jab, first: 46), Changed(StatTable.Jinwoo, AmountId.Cross, first: 150)),
            new SpecDef(KillingBlow, "Killing Blow", StatTable.Jinwoo, ChoiceSide.Right, UpgradeId.NoEscape, UpgradeId.Next,
                Plain(new StatBonus(Health, -1_000, OfLevel), new StatBonus(AttackDamage, 2_000, OfItems)),
                Changed(StatTable.Jinwoo, AmountId.Jab, first: 52)),

            new SpecDef(Warrior, "Warrior", StatTable.Braum, ChoiceSide.Left, UpgradeId.Shieldsplitter, UpgradeId.Relentless,
                Plain(new StatBonus(Health, -400, OfLevel)),
                Changed(StatTable.Braum, AmountId.Sweep, shareBp: 9_000)),
            new SpecDef(Vanguard, "Vanguard", StatTable.Braum, ChoiceSide.Right, UpgradeId.WarCry, UpgradeId.Unbreakable,
                Plain(new StatBonus(Armor, 1_000, OfItems), new StatBonus(MagicResist, 1_000, OfItems))),

            new SpecDef(Hunter, "Hunter", StatTable.Kite, ChoiceSide.Left, UpgradeId.TwinArrow, UpgradeId.BloodTrail, Plain()),
            new SpecDef(Longbow, "Longbow", StatTable.Kite, ChoiceSide.Right, UpgradeId.Nail, UpgradeId.EagleEye,
                Plain(new StatBonus(AttackSpeed, -1_000))),

            new SpecDef(Flood, "Flood", StatTable.Sable, ChoiceSide.Left, UpgradeId.Riptide, UpgradeId.Dam, Plain()),
            new SpecDef(Lance, "Lance", StatTable.Sable, ChoiceSide.Right, UpgradeId.SecondLance, UpgradeId.LongLance,
                Plain(new StatBonus(AbilityPower, 1_000, OfItems)),
                Changed(StatTable.Sable, AmountId.SableQ, first: 230), Changed(StatTable.Sable, AmountId.SableR, first: 380)),

            new SpecDef(HitAndRun, "Hit and Run", StatTable.Vex, ChoiceSide.Left, UpgradeId.Patience, UpgradeId.Slip, Plain(new StatBonus(Health, 800, OfLevel)),
                Changed(StatTable.Vex, AmountId.VexLeap, first: 80)),
            new SpecDef(Executioner, "Executioner", StatTable.Vex, ChoiceSide.Right, UpgradeId.Arc, UpgradeId.Bleed,
                Plain(new StatBonus(Health, -600, OfLevel), new StatBonus(AttackDamage, 1_000, OfItems)),
                Changed(StatTable.Vex, AmountId.VexLeap, first: 160)),

            new SpecDef(Battlemage, "Battlemage", StatTable.Mira, ChoiceSide.Left, UpgradeId.Backdraft, UpgradeId.Overload, Plain(),
                Changed(StatTable.Mira, AmountId.MiraBolt, first: 165), Changed(StatTable.Mira, AmountId.MiraField, first: 110)),
            new SpecDef(Healer, "Healer", StatTable.Mira, ChoiceSide.Right, UpgradeId.Echo, UpgradeId.FarSong, Plain(),
                Changed(StatTable.Mira, AmountId.MiraBolt, first: 60), Changed(StatTable.Mira, AmountId.MiraBoltHeal, first: 65), Changed(StatTable.Mira, AmountId.MiraField, first: 50)),
        };

        public static SpecDef Of(SpecId id)
        {
            foreach (var spec in All) if (spec.Id == id) return spec;
            throw new ArgumentOutOfRangeException(nameof(id));
        }

        public static SpecDef Of(HeroStats hero, ChoiceSide side)
        {
            foreach (var spec in All) if (spec.Hero == hero && spec.Side == side) return spec;
            throw new ArgumentException("This hero has no such spec.", nameof(hero));
        }

        /// <summary>What the shop recommends for it.</summary>
        public static ItemBuild BuildOf(SpecId id)
        {
            var spec = Of(id);
            foreach (var build in ItemTable.Builds) if (build.Hero == spec.Hero && build.Spec == spec.Name) return build;
            throw new InvalidOperationException($"{spec.Name} has no build.");
        }

        private static StatSource Plain(params StatBonus[] bonuses) => new StatSource(isItem: false, bonuses);

        private static AbilityAmount Changed(HeroStats hero, AmountId id, int? first = null, int? shareBp = null)
        {
            var old = hero.Ability(id);
            return new AbilityAmount(old.Slot, id, first ?? old.First, old.Hit, old.With, shareBp ?? old.ShareBp);
        }
    }
}
