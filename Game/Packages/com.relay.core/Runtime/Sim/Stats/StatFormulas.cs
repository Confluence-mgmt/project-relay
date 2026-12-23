using System;

namespace Relay.Sim
{
    /// <summary>
    /// What the stats do (docs/design/STATS.md, "The formulas"). Whole numbers only. Each one divides <b>once</b> and says how it rounds.
    /// <para>A number that is too large for a match counts as <see cref="StatTable.Most"/> or <see cref="StatTable.MostBp"/>. Below zero is
    /// a mistake of the caller and throws, but for <see cref="StatKind.AttackSpeed"/>, and for resist and lethality, where it means none.</para>
    /// </summary>
    public static class StatFormulas
    {
        /// <summary>The amount of an ability before defence: its value at this level and a share of one stat. Rounded down, at least 1.</summary>
        /// <param name="first">At level 1.</param>
        /// <param name="levelBp">From <see cref="LevelRules.AbilityBp"/>.</param>
        /// <param name="stat">Of the attacker, see <see cref="ScalesWith"/>.</param>
        /// <param name="shareBp">Of that stat.</param>
        public static int BeforeDefence(int first, int levelBp, int stat, int shareBp)
        {
            long amount = Amount(first, nameof(first)) * Share(levelBp, nameof(levelBp)) + Amount(stat, nameof(stat)) * Share(shareBp, nameof(shareBp));
            return Limited(amount / StatTable.FullBp);
        }

        /// <summary>A crit, still before defence. Twice as much needs no rounding, any other share is rounded down.</summary>
        public static int Crit(int beforeDefence, int critBp = StatTable.CritBp) =>
            Limited(Amount(beforeDefence, nameof(beforeDefence)) * Share(critBp, nameof(critBp)) / StatTable.FullBp);

        /// <summary>
        /// The armor or magic resist that is left against this attacker. The share goes first and the lethality second, as in League. The first
        /// is rounded down. Never below 0.
        /// </summary>
        /// <param name="penetrationBp"><see cref="StatKind.ArmorPenetration"/> or <see cref="StatKind.MagicPenetration"/>.</param>
        /// <param name="lethality">0 against magic resist.</param>
        public static int ResistThatCounts(int resist, int penetrationBp, int lethality)
        {
            if (penetrationBp < 0) throw new ArgumentOutOfRangeException(nameof(penetrationBp));
            long left = Math.Min(StatTable.Most, Math.Max(0, resist)) * (long)Math.Max(0, StatTable.FullBp - penetrationBp) / StatTable.FullBp;
            return (int)Math.Max(0, left - Math.Max(0, lethality));
        }

        /// <summary>
        /// What one hit does. Each point of armor makes it as hard as 1% more health would. Rounded <b>to the nearest</b> whole number, a half
        /// goes up, and at least 1: rounded down, someone with many small hits would lose 2% to someone with few big ones.
        /// </summary>
        /// <param name="beforeDefence">0 and more. 0 still does 1.</param>
        /// <param name="attackerBp">Everything the attacker multiplies with, added up. A reward for a block is in here.</param>
        /// <param name="targetBp">What the target lets through, a brace for example.</param>
        /// <param name="resist">From <see cref="ResistThatCounts"/>. 0 for true damage.</param>
        public static int Damage(int beforeDefence, int attackerBp, int targetBp, int resist)
        {
            // At most 10^6 * 10^5 * 10^5 * 100 = 10^18, and twice that is still a long.
            long damage = Amount(beforeDefence, nameof(beforeDefence)) * Share(attackerBp, nameof(attackerBp)) * Share(targetBp, nameof(targetBp)) * 100;
            long divisor = (long)StatTable.FullBp * StatTable.FullBp * (100 + Math.Min(StatTable.Most, Math.Max(0, resist)));
            return Limited((2 * damage + divisor) / (2 * divisor));
        }

        /// <summary>
        /// The same for one hero who hits another. A true hit meets no resist.
        /// </summary>
        public static int Damage(int beforeDefence, HitKind kind, StatSheet attacker, StatSheet target, int attackerBp = StatTable.FullBp, int targetBp = StatTable.FullBp)
        {
            if (attacker == null) throw new ArgumentNullException(nameof(attacker));
            if (target == null) throw new ArgumentNullException(nameof(target));
            int resist = kind switch
            {
                HitKind.Physical => ResistThatCounts(target[StatKind.Armor], attacker[StatKind.ArmorPenetration], attacker[StatKind.Lethality]),
                HitKind.Magic => ResistThatCounts(target[StatKind.MagicResist], attacker[StatKind.MagicPenetration], 0),
                HitKind.True => 0,
                _ => throw new ArgumentOutOfRangeException(nameof(kind)),
            };
            return Damage(beforeDefence, attackerBp, targetBp, resist);
        }

        /// <summary>
        /// The cooldown with haste, rounded up to a whole tick. Work it out when the button is pressed: new haste changes the next one, not one
        /// that runs. 0 stays 0.
        /// </summary>
        public static int CooldownTicks(int baseTicks, int haste)
        {
            if (baseTicks < 0) throw new ArgumentOutOfRangeException(nameof(baseTicks));
            long divisor = 100 + Amount(haste, nameof(haste));
            return (int)((baseTicks * 100L + divisor - 1) / divisor);
        }

