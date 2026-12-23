namespace Relay.Sim
{
    /// <summary>When things happen in a match (SPEC section 07). Tick 0 is 00:00.</summary>
    public static class MatchClock
    {
        /// <summary>
        /// 15:00. The first tick that is no longer normal play: what happened up to the tick before counts for the result.
        /// </summary>
        public const int OvertimeTick = 15 * 60 * Simulation.TicksPerSecond;

        /// <summary>16:00. The first tick after overtime.</summary>
        public const int DrawTick = 16 * 60 * Simulation.TicksPerSecond;
    }
}
