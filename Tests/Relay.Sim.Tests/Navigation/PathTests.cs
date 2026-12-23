using System.Diagnostics;
using Xunit.Abstractions;

namespace Relay.Sim.Tests
{
    public class PathTests
    {
        private readonly ITestOutputHelper _output;

        public PathTests(ITestOutputHelper output) => _output = output;

        /// <summary>Loose noise for a point-sized body, or bigger blocks for a hero.</summary>
        private static NavGrid RandomGrid(Random random, int i) => i % 2 == 0
            ? Grids.Random(random, random.Next(1, 30), random.Next(1, 30), 0, random.Next(0, 45), 1)
            : Grids.Random(random, random.Next(20, 50), random.Next(20, 50), Grids.HeroRadius, random.Next(0, 30), 4);

        [Fact]
        public void Shortest_and_never_cuts_corners()
        {
            var random = new Random(1);
            int routes = 0, none = 0;
            for (int i = 0; i < 1000; i++)
            {
                NavGrid grid = RandomGrid(random, i);
                int[] free = Grids.Standable(grid);
                if (free.Length == 0) continue;
                var finder = new PathFinder(grid);
                var route = new List<int>();
                for (int n = 0; n < 4; n++)
                {
                    int from = free[random.Next(free.Length)], to = free[random.Next(free.Length)];
                    int best = Grids.Dijkstra(grid, to)[from];
                    Assert.Equal(best != int.MaxValue, finder.TryFindCells(MapSide.West, from, to, route));
                    if (best == int.MaxValue)
                    {
                        Assert.Empty(route);
                        none++;
                        continue;
                    }
                    Assert.Equal(from, route[0]);
                    Assert.Equal(to, route[^1]);
                    Assert.Equal(best, CostOf(grid, route)); // also fails on a cut corner
                    routes++;
                }
            }
            Assert.True(routes > 2000 && none > 100, $"{routes} routes, {none} without one");
        }

        private static int CostOf(NavGrid grid, List<int> route)
        {
            int cost = 0;
            for (int i = 1; i < route.Count; i++)
            {
                int direction = Enumerable.Range(0, 8).Single(d => Grids.Step(grid, route[i - 1], d) == route[i]);
                cost += Grids.StepCost(direction);
            }
            return cost;
        }

        [Fact]
        public void Ties_go_north_then_clockwise()
        {
            // By hand: the north way round the block and not the equal south way, and the northerly steps first.
            NavGrid drawn = Grids.Draw(0,
                ".....",
                ".....",
                ".###.",
                ".....",
                ".....");
            var route = new List<int>();
            Assert.True(new PathFinder(drawn).TryFindCells(MapSide.West, 10, 14, route));
            Assert.Equal(new[] { 10, 15, 16, 17, 18, 19, 14 }, route);
            Assert.True(new PathFinder(drawn).TryFindCells(MapSide.West, 0, 8, route));
            Assert.Equal(new[] { 0, 6, 7, 8 }, route); // north-east comes before east

            // The east goes round the same block north too, but turns counter-clockwise. This is the mirror of the first route.
            Assert.True(new PathFinder(drawn).TryFindCells(MapSide.East, 14, 10, route));
            Assert.Equal(new[] { 14, 19, 18, 17, 16, 15, 10 }, route);
            Assert.True(new PathFinder(drawn).TryFindCells(MapSide.East, 0, 8, route));
            Assert.Equal(new[] { 0, 1, 2, 8 }, route); // north-east comes last

            // Everywhere: each step is the first one, counted from north in the side's direction, that still is on a shortest route.
            // One finder that has searched before and a new one must agree, so nothing is remembered.
            var random = new Random(2);
            for (int i = 0; i < 1000; i++)
            {
                NavGrid grid = RandomGrid(random, i);
                int[] free = Grids.Standable(grid);
                if (free.Length == 0) continue;
                var used = new PathFinder(grid);
                for (int n = 0; n < 4; n++)
                {
                    MapSide side = n % 2 == 0 ? MapSide.West : MapSide.East;
                    int from = free[random.Next(free.Length)], to = free[random.Next(free.Length)];
                    int[] left = Grids.Dijkstra(grid, to);
                    if (left[from] == int.MaxValue) continue;
                    var expected = new List<int> { from };
                    for (int cell = from; cell != to; expected.Add(cell))
                    {
                        int first = Enumerable.Range(0, 8).Select(k => side == MapSide.West ? k : (8 - k) % 8).First(d =>
                            Grids.Step(grid, cell, d) is int next && next >= 0 && left[next] + Grids.StepCost(d) == left[cell]);
                        cell = Grids.Step(grid, cell, first);
                    }
                    Assert.True(used.TryFindCells(side, from, to, route));
                    Assert.Equal(expected, route);
                    Assert.True(new PathFinder(grid).TryFindCells(side, from, to, route));
                    Assert.Equal(expected, route);
                }
            }
        }

