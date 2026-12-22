using Relay.Sim;

namespace Relay.Protocol
{
    // Ticks, sequences and counts are unsigned 32-bit on the wire (SPEC section 39) and int in the simulation.
    // They are written with WriteI32, which gives the same bytes. Anything over int.MaxValue reads as negative,
    // and every range check refuses that.
    internal static class WireLimits
    {
        /// <summary>In Phase 1 only the six heroes have an entity id.</summary>
        private const int MaxEntityId = WorldState.SeatCount;

        public static bool IsEntity(int id) => id > EntityIds.None && id <= MaxEntityId;

        public static bool IsEntityOrNone(int id) => id == EntityIds.None || IsEntity(id);

        /// <summary>Whether these can be the X and Y of a <see cref="Direction"/>.</summary>
        public static bool IsDirection(Vec2 value)
        {
            // The axes first: squaring two extreme ones would overflow.
            if (!IsWithin(value.X, Direction.Scale) || !IsWithin(value.Y, Direction.Scale)) return false;
            // Each axis of a Direction is rounded by at most half, so its length is off by less than one.
            const long shortest = Direction.Scale - 1, longest = Direction.Scale + 1;
            return value.LengthSquared >= shortest * shortest && value.LengthSquared <= longest * longest;
        }

        public static bool IsWithin(int value, int limit) => value >= -limit && value <= limit;
    }
}
