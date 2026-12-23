using Relay.Sim;

namespace Relay.Sim.Tests.World
{
    public class CrossroadsTests
    {
        [Theory]
        [InlineData(72_000, 40_000, true)]
        [InlineData(-72_000, -40_000, true)]
        [InlineData(72_001, 0, false)]
        [InlineData(-72_001, 0, false)]
        [InlineData(0, 40_001, false)]
        [InlineData(0, -40_001, false)]
        [InlineData(int.MinValue, int.MinValue, false)]
        public void The_edge_belongs_to_the_map(int x, int y, bool inside) => Assert.Equal(inside, Crossroads.Contains(new Vec2(x, y)));
    }
}
