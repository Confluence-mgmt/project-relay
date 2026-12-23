using System;

namespace Relay.Sim
{
    /// <summary>What a level is (docs/design/STATS.md, "Levels"). Experience is counted in hundredths, so that no share of it is ever rounded.</summary>
    public static class LevelRules
    {
        /// <summary>All that counts. Whoever is at the last level gets no more.</summary>
        public static readonly int MostHundredths = 100 * StatTable.ExperienceForLevel[StatTable.MostLevel - 1];

        public static int LevelOf(int experienceHundredths)
        {
            if (experienceHundredths < 0) throw new ArgumentOutOfRangeException(nameof(experienceHundredths));
            int level = StatTable.MostLevel;
            while (experienceHundredths < 100L * StatTable.ExperienceForLevel[level - 1]) level--;
            return level;
        }

        /// <summary>
        /// What an ability has at this level, of its first value. The steps of the ultimate are added to that, not multiplied with it.
        /// </summary>
        public static int AbilityBp(int level, bool isUltimate)
        {
            int bp = StatTable.FullBp + (Checked(level) - 1) * StatTable.AbilityPerLevelBp;
            if (!isUltimate || level < StatTable.UltimateSecondLevel) return bp;
            return bp + (level < StatTable.UltimateThirdLevel ? StatTable.UltimateSecondBp : StatTable.UltimateThirdBp);
        }

        public static bool HasUltimate(int level) => Checked(level) >= StatTable.UltimateLevel;

        internal static int Checked(int level) =>
            level < 1 || level > StatTable.MostLevel ? throw new ArgumentOutOfRangeException(nameof(level)) : level;
    }

    /// <summary>The experience of one hero. It only grows, also while he is dead.</summary>
    public struct HeroLevel
    {
        public int Hundredths { get; private set; }

        /// <summary>1 at the start.</summary>
        public readonly int Level => LevelRules.LevelOf(Hundredths);

        /// <returns>How many levels he went up, more than one if he got much.</returns>
        public int Add(int hundredths)
        {
            if (hundredths < 0) throw new ArgumentOutOfRangeException(nameof(hundredths));
            int before = Level;
            Hundredths = (int)Math.Min(LevelRules.MostHundredths, (long)Hundredths + hundredths);
            return Level - before;
        }

        internal readonly void WriteTo(StateHasher hasher) => hasher.Add(Hundredths);
    }
}
