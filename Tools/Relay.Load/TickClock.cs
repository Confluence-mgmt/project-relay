using System;

namespace Relay.Load
{
    /// <summary>
    /// How late each tick begins. A match runs on a fixed clock: tick n is due n thirtieths of a second after the first one. When it begins later, all
    /// six players feel it, as a hitch or as an order that counts one tick later.
    /// </summary>
    public sealed class TickClock
    {
        /// <summary>More than this is late. The loop itself looks only once a millisecond, so one or two are normal.</summary>
        public const double LateMs = 10;

        /// <summary>A whole tick too late: then the next one was due already.</summary>
        public const double MissedMs = 1000.0 / TicksPerSecond;

        private const int TicksPerSecond = Sim.Simulation.TicksPerSecond;
        private double? _firstMs;
        private long _done;

        public long Ticks { get; private set; }
        public long Late { get; private set; }
        public long Missed { get; private set; }
        public double WorstMs { get; private set; }

        /// <summary>The host gave up so many times: it was too far behind to catch up, and moved its clock.</summary>
        public int GivenUp { get; private set; }

        /// <summary>Tell it after each call that did something.</summary>
        /// <param name="beganMs">When the call began.</param>
        /// <param name="ticks">How many ticks were done in it. All but the first were due later, so they are less late.</param>
        /// <param name="gaveUp">The host did as many as it may at once.</param>
        public void Did(double beganMs, int ticks, bool gaveUp)
        {
            _firstMs ??= beganMs;
            for (int i = 0; i < ticks; i++)
            {
                double late = beganMs - (_firstMs.Value + _done * 1000.0 / TicksPerSecond);
                _done++;
                Ticks++;
                if (late > LateMs) Late++;
                if (late > MissedMs) Missed++;
                WorstMs = Math.Max(WorstMs, late);
            }
            if (!gaveUp) return;
            GivenUp++;
            _firstMs = beganMs - (_done - 1) * 1000.0 / TicksPerSecond;
        }

        /// <summary>Counts from here on, on the same clock. What came before was the start.</summary>
        public void Forget() => (Ticks, Late, Missed, WorstMs, GivenUp) = (0, 0, 0, 0, 0);
    }
}
