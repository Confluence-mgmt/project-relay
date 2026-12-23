using System;
using Relay.Sim;

namespace Relay.Game
{
    /// <summary>A place or a way on the flat map in metres, for drawing between two whole millimetres. X is east, Y is north.</summary>
    public readonly struct MapPoint
    {
        private const float MmPerMetre = 1000f;
        private const int LongestWayMm = 1_000_000;

        public readonly float X;
        public readonly float Y;

        public MapPoint(float x, float y)
        {
            X = x;
            Y = y;
        }

        public float Length => (float)Math.Sqrt(X * X + Y * Y);

        public static MapPoint From(Vec2 map) => new MapPoint(map.X / MmPerMetre, map.Y / MmPerMetre);

        /// <summary>The nearest whole millimetre inside the map, which is what the server takes as a place to walk to.</summary>
        public Vec2 ToMap() => new Vec2(ToMm(X, Crossroads.HalfWidthMm), ToMm(Y, Crossroads.HalfHeightMm));

        /// <summary>The nearest whole millimetres of a way from one place to another. It may lead out of the map.</summary>
        public Vec2 ToWay() => new Vec2(ToMm(X, LongestWayMm), ToMm(Y, LongestWayMm));

        /// <summary>Length 1, or straight north when there is no direction in it.</summary>
        public MapPoint Normalized()
        {
            float length = Length;
            return length < 1e-6f ? new MapPoint(0f, 1f) : new MapPoint(X / length, Y / length);
        }

        public static MapPoint Lerp(MapPoint a, MapPoint b, float part) => a + (b - a) * part;

        public static MapPoint operator +(MapPoint a, MapPoint b) => new MapPoint(a.X + b.X, a.Y + b.Y);
        public static MapPoint operator -(MapPoint a, MapPoint b) => new MapPoint(a.X - b.X, a.Y - b.Y);
        public static MapPoint operator *(MapPoint a, float times) => new MapPoint(a.X * times, a.Y * times);

        public override string ToString() => $"({X:0.000}, {Y:0.000})";

        // Brought inside first: a cast from a far too large float would give nonsense.
        private static int ToMm(float metres, int limit) =>
            (int)Math.Round(Math.Max(-limit, Math.Min(limit, (double)metres * MmPerMetre)));
    }
}
