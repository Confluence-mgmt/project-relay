using System;
using System.Collections.Generic;

namespace Relay.Sim
{
    /// <summary>
    /// Every number of docs/design/STATS.md, and nothing else. The formulas are in <see cref="StatFormulas"/>, <see cref="LevelRules"/>,
    /// <see cref="ExperienceRules"/> and <see cref="UnitGrowth"/>. T-095 may still move numbers: then only this file and the worked examples
    /// in the tests change.
    /// </summary>
    public static class StatTable
    {
        public const int StatCount = 15;

        /// <summary>100% in basis points.</summary>
        public const int FullBp = DamageFormula.FullBp;

        // ---- limits ------------------------------------------------------------------------------------------------------------------

        /// <summary>No stat, damage or heal is larger. Far above anything a match can reach, it only keeps every product inside 64 bits.</summary>
        public const int Most = 1_000_000;

        /// <summary>No multiplier is larger than ten times, for the same reason.</summary>
        public const int MostBp = 10 * FullBp;

        /// <summary>2.5 basics a second, League's cap.</summary>
        public const int LeastBasicTicks = 12;

        public const int LeastWindupTicks = 3;

        /// <summary>However much slower he gets, a hero keeps a tenth of his attacks.</summary>
        public const int LeastAttackSpeedBp = -9_000;

        // ---- fighting ----------------------------------------------------------------------------------------------------------------

        public const int CritBp = 20_000;
        public const int HealingCutBp = 6_000;

        /// <summary>Health for everybody alive, once a second.</summary>
        public const int HealthPerSecond = 1;

        /// <summary>The Smith's strike, of the target's whole health.</summary>
        public const int SmithStrikeBp = 1_500;

        /// <summary>What the Smith gives back to whoever claims him, of his whole health.</summary>
        public const int SmithReturnBp = 1_200;

        // ---- the heroes: health, armor, magic resist, attack damage, attack speed for each level, speed, range, hundredths of a tick between two basics, ticks of their windup

        public static readonly HeroStats Jinwoo = new HeroStats("Jinwoo", Line(88_000, 3_800), Line(2_500, 150), Line(3_000, 100), Line(10_000, 300), 150, 5_500, 2_000, 3_000, 6,
            new AbilityAmount(AbilitySlot.Q, AmountId.Jab, 55, HitKind.Physical, ScalesWith.BonusAttackDamage, 2_500),
            new AbilityAmount(AbilitySlot.Q, AmountId.Cross, 200, HitKind.Physical, ScalesWith.BonusAttackDamage, 9_000),
            new AbilityAmount(AbilitySlot.R, AmountId.Dragon, 200, HitKind.Magic, ScalesWith.BonusAttackDamage, 12_000));

        public static readonly HeroStats Braum = new HeroStats("Braum", Line(110_000, 4_500), Line(3_500, 200), Line(3_200, 125), Line(9_200, 250), 120, 5_000, 2_200, 3_300, 9,
            new AbilityAmount(AbilitySlot.Q, AmountId.Sweep, 155, HitKind.Physical, ScalesWith.BonusAttackDamage, 7_000),
            new AbilityAmount(AbilitySlot.E, AmountId.Shoulder, 100, HitKind.Magic, ScalesWith.HealthFromItems, 800),
            new AbilityAmount(AbilitySlot.R, AmountId.Rampart, 170, HitKind.Magic, ScalesWith.HealthFromItems, 800));

        public static readonly HeroStats Kite = new HeroStats("Kite", Line(83_000, 3_300), Line(1_800, 125), Line(2_600, 100), Line(7_600, 250), 200, 5_400, 7_000, 2_600, 6,
            new AbilityAmount(AbilitySlot.Q, AmountId.ThreadFirst, 145, HitKind.Physical, ScalesWith.BonusAttackDamage, 8_000),
            new AbilityAmount(AbilitySlot.Q, AmountId.ThreadLater, 95, HitKind.Physical, ScalesWith.BonusAttackDamage, 5_000),
            new AbilityAmount(AbilitySlot.R, AmountId.Rail, 310, HitKind.Physical, ScalesWith.BonusAttackDamage, 12_000));

        // Mira is only thought through. Sable is measured as she was thought through (T-136): 56 of 100. Vex is measured (T-137): with 880 health he won 41 of 100 fights of three against three, with 940 46.
        public static readonly HeroStats Sable = new HeroStats("Sable", Line(86_500, 3_400), Line(1_800, 125), Line(2_800, 100), Line(6_800, 200), 100, 5_100, 6_000, 3_150, 7,
            new AbilityAmount(AbilitySlot.Q, AmountId.SableQ, 165, HitKind.Magic, ScalesWith.AbilityPower, 7_000),
            new AbilityAmount(AbilitySlot.W, AmountId.SableShield, 90, null, ScalesWith.AbilityPower, 4_000),
            new AbilityAmount(AbilitySlot.R, AmountId.SableR, 260, HitKind.Magic, ScalesWith.AbilityPower, 10_000));