        [Fact]
        public void Smoothing_keeps_clearance()
        {
            var random = new Random(3);
            var waypoints = new List<Vec2>();
            int legs = 0, straightened = 0;
            for (int i = 0; i < 400; i++)
            {
                NavGrid grid = Grids.Random(random, 40, 30, Grids.HeroRadius, random.Next(5, 25), 3);
                int[] free = Grids.Standable(grid);
                if (free.Length == 0) continue;
                var finder = new PathFinder(grid);
                Vec2 Point()
                {
                    while (true)
                    {
                        Vec2 point = grid.CenterOf(free[random.Next(free.Length)]) + new Vec2(random.Next(-125, 126), random.Next(-125, 126));
                        if (grid.Fits(point)) return point;
                    }
                }
                Vec2 from = Point(), goal = Point();
                if (finder.Find(MapSide.West, from, goal, waypoints) == PathResult.NoRoute) continue;
                double length = 0;
                foreach (Vec2 next in waypoints)
                {
                    Assert.True(Grids.DistanceToForest(grid, from, next) > 499.999, $"grid {i}: {from} to {next}");
                    length += Distance(from, next);
                    from = next;
                    legs++;
                }
                if (waypoints.Count == 1) straightened++;
                Assert.True(Distance(from, goal) <= 360, $"{from} is not at {goal}");
            }
            Assert.True(legs > 500 && straightened > 50, $"{legs} legs, {straightened} single");

            // Open ground is one straight walk to the exact spot. A gap one cell too narrow for a hero is no way through.
            string open = new string('.', 20), narrow = new string('#', 8) + "..." + new string('#', 9), wide = new string('#', 8) + "...." + new string('#', 8);
            NavGrid Gap(string row) => Grids.Draw(Grids.HeroRadius, open, open, open, open, open, row, open, open, open, open, open);
            Assert.Equal(PathResult.Goal, new PathFinder(Gap(open)).Find(MapSide.West, new Vec2(301, 402), new Vec2(4444, 2222), waypoints));
            Assert.Equal(new[] { new Vec2(4444, 2222) }, waypoints);
            Assert.Equal(PathResult.NoRoute, new PathFinder(Gap(narrow)).Find(MapSide.West, new Vec2(300, 300), new Vec2(300, 2500), waypoints));
            Assert.Empty(waypoints);
            Assert.Equal(PathResult.NoRoute, new PathFinder(Gap(wide)).Find(MapSide.West, new Vec2(300, 300), new Vec2(300, 2500), waypoints));
            // Four cells are exactly one hero wide, but then its centre is on a line between cells. Five are needed.
            Assert.Equal(PathResult.Goal, new PathFinder(Gap(wide.Remove(12, 1).Insert(12, "."))).Find(MapSide.West, new Vec2(300, 300), new Vec2(300, 2500), waypoints));
        }

        [Theory]
        [InlineData(350)] // minions
        [InlineData(Grids.HeroRadius)]
        public void Never_longer_than_the_grid_route(int radius)
        {
            var random = new Random(8);
            var waypoints = new List<Vec2>();
            var cells = new List<int>();
            int turned = 0;
            for (int i = 0; i < 300; i++)
            {
                NavGrid grid = Grids.Random(random, 40, 30, radius, random.Next(5, 30), 3);
                int[] free = Grids.Standable(grid);
                if (free.Length == 0) continue;
                var finder = new PathFinder(grid);
                for (int n = 0; n < 20; n++)
                {
                    int from = free[random.Next(free.Length)], to = free[random.Next(free.Length)];
                    if (!finder.TryFindCells(MapSide.West, from, to, cells)) continue;
                    Assert.Equal(PathResult.Goal, finder.Find(MapSide.West, grid.CenterOf(from), grid.CenterOf(to), waypoints));
                    double steps = cells.Zip(cells.Skip(1), (a, b) => Distance(grid.CenterOf(a), grid.CenterOf(b))).Sum(), walked = 0;
                    Vec2 at = grid.CenterOf(from);
                    foreach (Vec2 next in waypoints)
                    {
                        Assert.True(grid.FitsAlong(at, next), $"grid {i}: {at} to {next}");
                        walked += Distance(at, next);
                        at = next;
                    }
                    Assert.True(walked <= steps + 0.001, $"grid {i}, {from} to {to}: {walked:F1} mm, in steps {steps:F1} mm");
                    if (waypoints.Count > 1) turned++;
                }
            }
            Assert.True(turned > 1000, $"{turned} with turns");
        }

