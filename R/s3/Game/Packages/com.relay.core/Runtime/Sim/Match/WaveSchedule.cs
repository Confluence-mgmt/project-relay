using System;

namespace Relay.Sim
{
    /// <summary>The units of one wave, on one road, for one team.</summary>
    public readonly struct Wave
    {
        public Wave(int melee, int ranged, int rams)
        {
            Melee = melee;
            Ranged = ranged;
            Rams = rams;
        }

        public int Melee { get; }
        public int Ranged { get; }
        public int Rams { get; }
    }

    /// <summary>When waves spawn (SPEC section 07). Both teams get the same one on both roads.</summary>
    public static class WaveSchedule
    {
        private const int PeriodTicks = 25 * Simulation.TicksPerSecond;
        private const int FirstRamTick = 10 * 60 * Simulation.TicksPerSecond;

        /// <summary>
        /// The wave that spawns on this tick, or null. Waves come until 15:00: only bosses stop at 11:30 (ruling R5).
        /// The extra ram a boss pays is not in here.
        /// </summary>
        public static Wave? At(int tick)
        {
            if (tick < 0) throw new ArgumentOutOfRangeException(nameof(tick));
            if (tick >= MatchClock.OvertimeTick || tick % PeriodTicks != 0) return null;

            // 10:00 is itself a wave, so every second one from there is every two periods.
            bool ram = tick >= FirstRamTick && (tick - FirstRamTick) % (2 * PeriodTicks) == 0;
            return new Wave(3, 2, ram ? 1 : 0);
        }
    }
}
