using System.Numerics;

namespace Relay.Sim.Tests
{
    public class Vec2Tests
    {
        // The map is 144 m by 80 m, so no two points on it are further apart than this.
        private const long MapDiagonalMm = 164_730;

        [Fact]
        public void Square_root_is_exact_floor()
        {
            Assert.Equal(0, IntMath.Sqrt(0));
            for (long root = 1; root <= MapDiagonalMm; root++)
            {
                long square = root * root;
                if (IntMath.Sqrt(square - 1) != root - 1 || IntMath.Sqrt(square) != root || IntMath.Sqrt(square + 1) != root)
                    Assert.Fail($"wrong square root next to {root} squared");
            }
        }

        [Fact]
        public void Square_root_holds_up_to_the_largest_long()
        {
            foreach (long value in new[] { long.MaxValue, long.MaxValue - 1, 1L << 62, (1L << 62) - 1, 3_037_000_499L * 3_037_000_499L })
            {
                BigInteger root = IntMath.Sqrt(value);
                Assert.True(root * root <= value && (root + 1) * (root + 1) > value, value.ToString());
            }
            Assert.Throws<ArgumentOutOfRangeException>(() => IntMath.Sqrt(-1));
        }

        [Fact]
        public void Add_subtract_dot_and_length()
        {
            var a = new Vec2(3000, -4000);
            var b = new Vec2(-500, 250);
            Assert.Equal(new Vec2(2500, -3750), a + b);
            Assert.Equal(new Vec2(3500, -4250), a - b);
            Assert.Equal(new Vec2(-3000, 4000), -a);
            Assert.Equal(-2_500_000L, Vec2.Dot(a, b));
            Assert.Equal(25_000_000L, a.LengthSquared);
            Assert.Equal(5000L, a.Length);
            Assert.True(a != b && a == new Vec2(3000, -4000));
        }

        [Fact]
        public void Squared_length_of_the_whole_map_does_not_overflow()
        {
            var across = new Vec2(72_000, 40_000) - new Vec2(-72_000, -40_000);
            Assert.Equal(27_136_000_000L, across.LengthSquared);
            Assert.Equal(27_136_000_000L, Vec2.Dot(across, across));
        }
    }
}
