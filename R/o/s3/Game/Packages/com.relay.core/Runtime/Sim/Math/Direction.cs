using System;

namespace Relay.Sim
{
    /// <summary>
    /// Which way something points: a vector whose length is <see cref="Scale"/>, give or take rounding.
    /// The default value points nowhere. Only <see cref="From"/> and <see cref="TryFrom"/> make a usable one.
    /// </summary>
    public readonly struct Direction : IEquatable<Direction>
    {
        /// <summary>
        /// The length that stands for 1. At one million, rounding moves a point by about 0.1 mm across the whole map,
        /// and products of two directions and a map distance still fit in a long.
        /// Changing it changes every replay.
        /// </summary>
        public const int Scale = 1_000_000;

        public readonly int X;
        public readonly int Y;

        private Direction(int x, int y)
        {
            X = x;
            Y = y;
        }

        public static Direction From(Vec2 vector) => TryFrom(vector, out Direction direction)
            ? direction
            : throw new ArgumentException("A zero vector has no direction.", nameof(vector));

        /// <summary>False for a zero vector. The caller then keeps the last facing (SPEC section 32).</summary>
        public static bool TryFrom(Vec2 vector, out Direction direction)
        {
            direction = default;
            // Work on sizes and put the signs back last, so mirrored vectors give exactly mirrored directions.
            long x = Math.Abs((long)vector.X), y = Math.Abs((long)vector.Y);
            long longest = Math.Max(x, y);
            if (longest == 0) return false;

            // Grow short vectors first. The root is rounded down, and that only stays harmless when it is large.
            while (longest < 1L << 29)
            {
                x <<= 1;
                y <<= 1;
                longest <<= 1;
            }
            // Two sides of 2^31 (both int.MinValue) would overflow the sum of squares.
            if (longest > int.MaxValue)
            {
                x >>= 1;
                y >>= 1;
            }

            long length = IntMath.Sqrt(x * x + y * y);
            int unitX = (int)IntMath.DivRound(x * Scale, length);
            int unitY = (int)IntMath.DivRound(y * Scale, length);
            direction = new Direction(vector.X < 0 ? -unitX : unitX, vector.Y < 0 ? -unitY : unitY);
            return true;
        }

        /// <summary>
        /// The offset after going <paramref name="distance"/> this way. Each axis rounds to nearest, ties away from zero.
        /// The result is in the unit of the distance, so a caller that keeps finer steps than a millimetre
        /// (movement counts thirtieths, ruling R9) can pass those.
        /// </summary>
        public Vec2 Offset(int distance) => new Vec2(
            (int)IntMath.DivRound((long)X * distance, Scale),
            (int)IntMath.DivRound((long)Y * distance, Scale));

        public static Direction operator -(Direction d) => new Direction(-d.X, -d.Y);

        public static bool operator ==(Direction a, Direction b) => a.X == b.X && a.Y == b.Y;
        public static bool operator !=(Direction a, Direction b) => !(a == b);
        public bool Equals(Direction other) => this == other;
        public override bool Equals(object? obj) => obj is Direction other && this == other;
        public override int GetHashCode() => unchecked(X * 397 + Y);
        public override string ToString() => $"({X}, {Y})/{Scale}";
    }
}
