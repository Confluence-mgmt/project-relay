using System;

namespace Relay.Sim
{
    /// <summary>
    /// Builds the 64-bit checksum of the world with FNV-1a (Fowler, Noll and Vo, http://www.isthe.com/chongo/tech/comp/fnv/).
    /// Values go in lowest byte first: int and length 4 bytes, long and ulong 8, bool 1.
    /// It finds differences between honest runs. It is not protection against tampering.
    /// The type of a value is not part of the checksum, so write fields in one fixed order and
    /// call <see cref="AddLength"/> before every list. Cast enums to int.
    /// </summary>
    public sealed class StateHasher
    {
        private const ulong OffsetBasis = 0xcbf29ce484222325UL;
        private const ulong Prime = 0x100000001b3UL;

        /// <summary>The checksum of everything added so far. Reading it changes nothing.</summary>
        public ulong Checksum { get; private set; } = OffsetBasis;

        public void Add(int value) => AddBytes(unchecked((uint)value), 4);

        public void Add(long value) => AddBytes(unchecked((ulong)value), 8);

        public void Add(ulong value) => AddBytes(value, 8);

        public void Add(bool value) => AddBytes(value ? 1UL : 0UL, 1);

        /// <summary>Adds the number of items in a list. Call it before the items, also for an empty list.</summary>
        public void AddLength(int length)
        {
            if (length < 0) throw new ArgumentOutOfRangeException(nameof(length), "A length cannot be negative.");
            Add(length);
        }

        private void AddBytes(ulong value, int count)
        {
            var hash = Checksum;
            for (var i = 0; i < count; i++)
            {
                hash = unchecked((hash ^ (value & 0xff)) * Prime);
                value >>= 8;
            }
            Checksum = hash;
        }
    }
}
