using System;

namespace Relay.Game
{
    /// <summary>
    /// Which server tick it is now, as well as it can be told from the snapshots, running evenly between them.
    /// It never runs far past the newest snapshot, so nothing is drawn that the server may never say.
    /// </summary>
    public sealed class ServerClock
    {
        /// <summary>SPEC section 21: movement is drawn 2 snapshots behind. That is 4 ticks, at 15 snapshots a second.</summary>
        public const int DelayTicks = 4;

        private const double TicksPerSecond = 30;

        // Past the newest snapshot by at most this, so one or two lost ones do not stop the clock.
        private const double MaxAheadTicks = 6;

        // Further off than this it jumps. Below that it runs a little faster or slower until it is right.
        private const double JumpTicks = 15;
        private const double PullPerSecond = 3;

        private int newest = -1;
        private double sinceNewest;

        /// <summary>For casts and shots, which are shown at the tick the server does them.</summary>
        public double Now { get; private set; }

        /// <summary>For the places of heroes.</summary>
        public double Shown => Math.Max(0, Now - DelayTicks);

        /// <summary>Call it every frame.</summary>
        /// <param name="seconds">Since the last frame.</param>
        /// <param name="newestTick">Of the newest snapshot.</param>
        public void Advance(double seconds, int newestTick)
        {
            bool isFirst = newest < 0;
            if (newestTick > newest)
            {
                newest = newestTick;
                sinceNewest = 0;
            }
            else
            {
                sinceNewest += seconds;
            }

            // Tick 0 lasts until every player is there.
            double limit = newest == 0 ? 0 : newest + MaxAheadTicks;
            double target = Math.Min(limit, newest + sinceNewest * TicksPerSecond);
            if (isFirst || Math.Abs(target - Now) > JumpTicks)
            {
                Now = target;
                return;
            }
            double next = Now + seconds * TicksPerSecond;
            next += (target - next) * Math.Min(1, seconds * PullPerSecond);
            Now = Math.Max(Now, Math.Min(next, limit));
        }
    }
}
