using Relay.Sim;

namespace Relay.Sim.Tests.Determinism
{
    /// <summary>SPEC sections 23 and 34: a checksum of state that is the same on every machine and every run.</summary>
    public class StateHasherTests
    {
        private static ulong Hash(Action<StateHasher> write)
        {
            var hasher = new StateHasher();
            write(hasher);
            return hasher.Checksum;
        }

        // Published 64-bit FNV-1a vectors: https://github.com/lcn2/fnv/blob/master/test_fnv.c
        // Values go in lowest byte first, so the int 0x626f6f66 is the text "foob".
        [Fact]
        public void Known_values()
        {
            Assert.Equal(0xcbf29ce484222325UL, Hash(_ => { }));                                              // ""
            Assert.Equal(0xaf63bd4c8601b7dfUL, Hash(h => h.Add(false)));                                     // "\0"
            Assert.Equal(0xdd120e790c2512afUL, Hash(h => h.Add(0x626f6f66)));                                // "foob"
            Assert.Equal(0xdd120e790c2512afUL, Hash(h => h.AddLength(0x626f6f66)));                          // "foob"
            Assert.Equal(0xcac146afa2febf5dUL, Hash(h => { h.Add(0x626f6f66); h.Add(false); }));             // "foob\0"
            Assert.Equal(0x0a83c86fee952abcUL, Hash(h => h.Add(0x6563616664656566L)));                       // "feedface"
            Assert.Equal(0x0a83c86fee952abcUL, Hash(h => h.Add(0x6563616664656566UL)));                      // "feedface"
            Assert.Equal(0x7318523267779d74UL, Hash(h => { h.Add(0x6563616664656566L); h.Add(false); }));    // "feedface\0"

            // Not in the published list. From a separate Python version that matches the list.
            Assert.Equal(0xaf63bc4c8601b62cUL, Hash(h => h.Add(true)));
            Assert.Equal(0x994f76653e2a3951UL, Hash(h => h.Add(-1)));
            Assert.Equal(0xad2aca7747985764UL, Hash(h => h.Add(1)));
            Assert.Equal(0x89cd31291d2aefa4UL, Hash(h => h.Add(1L)));
        }

        [Fact]
        public void Order_changes_the_result()
        {
            Assert.NotEqual(Hash(h => { h.Add(1); h.Add(2); }), Hash(h => { h.Add(2); h.Add(1); }));
            Assert.NotEqual(Hash(h => { h.Add(true); h.Add(false); }), Hash(h => { h.Add(false); h.Add(true); }));
        }

        [Fact]
        public void Lengths_keep_neighbouring_lists_apart()
        {
            // [1, 2] then [3] must differ from [1] then [2, 3].
            var first = Hash(h => { h.AddLength(2); h.Add(1); h.Add(2); h.AddLength(1); h.Add(3); });
            var second = Hash(h => { h.AddLength(1); h.Add(1); h.AddLength(2); h.Add(2); h.Add(3); });
            Assert.NotEqual(first, second);
            Assert.Throws<ArgumentOutOfRangeException>(() => new StateHasher().AddLength(-1));
        }

        [Fact]
        public void Reading_the_checksum_does_not_change_it()
        {
            var hasher = new StateHasher();
            hasher.Add(1);
            Assert.Equal(hasher.Checksum, hasher.Checksum);
            hasher.Add(2);
            Assert.Equal(Hash(h => { h.Add(1); h.Add(2); }), hasher.Checksum);
        }

        /// <summary>
        /// The expected number was worked out in another process, by a separate Python version. This test process must
        /// reach it too. .NET picks a new key for string hash codes in every process, so if a stream name or a
        /// value went through GetHashCode, or anything else set per run, this could not match.
        /// </summary>
        [Fact]
        public void Same_result_in_a_new_process()
        {
            var stream = new RandomStream(12345, "waves");
            for (var i = 0; i < 3; i++) stream.NextUInt32();

            var hasher = new StateHasher();
            hasher.AddLength(3);
            hasher.Add(-1200);
            hasher.Add(-9000000000L);
            hasher.Add(true);
            stream.WriteTo(hasher);

            Assert.Equal(0xeb223608e0aa3b4cUL, hasher.Checksum);
        }
    }
}
