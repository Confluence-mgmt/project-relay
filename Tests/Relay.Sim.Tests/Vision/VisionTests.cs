namespace Relay.Sim.Tests
{
    public class VisionTests
    {
        private static readonly MapRect Wall = Rect(4_000, -1_000, 6_000, 1_000);
        private static readonly MapRect Patch = Rect(-3_000, -1_500, 3_000, 1_500);
        private static readonly SightMap Open = Map();

        private static MapRect Rect(int west, int south, int east, int north) => new MapRect(new Vec2(west, south), new Vec2(east, north));
        private static SightMap Map(MapRect[]? walls = null, MapRect[]? brush = null) =>
            new SightMap(walls ?? Array.Empty<MapRect>(), brush ?? Array.Empty<MapRect>());
        private static Viewer Hero(int x, int y) => new Viewer(new Vec2(x, y), Vision.HeroRadiusMm);
        private static Vec2 At(int x, int y) => new Vec2(x, y);

        [Fact]
        public void Radius_and_walls()
        {
            Assert.Equal((12_000, 7_000, 14_000), (Vision.HeroRadiusMm, Vision.MinionRadiusMm, Vision.StructureRadiusMm));
            foreach (int radius in new[] { Vision.HeroRadiusMm, Vision.MinionRadiusMm, Vision.StructureRadiusMm })
            {
                var viewer = new Viewer(At(100, -200), radius);
                Assert.True(Open.CanSee(viewer, At(100, -200), false));
                Assert.True(Open.CanSee(viewer, At(100 + radius, -200), false));
                Assert.False(Open.CanSee(viewer, At(101 + radius, -200), false));
                Assert.False(Open.CanSee(viewer, At(100 + radius, -199), false));
            }

            SightMap map = Map(walls: new[] { Rect(50_000, 0, 51_000, 1_000), Wall });
            Assert.False(map.CanSee(Hero(0, 0), At(10_000, 0), false));      // straight through
            Assert.False(map.CanSee(Hero(0, 0), At(10_000, 1_500), false));  // in one side, out of the top
            Assert.False(map.CanSee(Hero(0, 0), At(5_000, 0), false));       // a target inside the wall
            Assert.True(map.CanSee(Hero(0, 0), At(3_999, 0), false));        // in front of it
            Assert.True(map.CanSee(Hero(7_000, 0), At(10_000, 0), false));   // wall behind the viewer
            Assert.True(map.CanSee(Hero(0, 0), At(10_000, 3_000), false));   // beside it, bounds overlap
            Assert.True(map.CanSee(Hero(0, 2_000), At(10_000, 2_000), false));
        }

        [Fact]
        public void Brush_hides_except_close()
        {
            SightMap map = Map(brush: new[] { Patch, Rect(6_000, -1_500, 9_000, 1_500) });
            Assert.False(map.CanSee(Hero(0, 5_000), At(0, 0), false));
            Assert.True(map.CanSee(Hero(0, 0), At(0, 5_000), false));        // looking out is free
            Assert.True(map.CanSee(Hero(-3_000, 0), At(3_000, 0), false));   // same patch, both on its edge
            Assert.False(map.CanSee(Hero(7_000, 0), At(0, 0), false));       // another patch is still outside
            Assert.True(map.CanSee(Hero(0, 9_000), At(0, 1_501), false));    // 1 mm out of the brush
            Assert.False(map.CanSee(Hero(0, 9_000), At(0, 1_500), false));   // the edge is brush
            Assert.False(map.CanSee(Hero(9_000, 9_000), At(3_000, 1_500), false)); // and so is the corner

            Assert.True(map.CanSee(Hero(0, 3_500), At(0, 1_500), false));    // exactly 2 m
            Assert.False(map.CanSee(Hero(0, 3_501), At(0, 1_500), false));
            Assert.False(map.CanSee(new Viewer(At(0, 3_000), 1_000), At(0, 1_500), false)); // close, beyond its own radius

            // Brush rules never look through a wall: not close up, not inside one patch.
            SightMap split = Map(new[] { Rect(-100, -2_000, 100, 2_000) }, new[] { Patch });
            Assert.False(split.CanSee(Hero(-500, 0), At(500, 0), false));

            // Where patches overlap, sharing one of them is enough.
            SightMap overlap = Map(brush: new[] { Patch, Rect(2_000, -1_500, 9_000, 1_500) });
            Assert.True(overlap.CanSee(Hero(8_000, 0), At(2_500, 0), false));
            Assert.False(overlap.CanSee(Hero(8_000, 0), At(1_000, 0), false));
        }

        [Fact]
        public void Attack_reveals()
        {
            SightMap map = Map(new[] { Rect(-1_000, -4_000, 1_000, -3_000) }, new[] { Patch });
            Vec2 attacker = At(0, 0);
            Assert.False(Vision.IsRevealed(0, 0)); // the starting value

            int until = map.RevealEnd(attacker, 100, 0);
            Assert.Equal(145, until);
            for (int tick = 100; tick < 150; tick++)
                Assert.Equal(tick <= 144, map.CanSee(Hero(0, 12_000), attacker, Vision.IsRevealed(until, tick)));

            Assert.False(map.CanSee(Hero(0, 12_001), attacker, true)); // only those who have the range
            Assert.False(map.CanSee(Hero(0, -8_000), attacker, true)); // a wall still blocks it

            Assert.Equal(165, map.RevealEnd(attacker, 120, until));       // attacking again restarts it
            Assert.Equal(145, map.RevealEnd(At(0, 5_000), 120, until));   // from open ground nothing changes
            Assert.Equal(0, map.RevealEnd(At(0, 5_000), 120, 0));
        }

        /// <summary>One shot, and brush is no cover any more before he has been outside for 1.5 seconds.</summary>
        [Fact]
        public void Whoever_has_shown_himself_does_not_hide_again_by_staying()
        {
            SightMap map = Map(Array.Empty<MapRect>(), new[] { Patch });
            Vec2 inside = At(0, 0), outside = At(0, 5_000);
            int end = map.RevealEnd(inside, 100, 0);
            for (int tick = 100; tick < 1_000; tick++)
            {
                end = map.Linger(inside, tick, end);
                Assert.True(map.CanSee(Hero(0, 12_000), inside, Vision.IsRevealed(end, tick)));
            }
            Assert.Equal(999 + 45, end);

            // Out for a moment and in again: it goes on. Out until it is over: he is hidden like anyone who has done nothing.
            Assert.Equal(1_044, map.Linger(outside, 1_020, end));
            Assert.Equal(1_043 + 45, map.Linger(inside, 1_043, end));
            Assert.Equal(1_044, map.Linger(inside, 1_044, end));
            Assert.False(Vision.IsRevealed(1_044, 1_044));
            Assert.Equal(0, map.Linger(inside, 50, 0)); // brush itself shows nobody
        }

        [Fact]
        public void Team_union()
        {
            SightMap map = Map(new[] { Wall }, new[] { Patch });
            Viewer blocked = Hero(12_000, 0), outside = Hero(0, 8_000), close = Hero(0, 1_900), far = Hero(60_000, 0);
            Vec2 target = At(0, 0);
            Assert.False(map.TeamSees(default, target, true));
            Assert.False(map.TeamSees(new[] { blocked, outside, far }, target, false));
            Assert.True(map.TeamSees(new[] { blocked, outside, far }, target, true));

            var random = new Random(4);
            int seen = 0;
            for (int n = 0; n < 2_000; n++)
            {
                Viewer[] team = { blocked, outside, close, far, new Viewer(At(random.Next(-9_000, 9_000), random.Next(-9_000, 9_000)), Vision.MinionRadiusMm) };
                Vec2 point = At(random.Next(-15_000, 15_000), random.Next(-15_000, 15_000));
                bool any = team.Any(v => map.CanSee(v, point, false));
                for (int turn = 0; turn < 5; turn++)
                {
                    random.Shuffle(team);
                    Assert.Equal(any, map.TeamSees(team, point, false));
                }
                if (any) seen++;
            }
            Assert.InRange(seen, 200, 1_800);
        }

        [Fact]
        public void Mirror_is_fair()
        {
            var random = new Random(5);
            int seen = 0, viewerOnEdge = 0, targetOnEdge = 0, onCorner = 0, grazing = 0;
            for (int n = 0; n < 10_000; n++)
            {
                // Half the cases sit on a coarse grid, so that edges, corners and exact ranges come up all the time.
                int step = n % 2 == 0 ? 1_000 : 1;
                Vec2 Point(int reach) => At(random.Next(-reach / step, reach / step + 1) * step, random.Next(-reach / step, reach / step + 1) * step);
                MapRect[] Rects() => Enumerable.Range(0, 2).Select(_ =>
                {
                    Vec2 corner = Point(8_000);
                    return new MapRect(corner, corner + At(random.Next(1, 4_000 / step + 1) * step, random.Next(1, 4_000 / step + 1) * step));
                }).ToArray();

                MapRect[] walls = Rects(), brush = Rects();
                Viewer[] team = { new Viewer(Point(9_000), 7_000), new Viewer(Point(9_000), 12_000) };
                Vec2 target = Point(9_000);
                bool revealed = random.Next(4) == 0;
                SightMap map = Map(walls, brush);

                bool answer = map.TeamSees(team, target, revealed);
                Assert.Equal(answer, Map(walls.Select(EastWest).ToArray(), brush.Select(EastWest).ToArray())
                    .TeamSees(team.Select(v => new Viewer(EastWest(v.Position), v.RadiusMm)).ToArray(), EastWest(target), revealed));
                Assert.Equal(answer, Map(walls.Select(NorthSouth).ToArray(), brush.Select(NorthSouth).ToArray())
                    .TeamSees(team.Select(v => new Viewer(NorthSouth(v.Position), v.RadiusMm)).ToArray(), NorthSouth(target), revealed));

                // A sight line has no direction: with the same radius and no brush, seeing is mutual.
                SightMap bare = Map(walls);
                Assert.Equal(bare.CanSee(team[1], target, false), bare.CanSee(new Viewer(target, 12_000), team[1].Position, false));

                if (answer) seen++;
                foreach (MapRect rect in walls.Concat(brush))
                {
                    if (team.Any(v => OnEdge(rect, v.Position))) viewerOnEdge++;
                    if (OnEdge(rect, target)) targetOnEdge++;
                    if (OnCorner(rect, target) || team.Any(v => OnCorner(rect, v.Position))) onCorner++;
                }
                if (walls.Any(w => team.Any(v => Touches(v.Position, target, w, false) && !Touches(v.Position, target, w, true)))) grazing++;
            }
            Assert.InRange(seen, 1_000, 9_000);
            Assert.True(Math.Min(Math.Min(viewerOnEdge, targetOnEdge), Math.Min(onCorner, grazing)) > 100,
                $"{viewerOnEdge} {targetOnEdge} {onCorner} {grazing}");
        }

        [Fact]
        public void Corner_touch_rule()
        {
            // One rule: a rectangle owns its edges and corners, so a sight line that only touches a wall is blocked.
            SightMap map = Map(walls: new[] { Wall });
            Assert.False(map.CanSee(Hero(3_000, 0), At(5_000, 2_000), false));      // passes exactly over the corner (4000, 1000)
            Assert.True(map.CanSee(Hero(3_000, 1), At(5_000, 2_001), false));       // 1 mm further out
            Assert.False(map.CanSee(Hero(0, 1_000), At(10_000, 1_000), false));     // runs along the edge
            Assert.True(map.CanSee(Hero(0, 1_001), At(10_000, 1_001), false));
            Assert.False(map.CanSee(Hero(0, 0), At(4_000, 1_000), false));          // ends on the corner
            Assert.False(map.CanSee(Hero(4_000, 0), At(0, 0), false));              // starts on the edge
            // So two walls that share an edge or a corner leave no gap to look through.
            Assert.False(Map(walls: new[] { Rect(0, 0, 1_000, 1_000), Rect(0, -1_000, 1_000, 0) }).CanSee(Hero(-1_000, 0), At(2_000, 0), false));
            Assert.False(Map(walls: new[] { Rect(0, 0, 1_000, 1_000), Rect(-1_000, -1_000, 0, 0) }).CanSee(Hero(-1_000, 1_000), At(1_000, -1_000), false));

            // The same rule as a second method that clips the line with exact fractions.
            var random = new Random(6);
            int blocked = 0;
            for (int n = 0; n < 20_000; n++)
            {
                int reach = n % 2 == 0 ? 6 : 6_000;
                Vec2 Point() => At(random.Next(-reach, reach + 1), random.Next(-reach, reach + 1));
                Vec2 from = Point(), to = Point(), a = Point(), b = Point();
                MapRect wall = Rect(Math.Min(a.X, b.X), Math.Min(a.Y, b.Y), Math.Max(a.X, b.X), Math.Max(a.Y, b.Y));
                bool expected = Touches(from, to, wall, false);
                Assert.Equal(!expected, Map(walls: new[] { wall }).CanSee(new Viewer(from, 20_000), to, false));
                if (expected) blocked++;
            }
            Assert.InRange(blocked, 2_000, 18_000);
        }

        [Fact]
        public void A_map_cannot_be_built_wrong_or_changed_later()
        {
            Assert.Throws<ArgumentException>(() => Rect(1, 0, 0, 1));
            Assert.Throws<ArgumentException>(() => Rect(0, 1, 1, 0));
            var walls = new[] { Wall };
            SightMap map = Map(walls);
            walls[0] = default;
            Assert.False(map.CanSee(Hero(0, 0), At(10_000, 0), false));
        }

        private static Vec2 EastWest(Vec2 p) => At(-p.X, p.Y);
        private static Vec2 NorthSouth(Vec2 p) => At(p.X, -p.Y);
        private static MapRect EastWest(MapRect r) => Rect(-r.NorthEast.X, r.SouthWest.Y, -r.SouthWest.X, r.NorthEast.Y);
        private static MapRect NorthSouth(MapRect r) => Rect(r.SouthWest.X, -r.NorthEast.Y, r.NorthEast.X, -r.SouthWest.Y);

        private static bool OnCorner(MapRect r, Vec2 p) =>
            (p.X == r.SouthWest.X || p.X == r.NorthEast.X) && (p.Y == r.SouthWest.Y || p.Y == r.NorthEast.Y);

        private static bool OnEdge(MapRect r, Vec2 p) => r.Contains(p)
            && (p.X == r.SouthWest.X || p.X == r.NorthEast.X || p.Y == r.SouthWest.Y || p.Y == r.NorthEast.Y);

        /// <summary>Clips the segment against each side. Strict asks for a crossing of the inside, not only a touch.</summary>
        private static bool Touches(Vec2 from, Vec2 to, MapRect r, bool strict)
        {
            (long N, long D) enter = (0, 1), leave = (1, 1);
            foreach (var (p, d, low, high) in new[]
            {
                ((long)from.X, (long)to.X - from.X, (long)r.SouthWest.X, (long)r.NorthEast.X),
                (from.Y, (long)to.Y - from.Y, r.SouthWest.Y, r.NorthEast.Y),
            })
            {
                if (d == 0)
                {
                    if (strict ? p <= low || p >= high : p < low || p > high) return false;
                    continue;
                }
                (long N, long D) first = d > 0 ? (low - p, d) : (p - high, -d);
                (long N, long D) last = d > 0 ? (high - p, d) : (p - low, -d);
                if (first.N * enter.D > enter.N * first.D) enter = first;
                if (last.N * leave.D < leave.N * last.D) leave = last;
            }
            long gap = leave.N * enter.D - enter.N * leave.D;
            return strict ? gap > 0 : gap >= 0;
        }
    }
}
