using System;

namespace Relay.Sim
{
    /// <summary>
    /// An axis-aligned rectangle on the map, in whole millimetres. Its edges and corners belong to it, for walls and for
    /// brush alike. That rule looks the same from both sides of the map, and two walls that meet leave no gap.
    /// </summary>
    public readonly struct MapRect
    {
        public readonly Vec2 SouthWest;
        public readonly Vec2 NorthEast;

        public MapRect(Vec2 southWest, Vec2 northEast)
        {
            if (southWest.X > northEast.X || southWest.Y > northEast.Y)
                throw new ArgumentException("The first corner must be the south-west one.", nameof(southWest));
            SouthWest = southWest;
            NorthEast = northEast;
        }

        public bool Contains(Vec2 point) =>
            point.X >= SouthWest.X && point.X <= NorthEast.X && point.Y >= SouthWest.Y && point.Y <= NorthEast.Y;

        /// <summary>
        /// True when the straight line between two points meets this rectangle, even in one corner point. Exact.
        /// The order of the points does not matter.
        /// </summary>
        public bool Touches(Vec2 a, Vec2 b)
        {
            if (Math.Max(a.X, b.X) < SouthWest.X || Math.Min(a.X, b.X) > NorthEast.X) return false;
            if (Math.Max(a.Y, b.Y) < SouthWest.Y || Math.Min(a.Y, b.Y) > NorthEast.Y) return false;

            // Their bounds meet, so they are apart only if all four corners lie strictly on one side of the line.
            int sw = Side(a, b, SouthWest.X, SouthWest.Y), se = Side(a, b, NorthEast.X, SouthWest.Y);
            int nw = Side(a, b, SouthWest.X, NorthEast.Y), ne = Side(a, b, NorthEast.X, NorthEast.Y);
            return Math.Abs(sw + se + nw + ne) != 4;
        }

        /// <summary>1 when the point is left of the line from a to b, -1 when right of it, 0 when on it.</summary>
        private static int Side(Vec2 a, Vec2 b, int x, int y) =>
            Math.Sign(((long)b.X - a.X) * ((long)y - a.Y) - ((long)b.Y - a.Y) * ((long)x - a.X));
    }
}
