using Relay.Protocol;

namespace Relay.Protocol.Tests.Wire
{
    /// <summary>SPEC section 39, "Wire defaults": little-endian fixed-width fields, impossible lengths rejected.</summary>
    public class WireTests
    {
        [Fact]
        public void Known_bytes()
        {
            byte[] expected =
            {
                0xAB,                                           // u8    0xAB
                0x34, 0x12,                                     // u16   0x1234
                0x78, 0x56, 0x34, 0x12,                         // u32   0x12345678
                0xEF, 0xCD, 0xAB, 0x89, 0x67, 0x45, 0x23, 0x01, // u64   0x0123456789ABCDEF
                0xFE, 0xFF, 0xFF, 0xFF,                         // i32   -2 (two's complement)
                0x00, 0x00, 0x00, 0x80,                         // i32   int.MinValue
                0x00,                                           // bool  false
                0x01,                                           // bool  true
                0x03, 0x00, 0x0A, 0x0B, 0x0C,                   // block u16 length 3, then the bytes
                0x00, 0x00,                                     // block u16 length 0
            };

            var writer = new WireWriter(new byte[expected.Length]);
            writer.WriteU8(0xAB);
            writer.WriteU16(0x1234);
            writer.WriteU32(0x12345678);
            writer.WriteU64(0x0123456789ABCDEF);
            writer.WriteI32(-2);
            writer.WriteI32(int.MinValue);
            writer.WriteBool(false);
            writer.WriteBool(true);
            writer.WriteBlock(new byte[] { 0x0A, 0x0B, 0x0C }, 3);
            writer.WriteBlock(default, 3);

            Assert.False(writer.Failed);
            Assert.Equal(expected, writer.Written.ToArray());

            var reader = new WireReader(expected);
            Assert.Equal(0xAB, reader.ReadU8());
            Assert.Equal(0x1234, reader.ReadU16());
            Assert.Equal(0x12345678u, reader.ReadU32());
            Assert.Equal(0x0123456789ABCDEFul, reader.ReadU64());
            Assert.Equal(-2, reader.ReadI32());
            Assert.Equal(int.MinValue, reader.ReadI32());
            Assert.False(reader.ReadBool());
            Assert.True(reader.ReadBool());
            Assert.Equal(new byte[] { 0x0A, 0x0B, 0x0C }, reader.ReadBlock(3).ToArray());
            Assert.False(reader.IsComplete);
            Assert.Equal(0, reader.ReadBlock(3).Length);
            Assert.False(reader.Failed);
            Assert.True(reader.IsComplete);
        }

        private delegate void Read(ref WireReader reader);

        private static void AssertFailsAndStaysFailed(byte[] input, Read read)
        {
            var reader = new WireReader(input);
            read(ref reader);
            AssertFailed(ref reader);
        }

        private static void AssertFailed(ref WireReader reader)
        {
            Assert.True(reader.Failed);
            Assert.False(reader.IsComplete);
            Assert.Equal(0, reader.Remaining);
            Assert.Equal(0, reader.ReadU8());
            Assert.Equal(0, reader.ReadU16());
            Assert.Equal(0u, reader.ReadU32());
            Assert.Equal(0ul, reader.ReadU64());
            Assert.Equal(0, reader.ReadI32());
            Assert.False(reader.ReadBool());
            Assert.Equal(0, reader.ReadBlock(ushort.MaxValue).Length);
            Assert.True(reader.Failed);
        }

        /// <summary>Otherwise every test that counts bytes is red once in a while, also when nothing is made: see the project file.</summary>
        [Fact]
        public void Nothing_collects_beside_a_test() => Assert.Equal(System.Runtime.GCLatencyMode.Batch, System.Runtime.GCSettings.LatencyMode);

        [Fact]
        public void Bad_input_fails_quietly()
        {
            // One byte short of each field. The bytes are non-zero, so a partial read would show.
            AssertFailsAndStaysFailed(Filled(0), (ref WireReader r) => Assert.Equal(0, r.ReadU8()));
            AssertFailsAndStaysFailed(Filled(1), (ref WireReader r) => Assert.Equal(0, r.ReadU16()));
            AssertFailsAndStaysFailed(Filled(3), (ref WireReader r) => Assert.Equal(0u, r.ReadU32()));
            AssertFailsAndStaysFailed(Filled(7), (ref WireReader r) => Assert.Equal(0ul, r.ReadU64()));
            AssertFailsAndStaysFailed(Filled(3), (ref WireReader r) => Assert.Equal(0, r.ReadI32()));
            AssertFailsAndStaysFailed(Filled(0), (ref WireReader r) => Assert.False(r.ReadBool()));
            AssertFailsAndStaysFailed(Filled(1), (ref WireReader r) => Assert.Equal(0, r.ReadBlock(9).Length));

            // Bools other than 0 and 1, with good bytes after them.
            for (var value = 2; value <= 255; value++)
                AssertFailsAndStaysFailed(new byte[] { (byte)value, 1, 1, 1, 1, 1, 1, 1, 1 }, (ref WireReader r) => Assert.False(r.ReadBool()));

            // Length over its limit though the bytes are there, then within its limit though they are not.
            AssertFailsAndStaysFailed(new byte[] { 3, 0, 1, 1, 1, 1 }, (ref WireReader r) => Assert.Equal(0, r.ReadBlock(2).Length));
            AssertFailsAndStaysFailed(new byte[] { 3, 0, 1, 1 }, (ref WireReader r) => Assert.Equal(0, r.ReadBlock(3).Length));
            AssertFailsAndStaysFailed(new byte[] { 0, 0, 1 }, (ref WireReader r) => Assert.Equal(0, r.ReadBlock(-1).Length));

            // A message decoder rejects an unknown enum through the same state.
            AssertFailsAndStaysFailed(Filled(8), (ref WireReader r) => r.Fail());

            // Claiming the largest block costs no memory.
            var claim = new byte[] { 0xFF, 0xFF, 1 };
            ReadLargestClaim(claim);
            var before = GC.GetAllocatedBytesForCurrentThread();
            var failed = ReadLargestClaim(claim);
            var allocated = GC.GetAllocatedBytesForCurrentThread() - before;
            Assert.True(failed);
            Assert.Equal(0, allocated);
        }

