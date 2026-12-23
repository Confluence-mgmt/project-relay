namespace Relay.Sim
{
    /// <summary>Distance tests. The edge counts as inside (SPEC section 38).</summary>
    public static class Ranges
    {
        /// <summary>Center to center. For a structure, add its radius to the range (SPEC section 38).</summary>
        public static bool InRange(Vec2 a, Vec2 b, int rangeMm) =>
            rangeMm >= 0 && (b - a).LengthSquared <= (long)rangeMm * rangeMm;
    }
}
