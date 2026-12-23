using System;

namespace Relay.Sim
{
    /// <summary>A position or an offset in whole millimetres. Positive X is east, positive Y is north.</summary>
    public readonly struct Vec2 : IEquatable<Vec2>
    {
        public readonly int X;
        public readonly int Y;

        public Vec2(int x, int y)
        {
            X = x;
            Y = y;
        }

        /// <summary>Exact. Compare this with a squared distance when you can, it needs no root.</summary>
        public long LengthSquared => Dot(this, this);

        /// <summary>Length in millimetres, rounded down.</summary>
        public long Length => IntMath.Sqrt(LengthSquared);

        public static long Dot(Vec2 a, Vec2 b) => (long)a.X * b.X + (long)a.Y * b.Y;

        public static Vec2 operator +(Vec2 a, Vec2 b) => new Vec2(a.X + b.X, a.Y + b.Y);
        public static Vec2 operator -(Vec2 a, Vec2 b) => new Vec2(a.X - b.X, a.Y - b.Y);
        public static Vec2 operator -(Vec2 a) => new Vec2(-a.X, -a.Y);

        public static bool operator ==(Vec2 a, Vec2 b) => a.X == b.X && a.Y == b.Y;
        public static bool operator !=(Vec2 a, Vec2 b) => !(a == b);
        public bool Equals(Vec2 other) => this == other;
        public override bool Equals(object? obj) => obj is Vec2 other && this == other;
        public override int GetHashCode() => unchecked(X * 397 + Y);
        public override string ToString() => $"({X}, {Y})";
    }
}
