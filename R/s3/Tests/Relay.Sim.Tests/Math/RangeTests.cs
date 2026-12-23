namespace Relay.Sim.Tests
{
    public class RangeTests
    {
        [Fact]
        public void Edge_of_range_counts()
        {
            var a = new Vec2(-1000, 500);
            Assert.True(Ranges.InRange(a, a + new Vec2(2000, 0), 2000));
            Assert.False(Ranges.InRange(a, a + new Vec2(2001, 0), 2000));
            Assert.True(Ranges.InRange(a, a + new Vec2(-1200, 1600), 2000)); // 3-4-5
            Assert.False(Ranges.InRange(a, a + new Vec2(-1200, 1601), 2000));
            Assert.True(Ranges.InRange(a, a, 0));
            Assert.False(Ranges.InRange(a, a, -1));
        }

        [Fact]
        public void Corner_to_corner_does_not_overflow()
        {
            var southWest = new Vec2(-72_000, -40_000);
            var northEast = new Vec2(72_000, 40_000);
            // The diagonal is 164,730.08 mm.
            Assert.False(Ranges.InRange(southWest, northEast, 164_730));
            Assert.True(Ranges.InRange(southWest, northEast, 164_731));
            Assert.True(Ranges.InRange(northEast, southWest, int.MaxValue));
        }
    }
}
