using System;
using System.Collections.Generic;

namespace Relay.Sim
{
    /// <summary>
    /// Sums about the middle line of a road. Everything is rounded the same way on both sides of zero, so the mirrored question about
    /// the mirrored road gets the mirrored answer.
    /// </summary>
    internal static class LaneRoad
    {
        /// <summary>The place on the line that is nearest. Of two equally near ones the one that comes first.</summary>
        /// <param name="along">How far that is from the start of the road.</param>
        public static Vec2 Nearest(IReadOnlyList<Vec2> road, Vec2 place, out int along)
        {
            Vec2 best = road[0];
            long bestSquared = long.MaxValue;
            int before = 0;
            along = 0;
            for (int i = 1; i < road.Count; i++)
            {
                Vec2 start = road[i - 1], part = road[i] - start;
                Vec2 near = start + Share(part, Math.Clamp(Vec2.Dot(place - start, part), 0, part.LengthSquared), part.LengthSquared);
                long squared = (place - near).LengthSquared;
                if (squared < bestSquared)
                {
                    best = near;
                    bestSquared = squared;
                    along = before + (int)(near - start).Length;
                }
                before += (int)part.Length;
            }
            return best;
        }

        /// <summary>The place this far from the start, or the end of the road when it is shorter.</summary>
        public static Vec2 At(IReadOnlyList<Vec2> road, int along)
        {
            for (int i = 1; i < road.Count; i++)
            {
                Vec2 part = road[i] - road[i - 1];
                int length = (int)part.Length;
                if (along < length) return road[i - 1] + Share(part, along, length);
                along -= length;
            }
            return road[road.Count - 1];
        }

        /// <summary>True when the line comes this near to a place, edge included. Exact, so the direction of the road does not matter.</summary>
        public static bool IsWithin(IReadOnlyList<Vec2> road, Vec2 place, int distanceMm)
        {
            for (int i = 1; i < road.Count; i++)
            {
                Vec2 a = road[i - 1], b = road[i];
                if (place.X < Math.Min(a.X, b.X) - distanceMm || place.X > Math.Max(a.X, b.X) + distanceMm
                    || place.Y < Math.Min(a.Y, b.Y) - distanceMm || place.Y > Math.Max(a.Y, b.Y) + distanceMm) continue;
                if (Ranges.InRange(a, place, distanceMm) || Ranges.InRange(b, place, distanceMm)) return true;

                Vec2 part = b - a, way = place - a;
                long along = Vec2.Dot(way, part);
                if (along <= 0 || along >= part.LengthSquared) continue;
                long cross = Math.Abs((long)part.X * way.Y - (long)part.Y * way.X);
                if (cross <= IntMath.Sqrt((long)distanceMm * distanceMm * part.LengthSquared)) return true;
            }
            return false;
        }

        /// <summary>A part of an offset, rounded to nearest.</summary>
        public static Vec2 Share(Vec2 offset, long share, long of) =>
            new Vec2((int)IntMath.DivRound(offset.X * share, of), (int)IntMath.DivRound(offset.Y * share, of));
    }
}