        [Fact]
        public void A_stuck_body_walks_out_first()
        {
            // A dead end exactly one hero wide, with open ground to the east. A hero fits in it with its centre on the line
            // y = 2000, but no cell centre does, and none outside is in a clear line from deep inside.
            string open = new string('.', 60), wall = new string('#', 30) + new string('.', 30);
            NavGrid grid = Grids.Draw(Grids.HeroRadius, open, open, open, open, open, wall, wall, wall, open, open, open, open, wall, wall, wall, open, open, open);
            var finder = new PathFinder(grid);
            var waypoints = new List<Vec2>();
            var start = new Vec2(4000, 2000);
            Assert.True(grid.Fits(start));

            // It walks straight to a goal that it can see, without a turn that does not fit.
            Assert.Equal(PathResult.Goal, finder.Find(MapSide.West, start, new Vec2(12_000, 2000), waypoints));
            Assert.Equal(new[] { new Vec2(12_000, 2000) }, waypoints);

            // Overlapping forest: first to the nearest cell it can stand on, and from there every leg is clear.
            var inside = new Vec2(7400, 2600);
            Assert.False(grid.Fits(inside));
            int nearest = Grids.Standable(grid).MinBy(c => (grid.CenterOf(c) - inside).LengthSquared);
            foreach (Vec2 goal in new[] { new Vec2(6000, 4200), new Vec2(12_000, 1000), grid.CenterOf(nearest) })
            {
                Assert.Equal(PathResult.Goal, finder.Find(MapSide.West, inside, goal, waypoints));
                Assert.Equal(grid.CenterOf(nearest), waypoints[0]);
                Assert.Equal(goal, waypoints[^1]);
                Assert.Equal(waypoints.Distinct(), waypoints);
                for (int i = 1; i < waypoints.Count; i++) Assert.True(grid.FitsAlong(waypoints[i - 1], waypoints[i]));
            }
        }

        [Fact]
        public void Equal_ways_round_follow_the_tie_rule()
        {
            // The north half is the south half turned over, and both ends are on the line between them. So each way round has an
            // equal one on the other side. For a leg to the east, north comes first clockwise. For one to the west, south does.
            var random = new Random(9);
            var walk = new List<Vec2>();
            var mirrored = new List<Vec2>();
            int turned = 0;
            for (int i = 0; i < 600; i++)
            {
                const int width = 50, height = 40;
                NavGrid half = Grids.Random(random, width, height, Grids.HeroRadius, random.Next(5, 25), 3);
                var ground = new bool[width * height];
                for (int cell = 0; cell < ground.Length; cell++)
                    ground[cell] = half.IsGround(Math.Min(cell / width, height - 1 - cell / width) * width + cell % width);
                var grid = new NavGrid(half.Origin, width, height, ground, Grids.HeroRadius);
                NavGrid other = Grids.Mirror(grid);
                int line = grid.Origin.Y + height / 2 * NavGrid.CellMm;
                var west = new Vec2(grid.Origin.X + random.Next(500, 3000), line);
                var east = new Vec2(grid.Origin.X + width * NavGrid.CellMm - random.Next(500, 3000), line);
                if (!grid.Fits(west) || !grid.Fits(east)) continue;
                PathFinder finder = new PathFinder(grid), otherFinder = new PathFinder(other);
                foreach (var (from, to) in new[] { (west, east), (east, west) })
                {
                    if (finder.Find(MapSide.West, from, to, walk) != PathResult.Goal || walk.Count < 2) continue;
                    int leaves = walk.FindIndex(p => p.Y != line);
                    if (leaves < 0) continue;
                    Vec2 leg = walk[leaves] - (leaves == 0 ? from : walk[leaves - 1]);
                    turned++;
                    Assert.True(leg.Y > 0 == leg.X >= 0, $"grid {i}, {from} to {to}: {string.Join(" ", walk)}");
                    Assert.Equal(PathResult.Goal, otherFinder.Find(MapSide.East, new Vec2(-from.X, from.Y), new Vec2(-to.X, to.Y), mirrored));
                    Assert.Equal(walk.Select(p => new Vec2(-p.X, p.Y)), mirrored);
                }
            }
            Assert.True(turned > 200, $"{turned} walks with a turn");
        }

