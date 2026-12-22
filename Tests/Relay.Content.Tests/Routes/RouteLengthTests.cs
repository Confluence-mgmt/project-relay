using System.Diagnostics;
using Relay.Sim;
using Xunit.Abstractions;

namespace Relay.Content.Tests
{
    public class RouteLengthTests
    {
        private const int HeroRadius = 500;
        private static readonly NavGrid Grid = CrossroadsMap.Grid(HeroRadius, FallenGates.None);

        private readonly ITestOutputHelper _output;

        public RouteLengthTests(ITestOutputHelper output) => _output = output;

        /// <summary>Walks it, checks that the body fits all the way, and returns the length and where it ends.</summary>
        private static (double Length, Vec2 End) Walk(PathFinder finder, MapSide side, Vec2 from, Vec2 to, NavGrid? grid = null)
        {
            grid ??= Grid;
            var points = new List<Vec2>();
            Assert.NotEqual(PathResult.NoRoute, finder.Find(side, from, to, points));
            double length = 0;
            Vec2 at = from;
            foreach (Vec2 next in points)
            {
                Assert.True(grid.FitsAlong(at, next), $"{from} to {to}: {at} to {next}");
                length += Math.Sqrt((next - at).LengthSquared);
                at = next;
            }
            return (length, at);
        }

        [Fact]
        public void Slow_method_is_right_where_the_answer_is_known()
        {
            // A wall of 2 m by 250 mm in an open field, walked round from one side to the other. By hand: from (0, -1500) to a
            // circle around the end of the wall, along it, and the same on the other side. The wall ends at x = 1000.
            const int width = 40, height = 40;
            var ground = new bool[width * height];
            for (int i = 0; i < ground.Length; i++) ground[i] = !(i / width == 20 && i % width >= 16 && i % width < 24);
            var grid = new NavGrid(new Vec2(-5000, -5125), width, height, ground, HeroRadius); // the wall is y from -125 to 125
            double apart = Math.Sqrt(1000.0 * 1000 + 1375 * 1375), line = Math.Sqrt(apart * apart - 500 * 500);
            double turned = Math.PI / 2 - Math.Atan2(1375, 1000) + Math.Asin(500 / apart);
            // The walk leans east by "turned" on the way up, straight north past the end, and west by "turned" after it.
            double expected = 2 * (line + 500 * turned) + 250;
            var slow = new TrueWalk(grid);
            Assert.Equal(expected, slow.Length(new Vec2(0, -1500), new Vec2(0, 1500), 10_000), 3);
            Assert.Equal(2000, slow.Length(new Vec2(-1000, -1500), new Vec2(1000, -1500), 10_000), 6);
        }

