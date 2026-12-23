using System;
using System.Buffers.Binary;

namespace Relay.Protocol
{
    /// <summary>
    /// Reads little-endian fields from untrusted bytes. It never throws and never allocates.
    /// The first bad read sets <see cref="Failed"/> for good. Every later read returns zero, false or an empty span,
    /// so decode a whole message, then check <see cref="IsComplete"/> once before using any of it.
    /// This is a mutable struct: pass it by <c>ref</c>, or the callee advances a copy.
    /// </summary>
    public ref struct WireReader
    {
        private ReadOnlySpan<byte> _rest;

        public WireReader(ReadOnlySpan<byte> source)
        {
            _rest = source;
            Failed = false;
        }

        public bool Failed { get; private set; }

        /// <summary>Bytes not yet read. Zero after a failure.</summary>
        public int Remaining => _rest.Length;

        /// <summary>Every byte was read and nothing failed. False when a message has trailing bytes.</summary>
        public bool IsComplete => !Failed && _rest.IsEmpty;

        /// <summary>Lets a message decoder reject a well-formed but illegal value, such as an unknown enum.</summary>
        public void Fail()
        {
            Failed = true;
            _rest = default;
        }

        public byte ReadU8() => TryTake(1, out var bytes) ? bytes[0] : (byte)0;

        public ushort ReadU16() => TryTake(2, out var bytes) ? BinaryPrimitives.ReadUInt16LittleEndian(bytes) : (ushort)0;

        public uint ReadU32() => TryTake(4, out var bytes) ? BinaryPrimitives.ReadUInt32LittleEndian(bytes) : 0;

        public ulong ReadU64() => TryTake(8, out var bytes) ? BinaryPrimitives.ReadUInt64LittleEndian(bytes) : 0;

        public int ReadI32() => TryTake(4, out var bytes) ? BinaryPrimitives.ReadInt32LittleEndian(bytes) : 0;

        /// <summary>One byte, 0 or 1. Anything else fails.</summary>
        public bool ReadBool()
        {
            var value = ReadU8();
            if (value > 1) Fail();
            return value == 1;
        }

        /// <summary>
        /// A u16 length, then that many bytes. Fails when the length is over <paramref name="maxLength"/> or over
        /// what remains. The result is a view of the source buffer: copy it to keep it after the buffer is reused.
        /// </summary>
        public ReadOnlySpan<byte> ReadBlock(int maxLength)
        {
            int length = ReadU16();
            if (length > maxLength) Fail();
            return TryTake(length, out var bytes) ? bytes : default;
        }

        private bool TryTake(int count, out ReadOnlySpan<byte> bytes)
        {
            if (Failed || count > _rest.Length)
            {
                Fail();
                bytes = default;
                return false;
            }
            bytes = _rest.Slice(0, count);
            _rest = _rest.Slice(count);
            return true;
        }
    }
}
