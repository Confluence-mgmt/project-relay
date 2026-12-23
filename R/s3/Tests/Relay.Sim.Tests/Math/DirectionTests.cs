namespace Relay.Sim.Tests
{
    public class DirectionTests
    {
        private static IEnumerable<Vec2> Vectors()
        {
            for (int x = -40; x <= 40; x++)
                for (int y = -40; y <= 40; y++)
                    if (x != 0 || y != 0) yield return new Vec2(x, y);
            for (int x = -144_000; x <= 144_000; x += 7_919)
                for (int y = -80_000; y <= 80_000; y += 6_151)
                    yield return new Vec2(x, y);
            int[] extremes = { int.MinValue, int.MinValue + 1, -(1 << 30), -1, 0, 1, (1 << 29) - 1, 1 << 29, 1 << 30, int.MaxValue };
            foreach (int x in extremes)
                foreach (int y in extremes)
                    if (x != 0 || y != 0) yield return new Vec2(x, y);
        }

        [Fact]
        public void Length_is_within_tolerance()
        {
            const long shortest = Direction.Scale - Direction.Scale / 10_000;
            const long longest = Direction.Scale + Direction.Scale / 10_000;
            foreach (Vec2 v in Vectors())
            {
                Direction d = Direction.From(v);
                long squared = (long)d.X * d.X + (long)d.Y * d.Y;
                Assert.True(squared >= shortest * shortest && squared <= longest * longest, $"{v} gave {d}");
            }
        }

        [Fact]
        public void Direction_points_along_the_vector()
        {
            foreach (Vec2 v in Vectors())
            {
                Direction d = Direction.From(v);
                double length = Math.Sqrt((double)v.X * v.X + (double)v.Y * v.Y);
                Assert.True(Math.Abs(d.X - v.X / length * Direction.Scale) < 0.51, $"{v} gave {d}");
                Assert.True(Math.Abs(d.Y - v.Y / length * Direction.Scale) < 0.51, $"{v} gave {d}");
            }
        }

        [Fact]
        public void Mirrored_moves_are_mirror_exact()
        {
            foreach (Vec2 v in Vectors())
            {
                if (v.X == int.MinValue || v.Y == int.MinValue) continue; // has no mirror image in an int
                foreach (int mm in new[] { 1, 2, 183, 184, 5_500, 15_000, 144_000 })
                {
                    Vec2 move = Direction.From(v).Offset(mm);
                    Assert.Equal(new Vec2(-move.X, move.Y), Direction.From(new Vec2(-v.X, v.Y)).Offset(mm));
                    Assert.Equal(new Vec2(move.X, -move.Y), Direction.From(new Vec2(v.X, -v.Y)).Offset(mm));
                    Assert.Equal(-move, Direction.From(-v).Offset(mm));
                    Assert.Equal(-move, (-Direction.From(v)).Offset(mm));
                    Assert.Equal(-move, Direction.From(v).Offset(-mm));
                }
            }
        }

        [Fact]
        public void Moves_round_to_the_nearest_mm_with_ties_away_from_zero()
        {
            // 3-4-5 triangle: the direction is exactly (0.6, 0.8).
            Direction d = Direction.From(new Vec2(3, 4));
            Assert.Equal(new Vec2(3000, 4000), d.Offset(5000));
            Assert.Equal(new Vec2(1, 1), d.Offset(1)); // 0.6, 0.8
            Assert.Equal(new Vec2(1, 2), d.Offset(2)); // 1.2, 1.6

            // The stored x is exactly one half here, so odd distances are real ties.
            Direction half = Direction.From(new Vec2(571, 989));
            Assert.Equal(Direction.Scale / 2, half.X);
            Assert.Equal(1, half.Offset(1).X);
            Assert.Equal(2, half.Offset(3).X);
            Assert.Equal(-1, half.Offset(-1).X);
            Assert.Equal(-2, (-half).Offset(3).X);
        }

        [Fact]
        public void Whole_number_division_rounds_to_nearest()
        {
            Assert.Equal(3, IntMath.DivRound(5, 2));
            Assert.Equal(-3, IntMath.DivRound(-5, 2));
            Assert.Equal(2, IntMath.DivRound(7, 3));
            Assert.Equal(-2, IntMath.DivRound(-7, 3));
            Assert.Equal(3, IntMath.DivRound(8, 3));
            Assert.Throws<ArgumentOutOfRangeException>(() => IntMath.DivRound(1, 0));
        }

        [Fact]
        public void A_zero_vector_has_no_direction()
        {
            Assert.Throws<ArgumentException>(() => Direction.From(default));
            Assert.False(Direction.TryFrom(default, out _));
            Assert.True(Direction.TryFrom(new Vec2(0, -7), out Direction south));
            Assert.Equal((0, -Direction.Scale), (south.X, south.Y));
        }
    }
}
