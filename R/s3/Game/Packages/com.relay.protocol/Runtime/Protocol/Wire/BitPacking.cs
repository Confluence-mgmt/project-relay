namespace Relay.Protocol
{
    /// <summary>
    /// Writes values of any number of bits one after the other, lowest bit first. Use one for a whole block, and <see cref="Flush"/> at its end.
    /// This is a mutable struct: pass it by <c>ref</c>.
    /// </summary>
    internal struct BitWriter
    {
        private ulong _held;
        private int _count;

        /// <param name="value">Checked by the message before. From 0, and it must fit.</param>
        /// <param name="bits">1 to 32.</param>
        public void Write(ref WireWriter writer, int value, int bits)
        {
            _held |= (ulong)(uint)value << _count;
            for (_count += bits; _count >= 8; _count -= 8)
            {
                writer.WriteU8((byte)(_held & 0xFF));
                _held >>= 8;
            }
        }

        public void Write(ref WireWriter writer, bool value) => Write(ref writer, value ? 1 : 0, 1);

        /// <summary>Fills up the last byte with zeros.</summary>
        public void Flush(ref WireWriter writer)
        {
            if (_count > 0) writer.WriteU8((byte)(_held & 0xFF));
            _held = 0;
            _count = 0;
        }
    }

    /// <summary>The other way round, from untrusted bytes. It never throws: past the end everything is zero, and the <see cref="WireReader"/> says that it failed.</summary>
    internal struct BitReader
    {
        private ulong _held;
        private int _count;

        /// <param name="bits">1 to 31, so that nothing it gives back is below zero.</param>
        public int Read(ref WireReader reader, int bits)
        {
            for (; _count < bits; _count += 8) _held |= (ulong)reader.ReadU8() << _count;
            int value = (int)(_held & ((1UL << bits) - 1));
            _held >>= bits;
            _count -= bits;
            return value;
        }

        public bool Read(ref WireReader reader) => Read(ref reader, 1) == 1;

        /// <summary>The rest of the last byte. It must be zero, or two different messages would mean the same.</summary>
        public readonly bool IsRestEmpty => _held == 0;
    }
}
