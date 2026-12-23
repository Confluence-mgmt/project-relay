using System;

namespace Relay.Sim
{
    /// <summary>How long a hero stays dead (ruling R81).</summary>
    public static class RespawnRules
    {
        private const int BaseSeconds = 8;
        private const int MaxSeconds = 25;
        private const int TicksPerExtraSecond = 45 * Simulation.TicksPerSecond;

        /// <summary>8 s, one more for every full 45 s played, at most 25. The hero is back on deathTick plus this.</summary>
        public static int WaitTicks(int deathTick)
        {
            if (deathTick < 0) throw new ArgumentOutOfRangeException(nameof(deathTick));
            return Math.Min(MaxSeconds, BaseSeconds + deathTick / TicksPerExtraSecond) * Simulation.TicksPerSecond;
        }
    }
}