        public static readonly HeroStats Vex = new HeroStats("Vex", Line(94_000, 3_600), Line(2_300, 150), Line(3_000, 100), Line(8_600, 300), 150, 5_800, 1_900, 2_700, 6,
            new AbilityAmount(AbilitySlot.Q, AmountId.VexQ, 90, HitKind.Physical, ScalesWith.BonusAttackDamage, 4_500),
            new AbilityAmount(AbilitySlot.E, AmountId.VexLeap, 100, HitKind.Physical, ScalesWith.BonusAttackDamage, 6_000),
            new AbilityAmount(AbilitySlot.R, AmountId.VexR, 260, HitKind.Magic, ScalesWith.BonusAttackDamage, 11_000));

        public static readonly HeroStats Mira = new HeroStats("Mira", Line(95_000, 3_600), Line(2_000, 125), Line(3_000, 100), Line(7_900, 200), 100, 5_200, 5_500, 2_850, 6,
            new AbilityAmount(AbilitySlot.Q, AmountId.MiraBolt, 140, HitKind.Magic, ScalesWith.AbilityPower, 6_000),
            new AbilityAmount(AbilitySlot.Q, AmountId.MiraBoltHeal, 45, null, ScalesWith.AbilityPower, 2_500),
            new AbilityAmount(AbilitySlot.W, AmountId.MiraHeal, 70, null, ScalesWith.AbilityPower, 3_000),
            new AbilityAmount(AbilitySlot.R, AmountId.MiraField, 75, HitKind.Magic, ScalesWith.AbilityPower, 2_500),
            new AbilityAmount(AbilitySlot.R, AmountId.MiraFieldHeal, 45, null, ScalesWith.AbilityPower, 1_500));

        public static readonly IReadOnlyList<HeroStats> Heroes = new[] { Jinwoo, Braum, Kite, Sable, Vex, Mira };

        /// <summary>For files and checksums: his place in <see cref="Heroes"/> from 1 on. 0 for none.</summary>
        public static int NumberOf(HeroStats? stats)
        {
            if (stats == null) return 0;
            for (int i = 0; i < Heroes.Count; i++) if (Heroes[i] == stats) return i + 1;
            throw new ArgumentException("Not one of the heroes.", nameof(stats));
        }

        public static HeroStats? ByNumber(int number) => number == 0 ? null : number > 0 && number <= Heroes.Count ? Heroes[number - 1] : throw new ArgumentOutOfRangeException(nameof(number));

        // ---- levels ------------------------------------------------------------------------------------------------------------------

        public const int MostLevel = 10;

        /// <summary>From this level on he has his R.</summary>
        public const int UltimateLevel = 3;

        /// <summary>Every amount of an ability, for each level, of its first value.</summary>
        public const int AbilityPerLevelBp = 400;

        // The ultimate gets this on top, from these levels on, of its first value too. The second is in place of the first.
        internal const int UltimateSecondLevel = 6, UltimateSecondBp = 1_200;
        internal const int UltimateThirdLevel = 9, UltimateThirdBp = 2_500;

        /// <summary>All the experience a level needs, from the start. The first is level 1.</summary>
        public static readonly IReadOnlyList<int> ExperienceForLevel = new[] { 0, 60, 140, 240, 360, 500, 660, 840, 1_040, 1_260 };

        // ---- experience --------------------------------------------------------------------------------------------------------------

        public const int ExperienceRangeMm = 12_000;
        public const int MeleeExperience = 12, RangedExperience = 8, RamExperience = 24;
        public const int CampExperience = 48;
        public const int HeroExperience = 30, HeroExperiencePerLevel = 10;

        /// <summary>What each of one, two or three heroes gets of a minion or a hero, in percent. League's numbers.</summary>
        public static readonly IReadOnlyList<int> SharePercent = new[] { 100, 65, 43 };

        /// <summary>For each level more than one that a dead hero was above who gets the experience, in percent. Below him as much less.</summary>
        public const int PercentPerLevelApart = 20;

        public const int LeastPercentApart = 40, MostPercentApart = 200;

        // ---- units, for each full minute of the match, in percent of the first value ---------------------------------------------------------

        public const int MinionHealthPerMinute = 4, MinionDamagePerMinute = 4;
        public const int CampHealthPerMinute = 5, CampDamagePerMinute = 4;
        public const int GateDamagePerMinute = 4;

        /// <summary>Points of armor, not percent. For a match in which people buy items.</summary>
        public const int GateArmorWithItems = 12;

        /// <summary>
        /// What counts today. Items are alive since T-123, but only their plain numbers: with 12, 97 of 100 matches of regular bots run to the clock, with 0 half of
        /// them end about as before (ITEMS.md, "Buying in a match"). <b>When attack speed, crits, passives and specs count too</b>, measure again, and
        /// <see cref="GateArmorWithItems"/> may come here.
        /// </summary>
        public const int GateArmorPerMinute = 0;

        private static StatGrowth Line(int first, int perLevel) => new StatGrowth(first, perLevel);
    }
}
