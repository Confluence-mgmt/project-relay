using System;

namespace Relay.Sim
{
    /// <summary>
    /// The capture ring of overtime (SPEC section 07): how long one team has been alone in it without a break.
    /// The default value is nobody.
    /// </summary>
    public readonly struct RingProgress
    {
        /// <summary>Five seconds.</summary>
        public const int CaptureTicks = 5 * Simulation.TicksPerSecond;

        /// <param name="ticks">Above zero. For nobody, use the default value.</param>
        public RingProgress(Team holder, int ticks)
        {
            if (ticks <= 0) throw new ArgumentOutOfRangeException(nameof(ticks));
            Holder = holder;
            Ticks = ticks;
        }

        /// <summary>Null when the ring is empty or contested.</summary>
        public Team? Holder { get; }

        /// <summary>Ticks in a row, the current one included.</summary>
        public int Ticks { get; }

        /// <summary>Counts one tick. Before overtime there is no ring, so nothing adds up.</summary>
        /// <param name="blueInside">Living blue heroes in the ring on this tick.</param>
        /// <param name="redInside">Living red heroes in the ring on this tick.</param>
        public RingProgress Next(int tick, int blueInside, int redInside)
        {
            if (tick < 0) throw new ArgumentOutOfRangeException(nameof(tick));
            if (blueInside < 0) throw new ArgumentOutOfRangeException(nameof(blueInside));
            if (redInside < 0) throw new ArgumentOutOfRangeException(nameof(redInside));

            if (tick < MatchClock.OvertimeTick || (blueInside > 0) == (redInside > 0)) return default;
            var alone = blueInside > 0 ? Team.Blue : Team.Red;
            return new RingProgress(alone, Holder == alone ? Ticks + 1 : 1);
        }
    }
}