        [Theory]
        [InlineData(HeroRadius)]
        [InlineData(350)] // minions
        public void Within_one_percent(int radius)
        {
            NavGrid grid = radius == HeroRadius ? Grid : CrossroadsMap.Grid(radius, FallenGates.None);
            var watch = Stopwatch.StartNew();
            var slow = new TrueWalk(grid);
            _output.WriteLine($"Slow method: {slow.Size}, made in {watch.Elapsed.TotalSeconds:F1} s");
            var finder = new PathFinder(grid);

            var pairs = new List<(string Name, MapSide Side, Vec2 From, Vec2 To)>();
            var objectives = CrossroadsMap.Camps.Select(c => c.Home).Concat(CrossroadsMap.PitEntrances).Append(CrossroadsMap.Pit.Center)
                .Concat(CrossroadsMap.Gates.Select(g => g.Footprint.Center)).Concat(CrossroadsMap.Cores.Select(c => c.Center))
                .Concat(CrossroadsMap.Fountains.Select(f => f.Center))
                .Append(new Vec2(0, 26_000)).Append(new Vec2(0, -26_000)).ToArray();
            for (int seat = 0; seat < 6; seat++)
                foreach (Vec2 objective in objectives)
                    pairs.Add(("Spawns", seat < 3 ? MapSide.West : MapSide.East, CrossroadsMap.Spawns[seat], objective));
            var random = new Random(31);
            Vec2 Place()
            {
                while (true)
                {
                    var point = new Vec2(random.Next(-72_000, 72_001), random.Next(-40_000, 40_001));
                    if (grid.Fits(point)) return point;
                }
            }
            for (int i = 0; i < 2000; i++) pairs.Add(("Random", i % 2 == 0 ? MapSide.West : MapSide.East, Place(), Place()));

            var over = new List<string>();
            foreach (var group in pairs.GroupBy(p => p.Name))
            {
                double worst = 0, sum = 0;
                string where = "";
                foreach (var (_, side, from, to) in group)
                {
                    var (length, end) = Walk(finder, side, from, to, grid);
                    if (group.Key == "Random") Assert.True((end - to).LengthSquared <= 360 * 360, $"{to} ends at {end}");
                    double real = slow.Length(from, end, length), excess = length / real - 1;
                    if (length == 0) continue;
                    // A walk shorter than the shortest would mean that the slow method is wrong.
                    Assert.True(excess > -1e-6, $"{from} to {end}: walked {length:F3}, shortest {real:F3}");
                    sum += excess;
                    string line = $"{from} to {end}: walked {length / 1000:F3} m, shortest {real / 1000:F3} m, {excess:P2} over";
                    if (excess > worst) (worst, where) = (excess, line);
                    if (excess > 0.01) over.Add(line);
                }
                _output.WriteLine($"{radius} mm, {group.Key}, {group.Count()} walks: worst {worst:P3}, average {sum / group.Count():P3}. {where}");
            }
            _output.WriteLine($"All done in {watch.Elapsed.TotalSeconds:F1} s");
            Assert.True(over.Count == 0, $"{over.Count} walks are more than 1% too long, such as\n{string.Join("\n", over.Take(5))}");
        }

