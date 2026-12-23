using System;

namespace Relay.Sim
{
    /// <summary>
    /// The hundredths of a tick that are left over from his last basics. Without them 3% attack speed would buy an archer nothing. It is the
    /// trick of ruling R9.
    /// </summary>
    public struct AttackPace
    {
        /// <summary>0 to 99.</summary>
        public int LeftHundredths { get; private set; }

        /// <summary>Call it for each basic that is released. It says in how many ticks the next one may be.</summary>
        /// <param name="basicHundredths">From <see cref="StatFormulas.BasicHundredths"/>, with the attack speed he has now.</param>
        /// <param name="isUnbroken">He attacked as soon as he could. After a pause nothing is left over.</param>
        public int Next(int basicHundredths, bool isUnbroken)
        {
            if (basicHundredths <= 0) throw new ArgumentOutOfRangeException(nameof(basicHundredths));
            long hundredths = (isUnbroken ? LeftHundredths : 0L) + basicHundredths;
            LeftHundredths = (int)(hundredths % 100);
            return (int)(hundredths / 100);
        }

        internal readonly void WriteTo(StateHasher hasher) => hasher.Add(LeftHundredths);
    }

    /// <summary>A crit that everybody can see coming. Each basic fills the meter by the crit chance, and the one that fills it is the crit.</summary>
    public struct CritMeter
    {
        /// <summary>0 to 9,999.</summary>
        public int FilledBp { get; private set; }

        /// <summary>Whether the next basic would be a crit. Then his fist or arrow glows, for both teams.</summary>
        public readonly bool IsNext(int critChanceBp) => FilledBp + Chance(critChanceBp) >= StatTable.FullBp;

        /// <summary>Call it when a basic is released, on anything. A crit that is blocked or misses is spent too.</summary>
        /// <returns>Whether this one is a crit.</returns>
        public bool Release(int critChanceBp)
        {
            FilledBp += Chance(critChanceBp);
            if (FilledBp < StatTable.FullBp) return false;
            FilledBp -= StatTable.FullBp;
            return true;
        }

        internal readonly void WriteTo(StateHasher hasher) => hasher.Add(FilledBp);

        private static int Chance(int bp) => bp < 0 ? throw new ArgumentOutOfRangeException(nameof(bp)) : Math.Min(bp, StatTable.FullBp);
    }
}