        private static bool ReadLargestClaim(byte[] input)
        {
            var reader = new WireReader(input);
            reader.ReadBlock(int.MaxValue);
            return reader.Failed;
        }

        private static byte[] Filled(int length)
        {
            var bytes = new byte[length];
            Array.Fill(bytes, (byte)1);
            return bytes;
        }

        private delegate void Write(ref WireWriter writer);

        // Gives the writer the middle of a larger buffer and checks what a refused write leaves behind.
        private static void AssertRefused(int capacity, Write write)
        {
            var backing = new byte[capacity + 16];
            Array.Fill(backing, (byte)0xEE);
            var writer = new WireWriter(backing.AsSpan(8, capacity));
            write(ref writer);
            Assert.True(writer.Failed);
            Assert.Equal(0, writer.Written.Length);

            writer.WriteU8(1);
            writer.WriteBlock(default, 0);
            Assert.True(writer.Failed);
            Assert.Equal(0, writer.Written.Length);
            Assert.All(backing, b => Assert.Equal(0xEE, b));
        }

        [Fact]
        public void Writer_is_bounded()
        {
            AssertRefused(0, (ref WireWriter w) => w.WriteU8(1));
            AssertRefused(1, (ref WireWriter w) => w.WriteU16(1));
            AssertRefused(3, (ref WireWriter w) => w.WriteU32(1));
            AssertRefused(7, (ref WireWriter w) => w.WriteU64(1));
            AssertRefused(3, (ref WireWriter w) => w.WriteI32(1));
            AssertRefused(0, (ref WireWriter w) => w.WriteBool(true));
            AssertRefused(1, (ref WireWriter w) => w.WriteBlock(default, 0));
            AssertRefused(4, (ref WireWriter w) => w.WriteBlock(new byte[3], 3));

            // Room in the buffer, but over the block's own limit or over what a u16 length can say.
            AssertRefused(9, (ref WireWriter w) => w.WriteBlock(new byte[3], 2));
            AssertRefused(9, (ref WireWriter w) => w.WriteBlock(default, -1));
            AssertRefused(70_000, (ref WireWriter w) => w.WriteBlock(new byte[65_536], int.MaxValue));

            // Filling the buffer exactly is fine. One more byte loses the whole message, not just the tail.
            var writer = new WireWriter(new byte[5]);
            writer.WriteBlock(new byte[] { 7, 8, 9 }, 3);
            Assert.False(writer.Failed);
            Assert.Equal(new byte[] { 3, 0, 7, 8, 9 }, writer.Written.ToArray());
            writer.WriteU8(1);
            Assert.True(writer.Failed);
            Assert.Equal(0, writer.Written.Length);

            var largest = new WireWriter(new byte[65_537]);
            largest.WriteBlock(new byte[65_535], 65_535);
            Assert.False(largest.Failed);
            Assert.Equal(65_537, largest.Written.Length);
        }

        [Fact]
        public void Random_bytes_never_throw()
        {
            var random = new Random(3903);
            int failures = 0, completed = 0;
            for (var i = 0; i < 100_000; i++)
            {
                var input = new byte[random.Next(0, 65)];
                random.NextBytes(input);
                // Half the inputs use small bytes, so bools and lengths are often valid and reads go deeper.
                if (i % 2 == 0)
                    for (var b = 0; b < input.Length; b++) input[b] &= 1;

                var reader = new WireReader(input);
                while (!reader.Failed && !reader.IsComplete)
                {
                    var before = reader.Remaining;
                    switch (random.Next(7))
                    {
                        case 0: reader.ReadU8(); break;
                        case 1: reader.ReadU16(); break;
                        case 2: reader.ReadU32(); break;
                        case 3: reader.ReadU64(); break;
                        case 4: reader.ReadI32(); break;
                        case 5: reader.ReadBool(); break;
                        default:
                            var limit = random.Next(0, 300);
                            Assert.InRange(reader.ReadBlock(limit).Length, 0, Math.Min(limit, before));
                            break;
                    }
                    Assert.InRange(reader.Remaining, 0, before - 1);
                }
                if (reader.Failed) { failures++; AssertFailed(ref reader); }
                else completed++;
            }
            // Both outcomes must be well covered, or this test proves little.
            Assert.True(failures > 10_000 && completed > 10_000, $"failed {failures}, completed {completed}");
        }
    }
}
