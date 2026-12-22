using System;

namespace Relay.Sim
{
    /// <summary>How long a hero stays dead (SPEC section 07).</summary>
    public static class RespawnRules
    {
        private const int BaseSeconds = 5;
        private const int MaxSeconds = 15;
        private const int TicksPerExtraSecond = 90 * Simulation.TicksPerSecond;

        /// <summary>5 s, one more for every full 90 s played, at most 15. The hero is back on deathTick plus this.</summary>
        public static int WaitTicks(int deathTick)
        {
            if (deathTick < 0) throw new ArgumentOutOfRangeException(nameof(deathTick));
            return Math.Min(Tune.DeathMax, Tune.DeathBase + deathTick / (30*Tune.DeathEvery)) * Simulation.TicksPerSecond;
        }
    }
}
