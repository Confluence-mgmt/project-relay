using Relay.Sim;

namespace Relay.Game
{
    /// <summary>
    /// The time to draw by. It is that of another clock as long as this one runs. The clocks of the match stop when it ends or the
    /// server is silent, and a picture must not stop with them: a hero would hang in the air. So then this one goes on by itself.
    /// It is only for pictures. What the server said is not touched by it.
    /// </summary>
    public sealed class PictureClock
    {
        private double source;

        /// <summary>In ticks.</summary>
        public double Now { get; private set; }

        /// <summary>Call it every frame.</summary>
        /// <param name="tick">Of the other clock.</param>
        /// <param name="seconds">Since the last frame.</param>
        public void Follow(double tick, double seconds)
        {
            Now = tick != source ? tick : Now + seconds * Simulation.TicksPerSecond;
            source = tick;
        }
    }
}