        [Fact]
        public void Equal_ways_round_a_block_from_every_distance()
        {
            // Lengths are rounded, which hides most ties in the search: it sees two of them at the very same moment only when the
            // first leg is a whole number of millimetres. So go through every distance to blocks that reach as far north as south.
            var walk = new List<Vec2>();
            var mirrored = new List<Vec2>();
            for (int half = 1; half <= 2; half++)
            {
                const int width = 40, height = 24;
                var ground = new bool[width * height];
                for (int cell = 0; cell < ground.Length; cell++)
                    ground[cell] = !(cell % width >= 20 && cell % width < 23 && cell / width >= height / 2 - half && cell / width < height / 2 + half);
                var grid = new NavGrid(new Vec2(0, -3000), width, height, ground, Grids.HeroRadius);
                PathFinder finder = new PathFinder(grid), otherFinder = new PathFinder(Grids.Mirror(grid));
                for (int x = 600; x < 4500; x++)
                {
                    foreach (var (from, to) in new[] { (new Vec2(x, 0), new Vec2(8000, 0)), (new Vec2(10_750 - x, 0), new Vec2(2750, 0)) })
                    {
                        Assert.Equal(PathResult.Goal, finder.Find(MapSide.West, from, to, walk));
                        Assert.True(walk[0].Y > 0 == to.X > from.X, $"{half}, {from} to {to}: {string.Join(" ", walk)}");
                        otherFinder.Find(MapSide.East, new Vec2(-from.X, 0), new Vec2(-to.X, 0), mirrored);
                        Assert.Equal(walk.Select(p => new Vec2(-p.X, p.Y)), mirrored);
                    }
                }
            }
        }

        private static double Distance(Vec2 a, Vec2 b) => Math.Sqrt((b - a).LengthSquared);

        [Fact]
        public void Blocked_goal_uses_nearest_legal()
        {
            // A 3 by 3 block in a 9 by 9 field. From its middle, the four sides are equally near. North wins.
            string open = ".........", block = "...###...";
            NavGrid grid = Grids.Draw(0, open, open, open, block, block, block, open, open, open);
            var waypoints = new List<Vec2>();
            var finder = new PathFinder(grid);
            Vec2 middle = grid.CenterOf(4 * 9 + 4);
            Assert.Equal(PathResult.NearestToGoal, finder.Find(MapSide.West, grid.CenterOf(0), middle, waypoints));
            Assert.Equal(grid.CenterOf(6 * 9 + 4), waypoints[^1]);
            // Now north is further, so east is next in the order.
            grid = Grids.Draw(0, open, open, "....#....", block, block, block, open, open, open);
            Assert.Equal(PathResult.NearestToGoal, new PathFinder(grid).Find(MapSide.West, grid.CenterOf(0), middle, waypoints));
            Assert.Equal(grid.CenterOf(4 * 9 + 6), waypoints[^1]);

            // Outside the map, however far.
            Assert.Equal(PathResult.NearestToGoal, finder.Find(MapSide.West, grid.CenterOf(0), new Vec2(1_000_000_000, 1130), waypoints));
            Assert.Equal(grid.CenterOf(4 * 9 + 8), waypoints[^1]);

            // Walled off: a legal spot that cannot be reached says so. A blocked one becomes the nearest reachable spot.
            grid = Grids.Draw(0, "...#..", "...#..", "...#..");
            finder = new PathFinder(grid);
            Assert.Equal(PathResult.NoRoute, finder.Find(MapSide.West, grid.CenterOf(0), grid.CenterOf(5), waypoints));
            Assert.Empty(waypoints);
            Assert.Equal(PathResult.NearestToGoal, finder.Find(MapSide.West, grid.CenterOf(0), grid.CenterOf(9) + new Vec2(100, 0), waypoints));
            Assert.Equal(new[] { grid.CenterOf(8) }, waypoints);
            Assert.Equal(PathResult.NoRoute, new PathFinder(Grids.Draw(0, "##")).Find(MapSide.West, default, new Vec2(400, 100), waypoints));

            // Against trying every cell.
            var random = new Random(4);
            for (int i = 0; i < 500; i++)
            {
                grid = Grids.Random(random, 20, 16, 0, 60, 2);
                int[] free = Grids.Standable(grid);
                if (free.Length == 0) continue;
                int from = free[random.Next(free.Length)];
                Vec2 goal = grid.Origin + new Vec2(random.Next(-8, 28) * 125, random.Next(-8, 24) * 125);
                int[] cost = Grids.Dijkstra(grid, from);
                int at = grid.CellAt(goal, MapSide.West);
                PathResult result = new PathFinder(grid).Find(MapSide.West, grid.CenterOf(from), goal, waypoints);
                if (at >= 0 && grid.CanStand(at))
                {
                    Assert.Equal(cost[at] == int.MaxValue ? PathResult.NoRoute : PathResult.Goal, result);
                    continue;
                }
                double Turn(Vec2 way) => (Math.Atan2(way.X, way.Y) + 2 * Math.PI) % (2 * Math.PI);
                int nearest = free.Where(c => cost[c] != int.MaxValue)
                    .OrderBy(c => (grid.CenterOf(c) - goal).LengthSquared).ThenBy(c => Turn(grid.CenterOf(c) - goal)).First();
                Assert.Equal(PathResult.NearestToGoal, result);
                Assert.Equal(grid.CenterOf(nearest), waypoints[^1]);
            }
        }

