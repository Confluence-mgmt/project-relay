using System;

namespace Relay.Sim
{
    /// <summary>
    /// What earned gold makes of a hero (SPEC section 08). Ranks change at the end of a tick, and their bonuses
    /// count from the next one (section 38).
    /// </summary>
    public static class RankRules
    {
        public const int MaxRank = 6;

        private const int GoldPerRank = 400;
        private const int HpPerRank = 25;
        private const int DamageBpPerRank = 200;

        /// <param name="earnedGold">Everything earned in this match.</param>
        public static int RankOf(int earnedGold)
        {
            if (earnedGold < 0) throw new ArgumentOutOfRangeException(nameof(earnedGold));
            int r=0; while(r<MaxRank && earnedGold>=Tune.Cost[r]) earnedGold-=Tune.Cost[r++]; return r;
        }

        /// <summary>What the rank adds to max HP, for a dead hero too.</summary>
        public static int MaxHpBonus(int rank)
        {
            CheckRank(rank, nameof(rank));
            return Tune.RankHp * rank;
        }

        /// <summary>The HP of a hero after going up. A dead one, at 0, stays dead.</summary>
        public static int HpAfterRankChange(int hp, int oldRank, int newRank)
        {
            if (hp < 0) throw new ArgumentOutOfRangeException(nameof(hp));
            if (newRank < oldRank) throw new ArgumentOutOfRangeException(nameof(newRank));
            int gained = MaxHpBonus(newRank) - MaxHpBonus(oldRank);
            return hp == 0 ? 0 : hp + gained;
        }

        /// <summary>
        /// The attacker multiplier for <see cref="DamageFormula.Compute"/>. Rank and temporary bonus are added before anything
        /// is multiplied. The rank counts against heroes and lane units only. Executes and shields do not use this.
        /// </summary>
        /// <param name="temporaryBonusBp">On top of 100%, 0 or more, as in <see cref="DamageBuff.BonusBp"/>.</param>
        public static int AttackerBp(int rank, int temporaryBonusBp, UnitKind target)
        {
            CheckRank(rank, nameof(rank));
            if (temporaryBonusBp < 0) throw new ArgumentOutOfRangeException(nameof(temporaryBonusBp));
            int rankBp = CountsAgainst(target) ? Tune.RankBp * rank : 0;
            return DamageFormula.FullBp + temporaryBonusBp + rankBp;
        }

        private static bool CountsAgainst(UnitKind target)
        {
            switch (target)
            {
                case UnitKind.Hero:
                case UnitKind.MeleeMinion:
                case UnitKind.RangedMinion:
                case UnitKind.SiegeRam: return true;
                case UnitKind.Camp:
                case UnitKind.Boss:
                case UnitKind.Gate:
                case UnitKind.Core: return false;
                default: throw new ArgumentOutOfRangeException(nameof(target));
            }
        }

        private static void CheckRank(int rank, string name)
        {
            if (rank < 0 || rank > MaxRank) throw new ArgumentOutOfRangeException(name);
        }
    }
}
