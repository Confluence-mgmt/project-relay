using Relay.Sim;

namespace Relay.Protocol
{
    // Ticks, sequences and counts are unsigned 32-bit on the wire (SPEC section 39) and int in the simulation.
    // They are written with WriteI32, which gives the same bytes. Anything over int.MaxValue reads as negative,
    // and every range check refuses that.
    internal static class WireLimits
    {
        // Ids have two bytes where many of them are sent. A match of 16 minutes has less than a thousand minions.
        private const int MaxEntityId = ushort.MaxValue;

        /// <summary>One that somebody can have. The numbers between the kinds are nobody's.</summary>
        public static bool IsEntity(int id) => EntityIds.IsHero(id) || IsUnit(id) || id == EntityIds.Smith;

        /// <summary>Everyone who has a <see cref="UnitSnapshot"/>.</summary>
        public static bool IsUnit(int id) => EntityIds.IsStructure(id) || EntityIds.IsCamp(id) || EntityIds.IsMinion(id) && id <= MaxEntityId;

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
