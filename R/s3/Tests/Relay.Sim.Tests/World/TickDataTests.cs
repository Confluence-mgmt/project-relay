using Relay.Sim;

namespace Relay.Sim.Tests.World
{
    public class TickDataTests
    {
        [Fact]
        public void Start_positions_do_not_follow_the_heroes()
        {
            var world = TestWorlds.New();
            var tick = new TickData(world, OpenTerrain.Instance);
            world.Heroes[2].Position = default;
            Assert.Equal(new Vec2(-68_000, -2_000), tick.StartPositions[2]);
            Assert.Equal(6, tick.StartPositions.Length);
        }

        [Fact]
        public void Who_teleports_was_there_all_along()
        {
            // 2 m on one tick is still a move, 1 mm more is not. The distance counts, not the axis.
            foreach (var (x, y, crossed) in new[] { (2_000, 0, true), (2_001, 0, false), (-1_200, 1_600, true), (-1_201, 1_600, false) })
            {
                var world = TestWorlds.New();
                var hero = world.Heroes[4];
                hero.Position = new Vec2(100, 200);
                var tick = new TickData(world, OpenTerrain.Instance);
                hero.Position += new Vec2(x, y);
                Assert.Equal(crossed ? new Vec2(100, 200) : hero.Position, tick.SweptFrom(hero));
            }
        }

        [Fact]
        public void A_plain_hit_is_unbuffed_and_lands_first()
        {
            var hit = new PendingHit(8, 1, 4, 100);
            Assert.Equal((10_000, 0), (hit.AttackerBp, hit.ExecuteBelowBp));
            Assert.Equal((default(Vec2), default(ImpactTime)), (hit.ToSource, hit.Time));
            Assert.Null(hit.Status);
            Assert.Null(hit.Push);
        }

        [Fact]
        public void Open_terrain_ends_at_the_edge_of_the_map()
        {
            var open = OpenTerrain.Instance;
            var from = new Vec2(70_000, 0);

            // Nothing in the way, the edge itself included.
            Assert.Equal(new Vec2(72_000, 40_000), open.StopOf(from, new Vec2(72_000, 40_000), 500));
            Assert.False(open.StopsShot(from, new Vec2(72_000, 0), out _));

            // It stops on its own line, does not slide along the edge, and does the same on both sides of the map.
            var stop = open.StopOf(from, new Vec2(74_000, 1_000), 500);
            Assert.Equal(new Vec2(72_000, 500), stop);
            Assert.Equal(new Vec2(-72_000, 500), open.StopOf(-from, new Vec2(-74_000, 1_000), 500));
            Assert.True(open.StopsShot(from, new Vec2(74_000, 0), out var time));
            Assert.InRange(time.Numerator, ImpactTime.Denominator / 2, ImpactTime.Denominator / 2 + 20);

            // Someone who stands on the edge and pushes outward stays.
            Assert.Equal(new Vec2(72_000, 5), open.StopOf(new Vec2(72_000, 5), new Vec2(72_600, 5), 500));
        }
    }
}