        [Fact]
        public void Fast_enough_for_six_heroes()
        {
            NavGrid grid = Grids.MapSized();
            bool[] ground = Enumerable.Range(0, grid.CellCount).Select(grid.IsGround).ToArray();
            var once = Stopwatch.StartNew();
            _ = new NavGrid(grid.Origin, grid.Width, grid.Height, ground, grid.BodyRadiusMm);
            _output.WriteLine($"Once per map version: {once.Elapsed.TotalMilliseconds:F0} ms");
            var finder = new PathFinder(grid);
            var waypoints = new List<Vec2>();

            // The longest shortest route: go to the furthest cell, and from there again, until it stops growing.
            int[] free = Grids.Standable(grid);
            int from = free[0], to = from, longest = -1;
            while (true)
            {
                int[] cost = Grids.Dijkstra(grid, from);
                int far = free.Where(c => cost[c] != int.MaxValue).MaxBy(c => cost[c]);
                if (cost[far] <= longest) break;
                longest = cost[far];
                (from, to) = (far, from);
            }
            double Time(Vec2 a, Vec2 b, int times)
            {
                long began = Stopwatch.GetTimestamp();
                for (int i = 0; i < times; i++) finder.Find(MapSide.West, a, b, waypoints);
                return (Stopwatch.GetTimestamp() - began) * 1000.0 / Stopwatch.Frequency / times;
            }
            Vec2 start = grid.CenterOf(from), end = grid.CenterOf(to);
            Time(start, end, 50);
            int work = finder.LastWork;
            // The clock depends on what else the machine does. Every search does the same work, so take the best of many. They are
            // timed one by one, because a longer round does not fit in the turn a busy machine gives to one program.
            // On a very busy machine that can take a while, so go on for up to 30 seconds. A slow search never gets there.
            double best = double.MaxValue;
            // A search takes no new memory. Once, on GitHub's machine, a thousand of them counted 1736 bytes that no search took. So one quiet round is enough.
            // Every search does the same: memory that it takes, even once in a thousand times, is in every round.
            const int rounds = 5, searches = 1000;
            var allocated = new List<long>(rounds);
            while (allocated.Count == 0 || (allocated[^1] != 0 && allocated.Count < rounds))
            {
                long before = GC.GetAllocatedBytesForCurrentThread();
                for (int i = 0; i < searches; i++) best = Math.Min(best, Time(start, end, 1));
                allocated.Add(GC.GetAllocatedBytesForCurrentThread() - before);
            }
            long giveUp = Stopwatch.GetTimestamp() + 30 * Stopwatch.Frequency;
            while (best >= 2 && Stopwatch.GetTimestamp() < giveUp) best = Math.Min(best, Time(start, end, 1));
            _output.WriteLine($"Bytes in each round of {searches} searches: {string.Join(", ", allocated)}");
            _output.WriteLine($"Longest route {longest / (double)PathFinder.StraightCost / 4:F1} m: {best:F3} ms, {work} looked at, {waypoints.Count} waypoints");

            // Other routes, some of which need more work than the longest. Their times are for the report only.
            int mostWork = 0;
            var random = new Random(6);
            var times = new List<double>();
            for (int i = 0; i < 300; i++)
            {
                Vec2 a = grid.CenterOf(free[random.Next(free.Length)]), b = grid.CenterOf(free[random.Next(free.Length)]);
                times.Add(Enumerable.Range(0, 3).Min(_ => Time(a, b, 1)));
                mostWork = Math.Max(mostWork, finder.LastWork);
            }
            _output.WriteLine($"300 random routes: average {times.Average():F3} ms, slowest {times.Max():F3} ms, at most {mostWork} looked at");
            Assert.True(allocated[^1] == 0, $"Bytes in each round of {searches} searches: {string.Join(", ", allocated)}");
            // The strict check: the same on every machine, however busy. If a change goes over, the search got slower. It counts
            // what is looked at, not what that costs: sorting the waiting points is left out, and a long line counts like a short
            // one. The clock is for those. RouteLengthTests holds walks between places against a wall to a limit of their own.
            Assert.InRange(work, 1, 6_000);
            Assert.InRange(mostWork, 1, 45_000);
            Assert.True(best < 2, $"{best} ms");
        }

