using Relay.Sim;

namespace Relay.Sim.Tests.Determinism
{
    /// <summary>SPEC sections 05 and 23: one seeded, repeatable random stream per system.</summary>
    public class RandomStreamTests
    {
        // The state of the PCG reference demo after pcg32_srandom(42, 54).
        private static RandomStream ReferenceDemo() =>
            RandomStream.Restore(new RandomStreamState(0x185706b82c2e03f8UL, 109UL));

        // Published output of PCG32 (XSH-RR 64/32), round 1:
        // https://github.com/imneme/pcg-c/blob/master/test-high/expected/check-pcg32.out
        [Fact]
        public void Matches_the_published_pcg32_output()
        {
            var stream = ReferenceDemo();
            uint[] expected = { 0xa15c02b7, 0x7b47f409, 0xba1d3330, 0x83d2f293, 0xbfa4784b, 0xcbed606e };
            Assert.Equal(expected, Enumerable.Range(0, 6).Select(_ => stream.NextUInt32()));

            var coins = string.Concat(Enumerable.Range(0, 65).Select(_ => stream.Next(2) == 1 ? 'H' : 'T'));
            Assert.Equal("HHTTTHTHHHTHTTTHHHHHTTTHHHTHTHTHTTHTTTHHHHHHTTTTHHTTTTTHTTTTTTTHT", coins);

            var rolls = string.Join(" ", Enumerable.Range(0, 33).Select(_ => stream.Next(6) + 1));
            Assert.Equal("3 4 1 1 2 2 3 2 4 3 2 4 3 3 5 2 3 1 3 1 5 1 4 1 5 6 4 6 6 2 6 3 3", rolls);
        }

        // Expected values come from a separate Python version of the same algorithms, itself checked against the
        // published PCG32, SplitMix64 and FNV-1a values. Changing one of these numbers breaks every saved replay.
        [Theory]
        [InlineData(0UL, "waves", new uint[] { 0x2acb5c85, 0x04692490, 0x2987f07a, 0xc078f44c }, new[] { 37, 92, 88, 98, 1, 95 })]
        [InlineData(12345UL, "waves", new uint[] { 0x8db3585f, 0x839d3007, 0xfa40ca4d, 0xb32de95a }, new[] { 75, 27, 7, 17, 83, 80 })]
        [InlineData(12345UL, "jungle", new uint[] { 0x3ce2b5c2, 0x2ab96ae2, 0x9ad1c017, 0x62a9382f }, new[] { 35, 92, 79, 19, 26, 45 })]
        [InlineData(ulong.MaxValue, "waves", new uint[] { 0xf16fc551, 0x1c07c3e6, 0xf0eafafe, 0x252b2c45 }, new[] { 43, 2, 38, 34, 54, 54 })]
        public void Known_values(ulong seed, string name, uint[] raw, int[] below100)
        {
            var stream = new RandomStream(seed, name);
            Assert.Equal(raw, raw.Select(_ => stream.NextUInt32()));
            Assert.Equal(below100, below100.Select(_ => stream.Next(100)));
        }

        [Fact]
        public void Streams_are_independent()
        {
            var alone = new RandomStream(7, "waves");
            var expected = Enumerable.Range(0, 100).Select(_ => alone.NextUInt32()).ToArray();

            var waves = new RandomStream(7, "waves");
            var jungle = new RandomStream(7, "jungle");
            var actual = new uint[100];
            for (var i = 0; i < actual.Length; i++)
            {
                for (var j = 0; j < i % 5; j++) jungle.Next(1000);
                actual[i] = waves.NextUInt32();
            }
            Assert.Equal(expected, actual);
        }

        [Fact]
        public void Bound_is_unbiased_and_checked()
        {
            // 2^32 is 2 and 2/3 times this bound. A plain remainder would land in the lower two thirds
            // 3 times in 4 (22,500 of 30,000). An even spread lands there 2 times in 3 (20,000, deviation 82).
            const int bound = 3 << 29;
            var stream = new RandomStream(99, "bias");
            var low = 0;
            for (var i = 0; i < 30000; i++)
            {
                var value = stream.Next(bound);
                Assert.InRange(value, 0, bound - 1);
                if (value < 1 << 30) low++;
            }
            Assert.InRange(low, 19500, 20500);

            Assert.Equal(0, stream.Next(1));
            Assert.InRange(stream.Next(int.MaxValue), 0, int.MaxValue - 1);

            var before = stream.State;
            foreach (var bad in new[] { 0, -1, int.MinValue })
                Assert.Throws<ArgumentOutOfRangeException>(() => stream.Next(bad));
            Assert.Equal(before, stream.State);
        }

        [Fact]
        public void State_can_be_saved_restored_and_cloned()
        {
            var stream = new RandomStream(7, "waves");
            stream.NextUInt32();
            var saved = stream.State;
            var clone = stream.Clone();
            var expected = Enumerable.Range(0, 10).Select(_ => stream.NextUInt32()).ToArray();

            Assert.Equal(saved, clone.State);
            Assert.Equal(expected, Enumerable.Range(0, 10).Select(_ => clone.NextUInt32()));
            var restored = RandomStream.Restore(saved);
            Assert.Equal(expected, Enumerable.Range(0, 10).Select(_ => restored.NextUInt32()));
        }

        [Fact]
        public void Every_draw_changes_the_checksum()
        {
            var stream = new RandomStream(7, "waves");
            var before = Checksum(stream);
            Assert.Equal(before, Checksum(stream.Clone()));
            stream.NextUInt32();
            Assert.NotEqual(before, Checksum(stream));

            static ulong Checksum(RandomStream s)
            {
                var hasher = new StateHasher();
                s.WriteTo(hasher);
                return hasher.Checksum;
            }
        }

        [Fact]
        public void Rejects_a_missing_name_and_an_invalid_state()
        {
            Assert.Throws<ArgumentException>(() => new RandomStream(1, ""));
            Assert.Throws<ArgumentException>(() => new RandomStream(1, null!));
            Assert.Throws<ArgumentException>(() => RandomStream.Restore(default));
        }
    }
}
