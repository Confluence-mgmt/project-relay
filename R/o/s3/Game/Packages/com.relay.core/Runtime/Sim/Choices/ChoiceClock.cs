using System;

namespace Relay.Sim
{
    /// <summary>The two moments of a match at which a player chooses.</summary>
    public enum ChoiceTier
    {
        Branch = 1,

        /// <summary>One of the two that belong to the branch the player has.</summary>
        Upgrade = 2,
    }

    /// <summary>When the choices are open (SPEC sections 08 and 15).</summary>
    public static class ChoiceClock
    {
        /// <summary>A pick counts on the first of these ticks up to the last. On the tick after them it is too late.</summary>
        public const int WindowTicks = 15 * Simulation.TicksPerSecond;

        /// <summary>02:00.</summary>
        private const int BranchTick = 120 * Simulation.TicksPerSecond;

        /// <summary>06:00.</summary>
        private const int UpgradeTick = 360 * Simulation.TicksPerSecond;

        /// <summary>The first tick on which a pick counts.</summary>
        public static int OpenTick(ChoiceTier tier) => tier switch
        {
            ChoiceTier.Branch => BranchTick,
            ChoiceTier.Upgrade => UpgradeTick,
            _ => throw new ArgumentOutOfRangeException(nameof(tier)),
        };

        /// <summary>The first tick on which a pick no longer counts. Whoever has none gets the left one on it.</summary>
        public static int DeadlineTick(ChoiceTier tier) => OpenTick(tier) + WindowTicks;
    }
}