        /// <summary>
        /// Starts and goals right against forest, sight walls and gates, closer than the points where routes turn. A push, a dash
        /// or an exact click puts a hero there. Half of the pairs are far apart, half are a few steps, where little is much.
        /// </summary>
        [Theory]
        [InlineData(500, FallenGates.None)]
        [InlineData(500, FallenGates.All)]
        [InlineData(500, FallenGates.BlueUpper | FallenGates.RedLower)]
        [InlineData(350, FallenGates.None)]
        [InlineData(350, FallenGates.All)]
        public void Pressed_against_a_wall_is_within_one_percent(int radius, FallenGates fallen)
        {
            NavGrid grid = CrossroadsMap.Grid(radius, fallen), mirroredGrid = CrossroadsMap.Grid(radius, Swap(fallen));
            var slow = new TrueWalk(grid);
            PathFinder finder = new PathFinder(grid), mirroredFinder = new PathFinder(mirroredGrid);
            var random = new Random(32);

            // Walk from a free place towards a random side until the body touches something.
            Vec2 Pressed(Vec2 near, int reach)
            {
                while (true)
                {
                    var point = near + new Vec2(random.Next(-reach, reach + 1), random.Next(-reach, reach + 1));
                    if (!grid.Fits(point)) continue;
                    double angle = random.NextDouble() * 2 * Math.PI;
                    Vec2 Moved(int distance) => point + new Vec2((int)Math.Round(Math.Cos(angle) * distance), (int)Math.Round(Math.Sin(angle) * distance));
                    int free = 0, blocked = 6000;
                    if (grid.FitsAlong(point, Moved(blocked))) continue;
                    while (blocked - free > 1)
                    {
                        int middle = (free + blocked) / 2;
                        if (grid.FitsAlong(point, Moved(middle))) free = middle;
                        else blocked = middle;
                    }
                    return Moved(free);
                }
            }
            var pairs = new List<(string Name, Vec2 From, Vec2 To)>();
            if (radius == 500 && fallen == FallenGates.None)
            {
                // From the review. The first two were 58,997 mm, and the third 87,939 mm.
                var start = new Vec2(-44_485, -28_174);
                pairs.Add(("Named", start, new Vec2(-44_875, -28_375)));
                pairs.Add(("Named", start, new Vec2(-44_766, -27_970)));
                pairs.Add(("Named", start, new Vec2(-68_000, 0)));
            }
            for (int i = 0; i < 400; i++)
            {
                Vec2 from = Pressed(default, 70_000), to = Pressed(default, 70_000);
                pairs.Add(("Far", from, to));
                pairs.Add(("Near", from, Pressed(from, 1500)));
                if (i % 2 == 0) pairs.Add(("Same corner", from, Pressed(from, 150)));
                // Around a gate, standing or not.
                Vec2 gate = CrossroadsMap.Gates[i % 4].Footprint.Center;
                pairs.Add(("Gate", Pressed(gate, 3500), i % 3 == 0 ? to : Pressed(gate, 3500)));
            }

            var over = new List<string>();
            var walk = new List<Vec2>();
            var mirrored = new List<Vec2>();
            foreach (var group in pairs.GroupBy(p => p.Name))
            {
                double worst = 0, sum = 0;
                int work = 0;
                string where = "";
                foreach (var (_, from, to) in group)
                {
                    var (length, end) = Walk(finder, MapSide.West, from, to, grid);
                    work = Math.Max(work, finder.LastWork);
                    finder.Find(MapSide.West, from, to, walk);
                    mirroredFinder.Find(MapSide.East, Flip(from), Flip(to), mirrored);
                    Assert.Equal(walk.Select(Flip), mirrored);

                    double real = slow.Length(from, end, length), excess = length - real;
                    Assert.True(excess > -0.01, $"{from} to {end}: walked {length:F3}, shortest {real:F3}");
                    if (real == 0) continue;
                    sum += excess / real;
                    string line = $"{from} to {end}: walked {length:F1} mm, shortest {real:F1} mm, {excess / real:P2} over";
                    if (excess / real > worst) (worst, where) = (excess / real, line);
                    if (excess / real > 0.01) over.Add(line);
                }
                _output.WriteLine($"{radius} mm, gates down: {fallen}, {group.Key}, {group.Count()} walks: worst {worst:P2}, average {sum / group.Count():P3}, "
                    + $"at most {work} looked at. {where}");
                // Minions come closer to the corners and so see more of them. Like the counts in PathTests.Fast_enough_for_six_heroes.
                Assert.InRange(work, 1, radius == 500 ? 60_000 : 80_000);
            }
            Assert.True(over.Count == 0, $"{over.Count} walks are more than 1% too long, such as\n{string.Join("\n", over.Take(12))}");
        }

        private static Vec2 Flip(Vec2 point) => new Vec2(-point.X, point.Y);

        /// <summary>The same gates, seen by the other team.</summary>
        private static FallenGates Swap(FallenGates gates) => (FallenGates)(((int)gates & 3) << 2 | (int)gates >> 2);

        [Fact]
        public void The_way_through_camp_1_is_found()
        {
            // The case that started this: 78.7 m by road, when the way through camp 1 is 73.06 m by the slow method.
            var (length, end) = Walk(new PathFinder(Grid), MapSide.West, CrossroadsMap.Fountains[0].Center, new Vec2(0, 26_000));
            _output.WriteLine($"Fountain to (0, 26): {length / 1000:F2} m");
            Assert.Equal(new Vec2(0, 26_000), end);
            Assert.InRange(length, 73_000, 73_800);
        }

        [Fact]
        public void North_and_south_agree()
        {
            var finder = new PathFinder(Grid);
            for (int team = 0; team < 2; team++)
            {
                MapSide side = team == 0 ? MapSide.West : MapSide.East;
                double Length(int camp) => Walk(finder, side, CrossroadsMap.Fountains[team].Center, CrossroadsMap.Camps[team * 3 + camp - 1].Home).Length;
                double north = Length(1), south = Length(3);
                _output.WriteLine($"{side}: camp 1 is {north / 1000:F3} m from the fountain, camp 3 is {south / 1000:F3} m");
                Assert.InRange(north / south, 0.99, 1.01);
            }
        }
    }
}
