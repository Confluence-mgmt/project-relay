using System;

namespace Relay.Sim
{
    /// <summary>A moving circle against a circle that stands still.</summary>
    public static class Sweep
    {
        /// <summary>Largest reach that cannot overflow for a sweep between any two points on the map.</summary>
        public const int MaxReachMm = 18_000;

        /// <summary>
        /// Moves a circle in a straight line and finds when it first touches the target. Touching counts.
        /// A circle that already touches at the start hits at time 0, even if it is moving away.
        /// If the target moves too, add its movement backwards to <paramref name="to"/>.
        /// </summary>
        /// <param name="from">Center at the start of the tick.</param>
        /// <param name="to">Center at the end of the tick.</param>
        /// <param name="target">Center of the still circle.</param>
        /// <param name="reachMm">Both radii added together. Below zero never hits.</param>
        /// <param name="time">Time of first contact. Only meaningful when the result is true.</param>
        public static bool TryHit(Vec2 from, Vec2 to, Vec2 target, int reachMm, out ImpactTime time)
        {
            if (reachMm > MaxReachMm) throw new ArgumentOutOfRangeException(nameof(reachMm));
            time = default;
            if (reachMm < 0) return false;

            long reachSquared = (long)reachMm * reachMm;
            Vec2 start = from - target; // the target is now at zero
            Vec2 move = to - from;
            if (start.LengthSquared <= reachSquared) return true;

            long approach = -Vec2.Dot(start, move);
            if (approach <= 0) return false; // standing still, or not getting closer

            // The path as an endless line passes the target at |cross| / |move|. Compare that with the reach, exactly:
            // for whole numbers, cross squared <= n is the same as |cross| <= the root of n rounded down.
            long moveSquared = move.LengthSquared;
            long cross = (long)start.X * move.Y - (long)start.Y * move.X;
            if (Math.Abs(cross) > IntMath.Sqrt(reachSquared * moveSquared)) return false;

            // The line touches. If the move ends before the closest point, it must have reached the target by then.
            if (approach > moveSquared && (to - target).LengthSquared > reachSquared) return false;

            // Find the last step that is not after first contact: still on the way in, and not closer than the reach.
            // Both are true up to some step and false from there on, so halving finds it with no rounding at all.
            int low = 0, high = ImpactTime.Denominator + 1;
            while (high - low > 1)
            {
                int middle = (low + high) / 2;
                bool notAfterContact = middle * moveSquared <= approach * ImpactTime.Denominator
                    && !IsCloserThanReach(start, move, middle, reachMm);
                if (notAfterContact) low = middle;
                else high = middle;
            }
            time = new ImpactTime(low);
            return true;
        }

        /// <summary>Strictly closer than the reach at the given step. Everything is scaled up by the denominator.</summary>
        private static bool IsCloserThanReach(Vec2 start, Vec2 move, int step, int reachMm)
        {
            long x = Math.Abs((long)start.X * ImpactTime.Denominator + (long)move.X * step);
            long y = Math.Abs((long)start.Y * ImpactTime.Denominator + (long)move.Y * step);
            long reach = (long)reachMm * ImpactTime.Denominator;
            // Checking each axis first keeps the squares below small enough for a long.
            return x < reach && y < reach && x * x + y * y < reach * reach;
        }
    }
}
