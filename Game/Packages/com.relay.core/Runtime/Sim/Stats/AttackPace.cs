using System;

namespace Relay.Sim
{
    /// <summary>
    /// The hundredths of a tick that are left over from his last basics. Without them 3% attack speed would buy an archer nothing. It is the
    /// trick of ruling R9. It never changes itself: put <c>Next</c> in its place.
    /// </summary>
    public readonly struct AttackPace
    {
        private AttackPace(int leftHundredths) => LeftHundredths = leftHundredths;

        /// <summary>0 to 99.</summary>
        public int LeftHundredths { get; }

        /// <summary>For a client that is told how much is left.</summary>
        public static AttackPace Of(int leftHundredths) =>
            leftHundredths < 0 || leftHundredths > 99 ? throw new ArgumentOutOfRangeException(nameof(leftHundredths)) : new AttackPace(leftHundredths);

        /// <summary>For each basic that is released: in how many ticks the next one may be.</summary>
        /// <param name="basicHundredths">From <see cref="StatFormulas.BasicHundredths"/>, with the attack speed he has now.</param>
        /// <param name="isUnbroken">He attacked as soon as he could. After a pause nothing is left over.</param>
        public (AttackPace Next, int Ticks) Attack(int basicHundredths, bool isUnbroken)
        {
            if (basicHundredths <= 0) throw new ArgumentOutOfRangeException(nameof(basicHundredths));
            long hundredths = (isUnbroken ? LeftHundredths : 0L) + basicHundredths;
            return (new AttackPace((int)(hundredths % 100)), (int)(hundredths / 100));
        }

        public void WriteTo(StateHasher hasher) => hasher.Add(LeftHundredths);
    }

    /// <summary>
    /// A crit that everybody can see coming. Each basic fills the meter by the crit chance, and the one that fills it is the crit. It never
    /// changes itself: put <c>Next</c> in its place.
    /// </summary>
    public readonly struct CritMeter
    {
        private CritMeter(int filledBp) => FilledBp = filledBp;

        /// <summary>0 to 9,999.</summary>
        public int FilledBp { get; }

        /// <summary>Whether the next basic would be a crit. Then his fist or arrow glows, for both teams.</summary>
        public bool IsNext(int critChanceBp) => FilledBp + Chance(critChanceBp) >= StatTable.FullBp;

        /// <summary>For each basic that is released, on anything. A crit that is blocked or misses is spent too.</summary>
        public (CritMeter Next, bool IsCrit) Release(int critChanceBp)
        {
            bool isCrit = IsNext(critChanceBp);
            return (new CritMeter(FilledBp + Chance(critChanceBp) - (isCrit ? StatTable.FullBp : 0)), isCrit);
        }

        public void WriteTo(StateHasher hasher) => hasher.Add(FilledBp);

        private static int Chance(int bp) => bp < 0 ? throw new ArgumentOutOfRangeException(nameof(bp)) : Math.Min(bp, StatTable.FullBp);
    }
}
