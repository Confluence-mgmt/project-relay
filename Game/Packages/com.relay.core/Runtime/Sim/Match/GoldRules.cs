using System;
using System.Collections.Generic;

namespace Relay.Sim
{
    /// <summary>What everything pays (SPEC section 08, rulings R78 and R80). The gold of a match only grows, nothing costs any.</summary>
    public static class GoldRules
    {
        /// <summary>
        /// <b>The one factor between League and us</b> (ruling R124), in tenths. Every price is League's own, and everything that pays gold pays League's amount
        /// times this. Our match is half as long, that alone is 2. The rest is what our map does not have: dragons, a baron, a second jungle and eight more gates
        /// (ITEMS.md, "Gold and prices"). Whoever wants items earlier or later changes this number and nothing else.
        /// </summary>
        internal const int LeagueTenths = 25;

        /// <summary>For each quarter of its HP that a gate loses, but the last. All who stand near it share this. League: a plate, 120.</summary>
        public const int GatePiece = 120 * LeagueTenths / 10;

        /// <summary>Who is this near to the middle of a gate shares its pieces.</summary>
        public const int GatePieceMm = 12_000;

        /// <summary>For each hero of the other team when a gate falls, wherever it is, dead or alive. League: 300 for the first turret, a third of it.</summary>
        public const int GateFall = 100 * LeagueTenths / 10;

        /// <summary>Who is this near to a minion can get <see cref="MissedLastHit"/>.</summary>
        public const int MissedLastHitMm = 10_000;

        private const int FirstPassiveTick = 10 * Simulation.TicksPerSecond;

        /// <summary>
        /// What each hero gets on this tick for nothing, alive or dead. The first one comes on tick 300 itself
        /// (SPEC section 38). It does not know when the match ends: after that, do not ask. League: 20.4 in ten seconds.
        /// </summary>
        public static int Passive(int tick)
        {
            if (tick < 0) throw new ArgumentOutOfRangeException(nameof(tick));
            if (tick < FirstPassiveTick || (tick - FirstPassiveTick) % Simulation.TicksPerSecond != 0) return 0;
            // 51 in ten seconds: 5 each, and one more on the first.
            const int inTen = 204 * LeagueTenths / 100;
            return inTen / 10 + ((tick - FirstPassiveTick) / Simulation.TicksPerSecond % 10 < inTen % 10 ? 1 : 0);
        }

        /// <summary>What the hero who killed it gets. League: 20, 14, 50, and a camp about 90. What a hero pays is in <see cref="BountyRules"/>.</summary>
        public static int LastHit(UnitKind killed)
        {
            switch (killed)
            {
                case UnitKind.MeleeMinion: return 20 * LeagueTenths / 10;
                case UnitKind.RangedMinion: return 14 * LeagueTenths / 10;
                case UnitKind.SiegeRam: return 50 * LeagueTenths / 10;
                case UnitKind.Camp: return 90 * LeagueTenths / 10;
                case UnitKind.Boss:
                case UnitKind.Gate:
                case UnitKind.Core: return 0;
                default: throw new ArgumentOutOfRangeException(nameof(killed));
            }
        }

        /// <summary>What a minion pays that no hero killed, to the nearest enemy hero. Everything else pays nothing then.</summary>
        public static int MissedLastHit(UnitKind killed) => LaneNumbers.IsMinion(killed) ? LastHit(killed) / 2 : 0;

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
