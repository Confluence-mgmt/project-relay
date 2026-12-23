using System;

namespace Relay.Sim
{
    /// <summary>
    /// A rectangle around zero, along the axes, against a moving body or point. All in the caller's own unit. Exact. The squares of the ground ask this,
    /// and so does a <see cref="Rampart"/>, which first turns the question into its own directions.
    /// </summary>
    internal static class Boxes
    {
        /// <summary>True when the moving body gets closer to the box than its radius. Touching is not closer.</summary>
        public static bool Overlap(Vec2 a, Vec2 b, int halfX, int halfY, int radius)
        {
            // The closest approach is at an end of the move or at a corner of the box, unless the move goes through the box.
            long radiusSquared = (long)radius * radius;
            if (ToBox(a, halfX, halfY) < radiusSquared || ToBox(b, halfX, halfY) < radiusSquared) return true;

            Vec2 move = b - a;
            long moveSquared = move.LengthSquared;
            bool left = false, right = false;
            for (int corner = 0; corner < 4; corner++)
            {
                Vec2 toCorner = new Vec2((corner & 1) == 0 ? -halfX : halfX, (corner & 2) == 0 ? -halfY : halfY) - a;
                long along = Vec2.Dot(toCorner, move);
                long cross = (long)move.X * toCorner.Y - (long)move.Y * toCorner.X;
                if (cross > 0) left = true;
                if (cross < 0) right = true;
                // As in Sweep: |cross| < root of n, for whole numbers, is |cross| <= the root of n - 1 rounded down.
                if (along > 0 && along < moveSquared && radiusSquared > 0
                    && Math.Abs(cross) <= IntMath.Sqrt(radiusSquared * moveSquared - 1)) return true;
            }
            bool sameColumn = Math.Max(a.X, b.X) > -halfX && Math.Min(a.X, b.X) < halfX;
            bool sameRow = Math.Max(a.Y, b.Y) > -halfY && Math.Min(a.Y, b.Y) < halfY;
            return sameColumn && sameRow && ((left && right) || moveSquared == 0);
        }

        /// <summary>Squared distance from a point.</summary>
        private static long ToBox(Vec2 point, int halfX, int halfY)
        {
            long x = Math.Max(Math.Abs(point.X) - halfX, 0), y = Math.Max(Math.Abs(point.Y) - halfY, 0);
            return x * x + y * y;
        }

        /// <summary>When a point on its way first touches the box, edge and corners included, rounded down.</summary>
        public static bool Touch(Vec2 from, Vec2 to, int halfX, int halfY, out ImpactTime time)
        {
            time = default;
            // The part of the way that is inside, as two fractions. It gets shorter with each axis.
            long enter = 0, enterOf = 1, leave = 1, leaveOf = 1;
            for (int axis = 0; axis < 2; axis++)
            {
                long start = axis == 0 ? from.X : from.Y, half = axis == 0 ? halfX : halfY;
                long move = axis == 0 ? (long)to.X - from.X : (long)to.Y - from.Y;
                if (move < 0) (start, move) = (-start, -move);
                long first = -half - start, last = half - start;
                if (move == 0)
                {
                    if (first > 0 || last < 0) return false;
                    continue;
                }
                if (first * enterOf > enter * move) (enter, enterOf) = (first, move);
                if (last * leaveOf < leave * move) (leave, leaveOf) = (last, move);
            }
            if (enter * leaveOf > leave * enterOf) return false;
            time = new ImpactTime((int)(enter * ImpactTime.Denominator / enterOf));
            return true;
        }
    }
}
