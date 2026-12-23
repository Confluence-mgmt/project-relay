using System;

namespace Relay.Sim
{
    /// <summary>
    /// When in a tick something hit: <see cref="Numerator"/> / <see cref="Denominator"/> of the way through.
    /// The true time usually holds a square root and is no fraction at all, so this is the true time rounded down,
    /// with no other error. That gives what sorting needs: an earlier hit never sorts after a later one, and equal true
    /// times are always equal here. Hits less than one step apart can tie. Break ties by cast id, then target id.
    /// </summary>
    public readonly struct ImpactTime : IEquatable<ImpactTime>, IComparable<ImpactTime>
    {
        /// <summary>
        /// Steps in one sweep. At 20 m/s one step is 0.01 mm of travel. One shared value means comparing two times is
        /// comparing two ints. A larger one would overflow <see cref="Sweep"/>. Changing it changes replays.
        /// </summary>
        public const int Denominator = 65_536;

        /// <summary>0 (at the start) to <see cref="Denominator"/> (at the end).</summary>
        public readonly int Numerator;

        internal ImpactTime(int numerator) => Numerator = numerator;

        public int CompareTo(ImpactTime other) => Numerator.CompareTo(other.Numerator);
        public static bool operator <(ImpactTime a, ImpactTime b) => a.Numerator < b.Numerator;
        public static bool operator >(ImpactTime a, ImpactTime b) => a.Numerator > b.Numerator;
        public static bool operator <=(ImpactTime a, ImpactTime b) => a.Numerator <= b.Numerator;
        public static bool operator >=(ImpactTime a, ImpactTime b) => a.Numerator >= b.Numerator;
        public static bool operator ==(ImpactTime a, ImpactTime b) => a.Numerator == b.Numerator;
        public static bool operator !=(ImpactTime a, ImpactTime b) => a.Numerator != b.Numerator;
        public bool Equals(ImpactTime other) => this == other;
        public override bool Equals(object? obj) => obj is ImpactTime other && this == other;
        public override int GetHashCode() => Numerator;
        public override string ToString() => $"{Numerator}/{Denominator}";
    }
}
