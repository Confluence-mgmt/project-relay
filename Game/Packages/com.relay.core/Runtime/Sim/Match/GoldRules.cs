using System;
using System.Collections.Generic;

namespace Relay.Sim
{
    /// <summary>What everything pays (SPEC section 08, rulings R78 to R80). The gold of a match only grows, nothing costs any.</summary>
    public static class GoldRules
    {
        /// <summary>For all helpers of one takedown together. See <see cref="TakedownRules.Assists"/>.</summary>
        public const int AssistTotal = 40;

        /// <summary>For each quarter of its HP that a gate loses, but the last. All who stand near it share this.</summary>
        public const int GatePiece = 60;

        /// <summary>Who is this near to the middle of a gate shares its pieces.</summary>
        public const int GatePieceMm = 12_000;

        /// <summary>For each hero of the other team when a gate falls, wherever it is, dead or alive.</summary>
        public const int GateFall = 60;

        /// <summary>Who is this near to a minion can get <see cref="MissedLastHit"/>.</summary>
        public const int MissedLastHitMm = 10_000;

        private const int BasePrice = 120, MinPrice = 60, MaxPrice = 300, GoldPerPriceStep = 4;
        private const int HeroesPerTeam = WorldState.SeatCount / 2;

        private const int FirstPassiveTick = 10 * Simulation.TicksPerSecond;

        /// <summary>
        /// What each hero gets on this tick for nothing, alive or dead. The first one comes on tick 300 itself
        /// (SPEC section 38). It does not know when the match ends: after that, do not ask.
        /// </summary>
        public static int Passive(int tick)
        {
            if (tick < 0) throw new ArgumentOutOfRangeException(nameof(tick));
            return tick >= FirstPassiveTick && (tick - FirstPassiveTick) % Simulation.TicksPerSecond == 0 ? 1 : 0;
        }

        /// <summary>What the hero who killed it gets. A hero has a price of its own: <see cref="PriceOf"/>.</summary>
        public static int LastHit(UnitKind killed)
        {
            switch (killed)
            {
                case UnitKind.MeleeMinion: return 16;
                case UnitKind.RangedMinion: return 20;
                case UnitKind.SiegeRam: return 32;
                case UnitKind.Camp: return 80;
                case UnitKind.Boss:
                case UnitKind.Gate:
                case UnitKind.Core: return 0;
                default: throw new ArgumentOutOfRangeException(nameof(killed));
            }
        }

        /// <summary>What a minion pays that no hero killed, to the nearest enemy hero. Everything else pays nothing then.</summary>
        public static int MissedLastHit(UnitKind killed) => LaneNumbers.IsMinion(killed) ? LastHit(killed) / 2 : 0;

        /// <summary>
        /// What the takedown of this hero pays (ruling R79). Whoever leads a team that leads is worth more, by the smaller of the two leads.
        /// Whoever is behind the average of the other team is worth less. All gold as it stood when the tick began.
        /// </summary>
        /// <param name="gold">What this hero has earned.</param>
        /// <param name="teamGold">What its whole team has earned, with this hero.</param>
        /// <param name="killerTeamGold">What the whole other team has earned.</param>
        public static int PriceOf(int gold, int teamGold, int killerTeamGold)
        {
            if (gold < 0) throw new ArgumentOutOfRangeException(nameof(gold));
            if (teamGold < gold) throw new ArgumentOutOfRangeException(nameof(teamGold));
            if (killerTeamGold < 0) throw new ArgumentOutOfRangeException(nameof(killerTeamGold));

            int own = gold - killerTeamGold / HeroesPerTeam, team = teamGold - killerTeamGold;
            int lead = own > 0 ? Math.Max(0, Math.Min(own, team)) : own;
            return Math.Min(MaxPrice, Math.Max(MinPrice, BasePrice + lead / GoldPerPriceStep));
        }

        /// <summary>Marks at 75, 50 and 25% of a gate's HP that this tick took it down to or past. Exactly on the mark counts.</summary>
        public static int GatePieces(int hpBefore, int hpAfter)
        {
            int maxHp = LaneNumbers.Of(UnitKind.Gate).MaxHp;
            if (hpBefore > maxHp) throw new ArgumentOutOfRangeException(nameof(hpBefore));
            if (hpAfter < 0 || hpAfter > hpBefore) throw new ArgumentOutOfRangeException(nameof(hpAfter));
            int pieces = 0;
            for (int quarter = 1; quarter < 4; quarter++)
                if (hpBefore > maxHp / 4 * quarter && hpAfter <= maxHp / 4 * quarter) pieces++;
            return pieces;
        }

        /// <summary>In equal parts. What does not divide goes to the first one.</summary>
        /// <param name="heroIds">Lowest first.</param>
        public static GoldShare[] Split(int gold, IReadOnlyList<int> heroIds)
        {
            var shares = new GoldShare[heroIds.Count];
            for (int i = 0; i < shares.Length; i++)
                shares[i] = new GoldShare(heroIds[i], gold / shares.Length + (i == 0 ? gold % shares.Length : 0));
            return shares;
        }

        /// <summary>What each of two heroes gets when both teams killed it at the same moment (ruling R41).</summary>
        public static int SharedLastHit(UnitKind killed) => LastHit(killed) / 2;
    }
}
