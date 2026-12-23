using System;

namespace Relay.Sim
{
    /// <summary>
    /// One system's own random numbers, made from the match seed and the system's name.
    /// Generator: PCG32, the XSH-RR 64/32 variant (Melissa O'Neill, https://www.pcg-random.org).
    /// Seeding: SplitMix64 (Sebastiano Vigna, https://prng.di.unimi.it/splitmix64.c) over the seed and the FNV-1a of the name.
    /// Changing any of this, or renaming a stream, breaks every saved replay.
    /// </summary>
    public sealed class RandomStream
    {
        private const ulong Multiplier = 6364136223846793005UL;

        private readonly ulong _increment;
        private ulong _position;

        public RandomStream(ulong seed, string streamName)
        {
            if (string.IsNullOrEmpty(streamName)) throw new ArgumentException("A stream needs a name.", nameof(streamName));

            // Each UTF-16 code unit goes in as an int.
            var name = new StateHasher();
            foreach (var c in streamName) name.Add((int)c);

            var mix = SplitMix64(ref seed) ^ name.Checksum;
            var start = SplitMix64(ref mix);
            var sequence = SplitMix64(ref mix);

            // The same steps as pcg32_srandom_r(start, sequence).
            _increment = unchecked(sequence << 1) | 1UL;
            NextUInt32();
            _position = unchecked(_position + start);
            NextUInt32();
        }

        private RandomStream(RandomStreamState state)
        {
            _position = state.Position;
            _increment = state.Increment;
        }

        /// <summary>The current state, for saving and comparing.</summary>
        public RandomStreamState State => new RandomStreamState(_position, _increment);

        /// <summary>A stream that continues from a saved state.</summary>
        public static RandomStream Restore(RandomStreamState state)
        {
            if ((state.Increment & 1UL) == 0) throw new ArgumentException("Not the state of a random stream.", nameof(state));
            return new RandomStream(state);
        }

        /// <summary>A separate stream that will give the same numbers as this one from here on.</summary>
        public RandomStream Clone() => new RandomStream(State);

        /// <summary>Adds the state to the world checksum: position, then increment.</summary>
        public void WriteTo(StateHasher hasher)
        {
            hasher.Add(_position);
            hasher.Add(_increment);
        }

        /// <summary>The next number from the whole 32-bit range.</summary>
        public uint NextUInt32()
        {
            unchecked
            {
                var old = _position;
                _position = old * Multiplier + _increment;
                var shifted = (uint)(((old >> 18) ^ old) >> 27);
                var rotation = (int)(old >> 59);
                return (shifted >> rotation) | (shifted << (-rotation & 31));
            }
        }

        /// <summary>
        /// A number from 0 up to but not including <paramref name="bound"/>, each equally likely.
        /// Draws again when a number falls in the uneven part of the range, as pcg32_boundedrand_r does.
        /// </summary>
        public int Next(int bound)
        {
            if (bound <= 0) throw new ArgumentOutOfRangeException(nameof(bound), "The bound must be above zero.");

            var size = (uint)bound;
            var uneven = unchecked(0U - size) % size;
            uint value;
            do value = NextUInt32(); while (value < uneven);
            return (int)(value % size);
        }

        private static ulong SplitMix64(ref ulong state)
        {
            unchecked
            {
                state += 0x9e3779b97f4a7c15UL;
                var z = state;
                z = (z ^ (z >> 30)) * 0xbf58476d1ce4e5b9UL;
                z = (z ^ (z >> 27)) * 0x94d049bb133111ebUL;
                return z ^ (z >> 31);
            }
        }
    }
}