        /// <summary>
        /// The time from one basic to the next in <b>hundredths of a tick</b>, rounded down, at least 12 ticks. <see cref="AttackPace"/> makes
        /// whole ticks of it.
        /// </summary>
        /// <param name="baseHundredths"><see cref="HeroStats.BasicHundredths"/>.</param>
        /// <param name="attackSpeedBp"><see cref="StatKind.AttackSpeed"/>, may be below zero.</param>
        public static int BasicHundredths(int baseHundredths, int attackSpeedBp)
        {
            if (baseHundredths <= 0) throw new ArgumentOutOfRangeException(nameof(baseHundredths));
            return (int)Math.Max(100L * StatTable.LeastBasicTicks, Math.Min(int.MaxValue, (long)baseHundredths * StatTable.FullBp / Pace(attackSpeedBp)));
        }

        /// <summary>
        /// The windup shrinks with the basic. Rounded <b>to the nearest</b> tick, a half goes up, at least 3. Rounded down, the 2% that Kite has at
        /// level 2 would already take a whole tick of 6 away.
        /// </summary>
        public static int WindupTicks(int baseTicks, int attackSpeedBp)
        {
            if (baseTicks <= 0) throw new ArgumentOutOfRangeException(nameof(baseTicks));
            long pace = Pace(attackSpeedBp);
            return (int)Math.Max(StatTable.LeastWindupTicks, Math.Min(int.MaxValue, (2L * baseTicks * StatTable.FullBp + pace) / (2 * pace)));
        }

        /// <summary>What a basic gives back, rounded down.</summary>
        /// <param name="lost">The health the target really lost: not what a shield took, not more than it had.</param>
        public static int Lifesteal(int lost, int lifestealBp) =>
            (int)Math.Min(StatTable.Most, Amount(lost, nameof(lost)) * Share(lifestealBp, nameof(lifestealBp)) / StatTable.FullBp);

        /// <summary>A heal or a shield with the healer's power, and a heal under a healing cut. Both in one division, rounded down.</summary>
        /// <param name="isCut">However many cuts there are, they count once. Never for a shield.</param>
        public static int Healing(int amount, int healPowerBp, bool isCut)
        {
            long stronger = StatTable.FullBp + Share(healPowerBp, nameof(healPowerBp));
            long left = isCut ? StatTable.HealingCutBp : StatTable.FullBp;
            return (int)Math.Min(StatTable.Most, Amount(amount, nameof(amount)) * stronger * left / ((long)StatTable.FullBp * StatTable.FullBp));
        }

        /// <summary>How long a stun, root or taunt holds, rounded down. Not for slows.</summary>
        public static int HeldTicks(int ticks, int tenacityBp)
        {
            if (ticks < 0) throw new ArgumentOutOfRangeException(nameof(ticks));
            if (tenacityBp < 0) throw new ArgumentOutOfRangeException(nameof(tenacityBp));
            return (int)((long)ticks * Math.Max(0, StatTable.FullBp - tenacityBp) / StatTable.FullBp);
        }

        /// <summary>A share of the whole health, for the Smith. Rounded down, at least 1.</summary>
        public static int OfHealth(int maxHealth, int shareBp) =>
            Limited(Amount(maxHealth, nameof(maxHealth)) * Share(shareBp, nameof(shareBp)) / StatTable.FullBp);

        /// <summary>
        /// His health when a level, an item or a spec changes how much he can have. Less only cuts off what is above it. More gives the same
        /// amount, but only for what is above the highest he could have <b>in this life</b>. So nobody heals by going down and up again. A dead
        /// hero stays dead.
        /// </summary>
        /// <param name="highestMax">The largest maximum since he came to life. The hero has to remember it.</param>
        /// <returns>The new health, and the highest maximum to remember. A return to life begins again with full health and the maximum of then.</returns>
        public static (int Health, int HighestMax) HealthAfterChange(int health, int highestMax, int newMax)
        {
            if (highestMax <= 0) throw new ArgumentOutOfRangeException(nameof(highestMax));
            if (newMax <= 0) throw new ArgumentOutOfRangeException(nameof(newMax));
            if (health < 0 || health > highestMax) throw new ArgumentOutOfRangeException(nameof(health));
            int highest = Math.Max(highestMax, newMax);
            return (health == 0 ? 0 : Math.Min(newMax, health + (highest - highestMax)), highest);
        }

        private static long Pace(int attackSpeedBp) => StatTable.FullBp + (long)Math.Max(StatTable.LeastAttackSpeedBp, attackSpeedBp);

        private static long Amount(int value, string name) => value < 0 ? throw new ArgumentOutOfRangeException(name) : Math.Min(value, StatTable.Most);

        private static long Share(int bp, string name) => bp < 0 ? throw new ArgumentOutOfRangeException(name) : Math.Min(bp, StatTable.MostBp);

        private static int Limited(long value) => (int)Math.Max(1, Math.Min(StatTable.Most, value));
    }
}
