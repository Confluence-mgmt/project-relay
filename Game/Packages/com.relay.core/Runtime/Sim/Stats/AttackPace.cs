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
}
