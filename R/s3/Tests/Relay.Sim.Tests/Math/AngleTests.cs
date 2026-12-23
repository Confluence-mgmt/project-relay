namespace Relay.Sim.Tests
{
    public class AngleTests
    {
        private static Vec2 Polar(double degrees, double mm) => new Vec2(
            (int)Math.Round(mm * Math.Cos(degrees * Math.PI / 180)),
            (int)Math.Round(mm * Math.Sin(degrees * Math.PI / 180)));

        // 200 mm is far closer than two heroes can stand (their radii alone are 1000). 164,000 is corner to corner.
        private static readonly int[] Distances = { 200, 777, 1_000, 1_100, 2_000, 6_500, 15_001, 90_000, 164_000 };

        [Fact]
        public void Sixty_in_sixty_one_out()
        {
            for (int facing = 0; facing < 360; facing++)
            {
                Direction d = Direction.From(Polar(facing, 1_000_000));
                foreach (int mm in Distances)
                    foreach (int side in new[] { -1, 1 })
                    {
                        Assert.True(Angles.WithinHalfAngle(d, Polar(facing + side * 60, mm), 60), $"60 at {facing}, {mm} mm, side {side}");
                        Assert.False(Angles.WithinHalfAngle(d, Polar(facing + side * 61, mm), 60), $"61 at {facing}, {mm} mm, side {side}");
                    }
            }
        }

        [Fact]
        public void Every_whole_half_angle_includes_its_edge_and_not_the_next_degree()
        {
            for (int half = 1; half < 180; half++)
                for (int facing = 0; facing < 360; facing += 37)
                {
                    Direction d = Direction.From(Polar(facing, 1_000_000));
                    foreach (int mm in Distances)
                        for (int angle = 0; angle <= 180; angle++)
                        {
                            if (Math.Abs(angle - half) > 1 && angle % 30 != 0) continue;
                            bool left = Angles.WithinHalfAngle(d, Polar(facing + angle, mm), half);
                            bool right = Angles.WithinHalfAngle(d, Polar(facing - angle, mm), half);
                            if (left != (angle <= half) || right != (angle <= half))
                                Assert.Fail($"angle {angle}, half {half}, facing {facing}, {mm} mm");
                        }
                }
        }

        [Fact]
        public void Sine_table_is_right()
        {
            for (int degrees = 0; degrees <= 180; degrees++)
            {
                Assert.True(Math.Abs(Angles.Sin(degrees) - Math.Sin(degrees * Math.PI / 180) * Direction.Scale) <= 0.5001);
                Assert.True(Math.Abs(Angles.Cos(degrees) - Math.Cos(degrees * Math.PI / 180) * Direction.Scale) <= 0.5001);
            }
        }

        [Fact]
        public void Odd_inputs_have_a_defined_answer()
        {
            Direction east = Direction.From(new Vec2(1, 0));
            Assert.True(Angles.WithinHalfAngle(east, default, 60)); // same spot counts as in front
            Assert.True(Angles.WithinHalfAngle(east, new Vec2(-1000, 0), 180));
            Assert.False(Angles.WithinHalfAngle(east, new Vec2(-10, 0), 1));
            Assert.Throws<ArgumentException>(() => Angles.WithinHalfAngle(default, new Vec2(1, 0), 60));
            Assert.Throws<ArgumentOutOfRangeException>(() => Angles.WithinHalfAngle(east, new Vec2(1, 0), 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => Angles.WithinHalfAngle(east, new Vec2(1, 0), 181));
        }
    }
}
