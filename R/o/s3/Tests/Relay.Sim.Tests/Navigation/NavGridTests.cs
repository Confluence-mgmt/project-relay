namespace Relay.Sim.Tests
{
    public class NavGridTests
    {
        [Fact]
        public void Cells_and_positions_agree()
        {
            var ground = new bool[8 * 4];
            Array.Fill(ground, true);
            ground[9] = false;
            var grid = new NavGrid(new Vec2(-1000, -500), 8, 4, ground, 0);
            for (int cell = 0; cell < grid.CellCount; cell++)
            {
                Vec2 centre = grid.CenterOf(cell);
                Assert.Equal(new Vec2(-1000 + cell % 8 * 250 + 125, -500 + cell / 8 * 250 + 125), centre);
                foreach (int dx in new[] { -124, 0, 124 })
                    foreach (int dy in new[] { -124, 0, 124 }) Assert.Equal(cell, grid.CellAt(centre + new Vec2(dx, dy), MapSide.West));
                Assert.Equal(cell != 9, grid.IsGround(cell));
            }

            // The outer edge is inside, one millimetre further is not. That is how Crossroads.Contains counts.
            Assert.Equal(0, grid.CellAt(new Vec2(-1000, -500), MapSide.West));
            Assert.Equal(31, grid.CellAt(new Vec2(1000, 500), MapSide.West));
            Assert.Equal(-1, grid.CellAt(new Vec2(-1001, 0), MapSide.West));
            Assert.Equal(-1, grid.CellAt(new Vec2(1001, 0), MapSide.West));
            Assert.Equal(-1, grid.CellAt(new Vec2(0, 501), MapSide.West));
            Assert.Equal(-1, grid.CellAt(new Vec2(int.MinValue, int.MaxValue), MapSide.West));

            // Mirrored points are in mirrored cells for the two sides, on the lines between cells and on x = 0 as well.
            for (int x = -1000; x <= 1000; x++)
                Assert.Equal(Grids.MirrorCell(grid, grid.CellAt(new Vec2(x, 10), MapSide.West)), grid.CellAt(new Vec2(-x, 10), MapSide.East));
            Assert.Equal(2 * 8 + 4, grid.CellAt(default, MapSide.West));
            Assert.Equal(2 * 8 + 3, grid.CellAt(default, MapSide.East));
            Assert.Throws<ArgumentOutOfRangeException>(() => grid.CellAt(default, default));
            Assert.Equal(MapSide.West, MapSides.Of(Team.Blue));
            Assert.Equal(MapSide.East, MapSides.Of(Team.Red));

            // Changing the caller's array later changes nothing.
            ground[0] = false;
            Assert.True(grid.IsGround(0));
        }

        [Fact]
        public void Wrong_sizes_are_refused()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new NavGrid(default, 0, 4, new bool[0], 500));
            Assert.Throws<ArgumentException>(() => new NavGrid(default, 4, 4, new bool[15], 500));
            Assert.Throws<ArgumentOutOfRangeException>(() => new NavGrid(default, 4, 4, new bool[16], -1));
            Assert.Throws<ArgumentNullException>(() => new NavGrid(default, 4, 4, null!, 500));
        }

        [Fact]
        public void Only_cells_with_room_for_the_whole_body_can_be_stood_on()
        {
            NavGrid grid = Grids.Draw(Grids.HeroRadius,
                ".......",
                ".......",
                ".......",
                "...#...",
                ".......",
                ".......",
                ".......");
            // Two cells away is 375 mm of room, too little. Two across and two up is 530 mm, enough.
            // The edge of the grid stops the centre, not the body.
            string seen = string.Concat(Enumerable.Range(0, 49).Select(cell => grid.CanStand(cell) ? '.' : 'x'));
            Assert.Equal("......." + "..xxx.." + ".xxxxx." + ".xxxxx." + ".xxxxx." + "..xxx.." + ".......", seen);
        }

        [Fact]
        public void Room_along_a_line_matches_the_true_distance()
        {
            var random = new Random(5);
            int fits = 0, blocked = 0;
            for (int i = 0; i < 4000; i++)
            {
                int radius = new[] { 500, 350, 0, 777 }[i % 4];
                NavGrid grid = Grids.Random(random, 14, 11, radius, 5, 1);
                Vec2 Point() => grid.Origin + new Vec2(random.Next(0, 14 * 250 + 1), random.Next(0, 11 * 250 + 1));
                Vec2 a = Point(), b = i % 5 == 0 ? a : Point();
                if (i % 7 == 0) b = new Vec2(a.X, b.Y);
                double distance = Grids.DistanceToForest(grid, a, b);
                if (Math.Abs(distance - radius) < 0.001) continue; // too close for the floating point side to judge
                Assert.True(grid.FitsAlong(a, b) == distance > radius, $"{a} to {b}: {distance} for radius {radius}");
                Assert.Equal(grid.FitsAlong(a, b), grid.FitsAlong(b, a));
                if (distance > radius) fits++;
                else blocked++;
            }
            Assert.True(fits > 500 && blocked > 500, $"{fits} fit, {blocked} blocked");
        }

        [Fact]
        public void A_body_of_any_size_fits_along_every_single_step()
        {
            var random = new Random(8);
            int slanted = 0;
            for (int i = 0; i < 1500; i++)
            {
                NavGrid grid = Grids.Random(random, 16, 16, i, 3, 1);
                foreach (int cell in Grids.Standable(grid))
                {
                    for (int d = 0; d < 8; d++)
                    {
                        int next = Grids.Step(grid, cell, d);
                        if (next < 0) continue;
                        Assert.True(grid.FitsAlong(grid.CenterOf(cell), grid.CenterOf(next)), $"radius {i}, {cell} to {next}");
                        slanted += d % 2;
                    }
                }
            }
            Assert.True(slanted > 10_000, $"only {slanted} slanted steps");
        }

        [Fact]
        public void After_a_change_it_is_like_a_new_grid()
        {
            var random = new Random(45);
            int differ = 0;
            List<Vec2> way = new List<Vec2>(), wayAnew = new List<Vec2>();
            for (int i = 0; i < 80; i++)
            {
                int radius = new[] { 500, 350, 0, 777 }[i % 4], width = random.Next(10, 45), height = random.Next(10, 45);
                NavGrid grid = Grids.Random(random, width, height, radius, random.Next(0, 30), random.Next(1, 5));
                PathFinder moved = new PathFinder(grid);
                bool[] ground = Enumerable.Range(0, grid.CellCount).Select(grid.IsGround).ToArray();
                Assert.Same(grid, grid.After(ground));
                // One change after the other. A patch opens or closes, or a few squares of it turn over.
                for (int change = 0; change < 3; change++)
                {
                    int left = random.Next(width), bottom = random.Next(height), size = random.Next(1, 9), kind = random.Next(3);
                    for (int y = bottom; y < Math.Min(height, bottom + size); y++)
                        for (int x = left; x < Math.Min(width, left + size); x++)
                            ground[y * width + x] = kind == 2 ? ground[y * width + x] ^ random.Next(3) == 0 : kind == 0;
                    grid = grid.After(ground);
                }
                var anew = new NavGrid(grid.Origin, width, height, ground, radius);
                for (int cell = 0; cell < grid.CellCount; cell++)
                    Assert.True((grid.IsGround(cell), grid.CanStand(cell)) == (anew.IsGround(cell), anew.CanStand(cell)), $"grid {i}, cell {cell}");

                PathFinder finder = new PathFinder(grid), finderAnew = new PathFinder(anew);
                for (int walk = 0; walk < 12; walk++)
                {
                    Vec2 Point() => grid.Origin + new Vec2(random.Next(0, width * 250 + 1), random.Next(0, height * 250 + 1));
                    Vec2 from = Point(), to = Point();
                    MapSide side = walk % 2 == 0 ? MapSide.West : MapSide.East;
                    Assert.Equal(finderAnew.Find(side, from, to, wayAnew), finder.Find(side, from, to, way));
                    Assert.Equal(wayAnew, way);
                    Assert.Equal(finderAnew.LastWork, finder.LastWork); // it counts the points and links that were looked at
                    moved.Find(side, from, to, way);
                    if (!way.SequenceEqual(wayAnew)) differ++;
                }
            }
            Assert.True(differ > 50, $"The changes mattered to {differ} walks only.");
            Assert.Throws<ArgumentException>(() => Grids.Draw(0, "..").After(new bool[3]));
        }

        [Fact]
        public void Touching_forest_still_fits_and_outside_never_does()
        {
            NavGrid grid = Grids.Draw(Grids.HeroRadius, "..........", "..........", "..........", "..........", "##########");
            Assert.True(grid.FitsAlong(new Vec2(0, 750), new Vec2(2500, 750)));
            Assert.False(grid.FitsAlong(new Vec2(0, 750), new Vec2(2500, 749)));
            Assert.True(grid.Fits(new Vec2(2500, 1250)));
            Assert.False(grid.Fits(new Vec2(2501, 1250)));
            Assert.False(grid.FitsAlong(new Vec2(0, 1000), new Vec2(-1, 1000)));
        }
    }
}
