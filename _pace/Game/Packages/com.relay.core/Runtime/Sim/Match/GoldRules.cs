using System;

namespace Relay.Sim
{
    /// <summary>What everything pays (SPEC section 08). The gold of a match only grows, nothing costs any.</summary>
    public static class GoldRules
    {
        /// <summary>For all helpers of one takedown together. See <see cref="TakedownRules.Assists"/>.</summary>
        public const int AssistTotal = 40;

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

        /// <summary>What the hero who killed it gets. For a hero that is the takedown.</summary>
        public static int LastHit(UnitKind killed)
        {
            switch (killed)
            {
                case UnitKind.MeleeMinion: return 16;
                case UnitKind.RangedMinion: return 20;
                case UnitKind.SiegeRam: return 32;
                case UnitKind.Camp: return 80;
                case UnitKind.Hero: return 120;
                case UnitKind.Boss:
                case UnitKind.Gate:
                case UnitKind.Core: return 0;
                default: throw new ArgumentOutOfRangeException(nameof(killed));
            }
        }

        /// <summary>What each of two heroes gets when both teams killed it at the same moment (ruling R41).</summary>
        public static int SharedLastHit(UnitKind killed) => LastHit(killed) / 2;
    }
}
