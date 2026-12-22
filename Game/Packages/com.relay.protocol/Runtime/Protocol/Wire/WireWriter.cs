using System;
using System.Buffers.Binary;

namespace Relay.Protocol
{
    /// <summary>
    /// Writes little-endian fields into a buffer the caller owns. It never throws, grows or allocates.
    /// A field that does not fit is not written at all and sets <see cref="Failed"/> for good.
    /// This is a mutable struct: pass it by <c>ref</c>, or the callee advances a copy.
    /// </summary>
    public ref struct WireWriter
    {
        private readonly Span<byte> _buffer;
        private int _length;

        public WireWriter(Span<byte> buffer)
        {
            _buffer = buffer;
            _length = 0;
            Failed = false;
        }

        public bool Failed { get; private set; }

        /// <summary>The bytes written so far. Empty after a failure, so half a message is never sent.</summary>
        public ReadOnlySpan<byte> Written => Failed ? default : _buffer.Slice(0, _length);

        public void WriteU8(byte value)
        {
            if (TryReserve(1, out var target)) target[0] = value;
        }

        public void WriteU16(ushort value)
        {
            if (TryReserve(2, out var target)) BinaryPrimitives.WriteUInt16LittleEndian(target, value);
        }

        public void WriteU32(uint value)
        {
            if (TryReserve(4, out var target)) BinaryPrimitives.WriteUInt32LittleEndian(target, value);
        }

        public void WriteU64(ulong value)
        {
            if (TryReserve(8, out var target)) BinaryPrimitives.WriteUInt64LittleEndian(target, value);
        }

        public void WriteI32(int value)
        {
            if (TryReserve(4, out var target)) BinaryPrimitives.WriteInt32LittleEndian(target, value);
        }

        public void WriteBool(bool value) => WriteU8(value ? (byte)1 : (byte)0);

        /// <summary>
        /// A u16 length, then the bytes. Fails when they are over <paramref name="maxLength"/>, which must be the
        /// limit the reader uses, or over 65,535.
        /// </summary>
        public void WriteBlock(ReadOnlySpan<byte> bytes, int maxLength)
        {
            if (bytes.Length > maxLength || bytes.Length > ushort.MaxValue)
            {
                Failed = true;
                return;
            }
            if (!TryReserve(2 + bytes.Length, out var target)) return;
            BinaryPrimitives.WriteUInt16LittleEndian(target, (ushort)bytes.Length);
            bytes.CopyTo(target.Slice(2));
        }

        private bool TryReserve(int count, out Span<byte> target)
        {
            if (Failed || count > _buffer.Length - _length)
            {
                Failed = true;
                target = default;
                return false;
            }
            target = _buffer.Slice(_length, count);
            _length += count;
            return true;
        }
    }
}