        [Fact]
        public void The_other_side_walks_the_exact_mirror()
        {
            var random = new Random(7);
            NavGrid map = Grids.MapSized(), mirroredMap = Grids.Mirror(map);
            for (int cell = 0; cell < map.CellCount; cell++) Assert.Equal(map.IsGround(cell), mirroredMap.IsGround(cell));

            int[] results = new int[3];
            int turns = 0, onMiddle = 0;
            var walk = new List<Vec2>();
            var mirrored = new List<Vec2>();
            var cells = new List<int>();
            var mirroredCells = new List<int>();
            var mapFinder = new PathFinder(map);
            for (int i = 0; i < 1500; i++)
            {
                bool real = i >= 1000;
                // Every other random grid has its middle on x = 0, like the map.
                NavGrid grid = real ? map : Grids.Random(random, 40, 30, Grids.HeroRadius, 15, 3, i % 2 == 0);
                NavGrid other = real ? map : Grids.Mirror(grid);
                PathFinder finder = real ? mapFinder : new PathFinder(grid), otherFinder = real ? mapFinder : new PathFinder(other);
                int wide = grid.Width * NavGrid.CellMm, high = grid.Height * NavGrid.CellMm;

                // Anywhere, in walls and a little outside too. Half of the points are on lines between cells, some on the middle.
                Vec2 Point(int outside)
                {
                    int x = random.Next(-outside, wide + outside + 1), y = random.Next(-outside, high + outside + 1);
                    if (random.Next(2) == 0) (x, y) = (x / 250 * 250, y / 250 * 250);
                    if (random.Next(4) == 0) x = wide / 2;
                    return grid.Origin + new Vec2(x, y);
                }
                Vec2 Flip(Vec2 point) => new Vec2(-point.X, point.Y);
                Vec2 start = Point(0), goal = Point(1000);
                if (start.X == grid.Origin.X + wide / 2 || goal.X == grid.Origin.X + wide / 2) onMiddle++;

                // Both ways round, so neither side is only ever the one that is copied.
                foreach (var (side, otherSide) in new[] { (MapSide.West, MapSide.East), (MapSide.East, MapSide.West) })
                {
                    PathResult result = finder.Find(side, start, goal, walk);
                    Assert.Equal(result, otherFinder.Find(otherSide, Flip(start), Flip(goal), mirrored));
                    Assert.Equal(walk.Select(Flip), mirrored);
                    results[(int)result]++;
                    if (walk.Count > 1) turns++;

                    int from = grid.CellAt(start, side), to = grid.CellAt(goal, side);
                    if (from < 0 || to < 0) continue;
                    Assert.Equal(finder.TryFindCells(side, from, to, cells),
                        otherFinder.TryFindCells(otherSide, Grids.MirrorCell(grid, from), Grids.MirrorCell(grid, to), mirroredCells));
                    Assert.Equal(cells.Select(c => Grids.MirrorCell(grid, c)), mirroredCells);
                }
            }
            string seen = $"{turns} with turns, {onMiddle} pairs with a point on the middle line, "
                + $"{results[0]} without a route, {results[1]} to the goal, {results[2]} to the nearest cell";
            _output.WriteLine(seen);
            Assert.True(turns > 500 && onMiddle > 300 && results.Min() > 50, seen);
        }
    }
}
