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
                    Assert.Equal(best != int.MaxValue, finder.TryFindCells(from, to, route));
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
            Assert.True(new PathFinder(drawn).TryFindCells(10, 14, route));
            Assert.Equal(new[] { 10, 15, 16, 17, 18, 19, 14 }, route);
            Assert.True(new PathFinder(drawn).TryFindCells(0, 8, route));
            Assert.Equal(new[] { 0, 6, 7, 8 }, route); // north-east comes before east

            // Everywhere: each step is the first one, counted from north clockwise, that still is on a shortest route.
            // One finder that has searched before and a new one must agree, so nothing is remembered.
            var random = new Random(2);
            for (int i = 0; i < 1000; i++)
            {
                NavGrid grid = RandomGrid(random, i);
                int[] free = Grids.Standable(grid);
                if (free.Length == 0) continue;
                var used = new PathFinder(grid);
                for (int n = 0; n < 3; n++)
                {
                    int from = free[random.Next(free.Length)], to = free[random.Next(free.Length)];
                    int[] left = Grids.Dijkstra(grid, to);
                    if (left[from] == int.MaxValue) continue;
                    var expected = new List<int> { from };
                    for (int cell = from; cell != to; expected.Add(cell))
                    {
                        int first = Enumerable.Range(0, 8).First(d =>
                            Grids.Step(grid, cell, d) is int next && next >= 0 && left[next] + Grids.StepCost(d) == left[cell]);
                        cell = Grids.Step(grid, cell, first);
                    }
                    Assert.True(used.TryFindCells(from, to, route));
                    Assert.Equal(expected, route);
                    Assert.True(new PathFinder(grid).TryFindCells(from, to, route));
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
                if (finder.Find(from, goal, waypoints) == PathResult.NoRoute) continue;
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
            Assert.Equal(PathResult.Goal, new PathFinder(Gap(open)).Find(new Vec2(301, 402), new Vec2(4444, 2222), waypoints));
            Assert.Equal(new[] { new Vec2(4444, 2222) }, waypoints);
            Assert.Equal(PathResult.NoRoute, new PathFinder(Gap(narrow)).Find(new Vec2(300, 300), new Vec2(300, 2500), waypoints));
            Assert.Empty(waypoints);
            Assert.Equal(PathResult.NoRoute, new PathFinder(Gap(wide)).Find(new Vec2(300, 300), new Vec2(300, 2500), waypoints));
            // Four cells are exactly one hero wide, but then its centre is on a line between cells. Five are needed.
            Assert.Equal(PathResult.Goal, new PathFinder(Gap(wide.Remove(12, 1).Insert(12, "."))).Find(new Vec2(300, 300), new Vec2(300, 2500), waypoints));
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
            Assert.Equal(PathResult.NearestToGoal, finder.Find(grid.CenterOf(0), middle, waypoints));
            Assert.Equal(grid.CenterOf(6 * 9 + 4), waypoints[^1]);
            // Now north is further, so east is next in the order.
            grid = Grids.Draw(0, open, open, "....#....", block, block, block, open, open, open);
            Assert.Equal(PathResult.NearestToGoal, new PathFinder(grid).Find(grid.CenterOf(0), middle, waypoints));
            Assert.Equal(grid.CenterOf(4 * 9 + 6), waypoints[^1]);

            // Outside the map, however far.
            Assert.Equal(PathResult.NearestToGoal, finder.Find(grid.CenterOf(0), new Vec2(1_000_000_000, 1130), waypoints));
            Assert.Equal(grid.CenterOf(4 * 9 + 8), waypoints[^1]);

            // Walled off: a legal spot that cannot be reached says so. A blocked one becomes the nearest reachable spot.
            grid = Grids.Draw(0, "...#..", "...#..", "...#..");
            finder = new PathFinder(grid);
            Assert.Equal(PathResult.NoRoute, finder.Find(grid.CenterOf(0), grid.CenterOf(5), waypoints));
            Assert.Empty(waypoints);
            Assert.Equal(PathResult.NearestToGoal, finder.Find(grid.CenterOf(0), grid.CenterOf(9) + new Vec2(100, 0), waypoints));
            Assert.Equal(new[] { grid.CenterOf(8) }, waypoints);
            Assert.Equal(PathResult.NoRoute, new PathFinder(Grids.Draw(0, "##")).Find(default, new Vec2(400, 100), waypoints));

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
                int at = grid.CellAt(goal);
                PathResult result = new PathFinder(grid).Find(grid.CenterOf(from), goal, waypoints);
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
                var watch = Stopwatch.StartNew();
                for (int i = 0; i < times; i++) finder.Find(a, b, waypoints);
                return watch.Elapsed.TotalMilliseconds / times;
            }
            Vec2 start = grid.CenterOf(from), end = grid.CenterOf(to);
            Time(start, end, 50);
            // The average of 20 searches, best of 10 rounds, so another program taking the processor does not fail the test.
            double average = double.MaxValue;
            long before = GC.GetAllocatedBytesForCurrentThread();
            for (int round = 0; round < 10; round++) average = Math.Min(average, Time(start, end, 20));
            long allocated = GC.GetAllocatedBytesForCurrentThread() - before;
            _output.WriteLine($"Longest route {longest / (double)PathFinder.StraightCost / 4:F1} m: {average:F3} ms, {waypoints.Count} waypoints");

            // For the report only: how other routes compare.
            var random = new Random(6);
            var times = new List<double>();
            for (int i = 0; i < 300; i++)
            {
                Vec2 a = grid.CenterOf(free[random.Next(free.Length)]), b = grid.CenterOf(free[random.Next(free.Length)]);
                times.Add(Enumerable.Range(0, 3).Min(_ => Time(a, b, 1)));
            }
            _output.WriteLine($"300 random routes: average {times.Average():F3} ms, slowest {times.Max():F3} ms");
            Assert.True(allocated < 1000, $"{allocated} bytes for 200 searches"); // the stopwatches
            Assert.True(average < 2, $"{average} ms");
        }

        [Fact]
        public void Mirrored_routes_are_equally_long()
        {
            var random = new Random(7);
            NavGrid map = Grids.MapSized();
            foreach (bool real in new[] { true, false })
            {
                int routes = 0, otherShape = 0, otherWalk = 0;
                double worst = 0, worstShare = 0, sum = 0;
                for (int i = 0; i < 500; i++)
                {
                    NavGrid west = real ? map : Grids.Random(random, 40, 30, Grids.HeroRadius, 15, 3);
                    NavGrid east = real ? map : Grids.Mirror(west);
                    int[] free = Grids.Standable(west);
                    int from = free[random.Next(free.Length)], to = free[random.Next(free.Length)];
                    int mirrorFrom = Grids.MirrorCell(west, from), mirrorTo = Grids.MirrorCell(west, to);
                    PathFinder a = new PathFinder(west), b = new PathFinder(east);
                    List<int> cellsA = new List<int>(), cellsB = new List<int>();
                    Assert.Equal(a.TryFindCells(from, to, cellsA), b.TryFindCells(mirrorFrom, mirrorTo, cellsB));
                    if (cellsA.Count == 0) continue;
                    routes++;
                    Assert.Equal(CostOf(west, cellsA), CostOf(east, cellsB));
                    if (!cellsA.Select(c => Grids.MirrorCell(west, c)).SequenceEqual(cellsB)) otherShape++;

                    double Walk(PathFinder finder, NavGrid grid, int start, int end)
                    {
                        var waypoints = new List<Vec2>();
                        finder.Find(grid.CenterOf(start), grid.CenterOf(end), waypoints);
                        return waypoints.Prepend(grid.CenterOf(start)).Zip(waypoints, Distance).Sum();
                    }
                    double walkA = Walk(a, west, from, to), walkB = Walk(b, east, mirrorFrom, mirrorTo);
                    if (Math.Abs(walkA - walkB) > 0.001) otherWalk++;
                    sum += Math.Abs(walkA - walkB);
                    worst = Math.Max(worst, Math.Abs(walkA - walkB));
                    if (walkA > 0) worstShare = Math.Max(worstShare, Math.Abs(walkA - walkB) / walkA);
                }
                _output.WriteLine($"{(real ? "Map-sized" : "Random")}: {routes} mirrored pairs, grid length always equal, other cells in {otherShape}, "
                    + $"smoothed length differs in {otherWalk}, by {sum / routes:F0} mm on average and at most {worst:F0} mm or {worstShare:P2}");
            }
        }
    }
}
