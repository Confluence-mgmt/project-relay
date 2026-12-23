using System;

namespace Relay.Sim
{
    /// <summary>
    /// Whether a basic is a crit (ruling R123): by chance, and as in League not by pure luck. After misses the chance goes up and after a crit it goes down, so
    /// that in the long run it is exactly what his items say, and nobody waits for ever.
    /// <para>The dice come from the seed of the match, the hero and the number of his basics. So a replay has the same crits, and what others do changes
    /// nothing. The seed never leaves the server: a client learns of a crit when it lands.</para>
    /// <para>Abilities do not crit, unless a spec or an item says so (<see cref="SpecChange.CritBp"/>), and that has nothing to do with these dice. Structures
    /// are never hit by one: do not ask for them.</para>
    /// It never changes itself: put <c>Next</c> in its place.
    /// </summary>
    public readonly struct CritDice
    {
        // League: a fifth of what is missing always counts, and five misses in a row are as much as it looks back.
        private const int PullPart = 5, MostMisses = 5;

        private CritDice(int thrown, int owedBp) => (Thrown, OwedBp) = (thrown, owedBp);

        /// <summary>How many of his basics could have been one.</summary>
        public int Thrown { get; }

        /// <summary>How much luck he has still to get: the chance of every basic since the first, less a whole one for each crit.</summary>
        public int OwedBp { get; }

        /// <summary>The chance of his next basic, in bp. Not for the screen: there stands the one of his sheet.</summary>
        public int ChanceBp(int critChanceBp)
        {
            if (critChanceBp < 0) throw new ArgumentOutOfRangeException(nameof(critChanceBp));
            if (critChanceBp == 0 || critChanceBp >= StatTable.FullBp) return Math.Min(critChanceBp, StatTable.FullBp);
            return Math.Max(0, Math.Min(StatTable.FullBp, critChanceBp + OwedBp / PullPart));
        }

        /// <summary>For each basic that is released at someone who can feel it. One that is blocked or misses is spent too.</summary>
        /// <param name="seed">Of the match.</param>
        public (CritDice Next, bool IsCrit) Release(ulong seed, int heroId, int critChanceBp)
        {
            if (!EntityIds.IsHero(heroId)) throw new ArgumentOutOfRangeException(nameof(heroId));
            int chance = ChanceBp(critChanceBp);
            if (chance == 0 && critChanceBp == 0) return (this, false); // he has no such stat, so nothing is owed
            bool isCrit = Roll(seed, heroId, Thrown) < chance;
            int each = Math.Min(critChanceBp, StatTable.FullBp);
            int owed = Math.Min(MostMisses * each, OwedBp + each - (isCrit ? StatTable.FullBp : 0));
            return (new CritDice(Thrown + 1, owed), isCrit);
        }

        /// <returns>0 to 9,999, each as likely as the others to a millionth of a millionth.</returns>
        private static int Roll(ulong seed, int heroId, int number)
        {
            unchecked
            {
                ulong mixed = Mixed(Mixed(seed ^ 0x63726974UL) + (ulong)heroId * 0x9e3779b97f4a7c15UL + (ulong)number);
                return (int)(mixed % StatTable.FullBp);
            }
        }

        // The last steps of SplitMix64, as in RandomStream.
        private static ulong Mixed(ulong z)
        {
            unchecked
            {
                z += 0x9e3779b97f4a7c15UL;
                z = (z ^ (z >> 30)) * 0xbf58476d1ce4e5b9UL;
                z = (z ^ (z >> 27)) * 0x94d049bb133111ebUL;
                return z ^ (z >> 31);
            }
        }

        public void WriteTo(StateHasher hasher)
        {
            hasher.Add(Thrown);
            hasher.Add(OwedBp);
        }
    }
}
