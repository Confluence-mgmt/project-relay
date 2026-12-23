using Relay.Sim;
using Xunit.Abstractions;

namespace Relay.Content.Tests
{
    public class MapTests
    {
        private const int HeroRadius = 500, MinionRadius = 350;
        private static readonly NavGrid Grid = CrossroadsMap.Grid(HeroRadius, FallenGates.None);

        private readonly ITestOutputHelper _output;

        public MapTests(ITestOutputHelper output) => _output = output;

        private static Vec2 M(double x, double y) => new Vec2((int)(x * 1000), (int)(y * 1000));
        private static Vec2 Flip(Vec2 p) => new Vec2(-p.X, p.Y);
        private static MapRect Flip(MapRect r) => new MapRect(new Vec2(-r.NorthEast.X, r.SouthWest.Y), new Vec2(-r.SouthWest.X, r.NorthEast.Y));
        private static double Distance(Vec2 a, Vec2 b) => Math.Sqrt((b - a).LengthSquared);

        /// <summary>The route itself, start included, and its length in millimetres.</summary>
        private static (PathResult Result, List<Vec2> Points, double Length) Walk(NavGrid grid, MapSide side, Vec2 from, Vec2 to)
        {
            var points = new List<Vec2>();
            PathResult result = new PathFinder(grid).Find(side, from, to, points);
            points.Insert(0, from);
            return (result, points, points.Zip(points.Skip(1), Distance).Sum());
        }

        [Fact]
        public void East_mirrors_west()
        {
            foreach (FallenGates fallen in new[] { FallenGates.None, FallenGates.All })
            {
                bool[] ground = CrossroadsMap.Ground(fallen);
                Assert.Equal(CrossroadsMap.GridWidth * CrossroadsMap.GridHeight, ground.Length);
                for (int row = 0; row < CrossroadsMap.GridHeight; row++)
                    for (int column = 0; column < CrossroadsMap.GridWidth / 2; column++)
                        Assert.Equal(ground[row * CrossroadsMap.GridWidth + column], ground[(row + 1) * CrossroadsMap.GridWidth - 1 - column]);
            }
            Assert.Equal(-Grid.Origin.X * 2, Grid.Width * NavGrid.CellMm);

            for (int seat = 0; seat < 3; seat++) Assert.Equal(Flip(CrossroadsMap.Spawns[seat]), CrossroadsMap.Spawns[seat + 3]);
            Assert.Equal(Flip(CrossroadsMap.Cores[0].Center), CrossroadsMap.Cores[1].Center);
            Assert.Equal(Flip(CrossroadsMap.Fountains[0].Center), CrossroadsMap.Fountains[1].Center);
            for (int i = 0; i < 2; i++)
            {
                MapGate west = CrossroadsMap.Gates[i], east = CrossroadsMap.Gates[i + 2];
                Assert.Equal((Team.Blue, Team.Red, west.Lane), (west.Team, east.Team, east.Lane));
                Assert.Equal(Flip(west.Footprint.Center), east.Footprint.Center);
                Assert.Equal(Flip(CrossroadsMap.SightWalls[i]), CrossroadsMap.SightWalls[i + 2]);
                Assert.Equal(Flip(CrossroadsMap.Brush[i]), CrossroadsMap.Brush[i + 2]);
                Assert.Equal(Flip(CrossroadsMap.PitEntrances[i]), CrossroadsMap.PitEntrances[i + 2]);
            }
            for (int i = 0; i < 3; i++)
            {
                MapCamp west = CrossroadsMap.Camps[i], east = CrossroadsMap.Camps[i + 3];
                Assert.Equal((Team.Blue, Team.Red, west.Number), (west.Half, east.Half, east.Number));
                Assert.Equal(Flip(west.Home), east.Home);
            }
            foreach (Lane lane in new[] { Lane.Upper, Lane.Lower })
                Assert.Equal(CrossroadsMap.Road(lane).Points.Reverse().Select(Flip), CrossroadsMap.Road(lane).Points);
        }

        [Fact]
        public void Numbers_are_section_06()
        {
            Assert.Equal(new[] { M(-68, 2), M(-68, 0), M(-68, -2) }, CrossroadsMap.Spawns.Take(3));
            Assert.Equal((M(-62, 0), 3000), (CrossroadsMap.Cores[0].Center, CrossroadsMap.Cores[0].RadiusMm));
            Assert.Equal((M(-68, 0), 4000), (CrossroadsMap.Fountains[0].Center, CrossroadsMap.Fountains[0].RadiusMm));
            Assert.Equal(new[] { M(-62, 0), M(-46, 26), M(0, 26), M(46, 26), M(62, 0) }, CrossroadsMap.Road(Lane.Upper).Points);
            Assert.Equal(new[] { M(-62, 0), M(-46, -26), M(0, -26), M(46, -26), M(62, 0) }, CrossroadsMap.Road(Lane.Lower).Points);
            Assert.All(new[] { Lane.Upper, Lane.Lower }, lane => Assert.Equal(8000, CrossroadsMap.Road(lane).WidthMm));
            Assert.Equal(new[] { M(-46, 26), M(-46, -26) }, CrossroadsMap.Gates.Take(2).Select(g => g.Footprint.Center));
            Assert.All(CrossroadsMap.Gates, g => Assert.Equal(2000, g.Footprint.RadiusMm));
            Assert.Equal(new[] { M(-27, 13), M(-39, 0), M(-27, -13) }, CrossroadsMap.Camps.Take(3).Select(c => c.Home));
            Assert.Equal(new[] { 1, 2, 3 }, CrossroadsMap.Camps.Take(3).Select(c => c.Number));
            Assert.Equal((5000, 7000), (MapCamp.ClearingRadiusMm, MapCamp.LeashRadiusMm));
            Assert.Equal((M(0, 0), 9000), (CrossroadsMap.Pit.Center, CrossroadsMap.Pit.RadiusMm));
            Assert.Equal(new[] { M(-7, 6), M(-7, -6), M(7, 6), M(7, -6) }, CrossroadsMap.PitEntrances);
            Assert.Equal(new[] { new MapRect(M(-22, 12), M(-18, 14.5)), new MapRect(M(-22, -14.5), M(-18, -12)) }, CrossroadsMap.Brush.Take(2)); // T-096, not section 06
            Assert.Equal(new[] { new MapRect(M(-25, 4.5), M(-17, 7.5)), new MapRect(M(-25, -7.5), M(-17, -4.5)) }, CrossroadsMap.SightWalls.Take(2));

            // The simulation places heroes from its own copy of the spawns.
            var world = new WorldState(1, Enumerable.Repeat(HeroDef.Jinwoo, 6).ToArray());
            Assert.Equal(world.Heroes.Select(h => h.Position), CrossroadsMap.Spawns);
        }

        private static IEnumerable<Vec2> StandingRoom(Func<Vec2, bool> isWanted)
        {
            for (int x = -72_000; x <= 72_000; x += 250)
                for (int y = -40_000; y <= 40_000; y += 250)
                    if (isWanted(new Vec2(x, y)) && Grid.Fits(new Vec2(x, y))) yield return new Vec2(x, y);
        }

        /// <summary>docs/design/BRUSH.md: a place to surprise someone, and not one to shoot from.</summary>
        [Fact]
        public void Nobody_shoots_into_a_lane_from_brush()
        {
            // The longest basic of all heroes. A new one belongs here too.
            int reach = new[] { JinwooKit.Hero, BraumKit.Hero, KiteKit.Hero }.Max(h => h.Basic.RangeMm);
            Assert.Equal(7_000, reach);
            var roads = StandingRoom(p => CrossroadsMap.Road(Lane.Upper).Contains(p) || CrossroadsMap.Road(Lane.Lower).Contains(p)).ToArray();
            Assert.Equal(4, CrossroadsMap.Brush.Count);
            foreach (var patch in CrossroadsMap.Brush)
            {
                var inside = StandingRoom(patch.Contains).ToArray();
                double nearest = inside.Min(p => roads.Min(r => Distance(p, r)));
                _output.WriteLine($"room for {inside.Length} squares, {nearest} mm from the road");
                Assert.InRange(nearest, reach + 750, 9_000);
                Assert.True(inside.Length >= 50); // it can be stood in

                // Whoever waits in it is not seen from anywhere on a lane or in the pit, and has two ways on: to the lane, and to the pit.
                Vec2 middle = inside.MinBy(p => Distance(p, inside[inside.Length / 2]));
                Assert.All(roads.Append(CrossroadsMap.Pit.Center), r => Assert.False(CrossroadsMap.Sight.CanSee(new Viewer(r, Vision.HeroRadiusMm), middle, false)));
                int west = Math.Sign(-middle.X), up = Math.Sign(middle.Y);
                Assert.InRange(Walk(Grid, MapSide.West, middle, new Vec2(-12_000 * west, 22_250 * up)).Length, 10_000, 14_000); // two and a half seconds
                Assert.InRange(Walk(Grid, MapSide.West, middle, new Vec2(-7_000 * west, 6_000 * up)).Length, 10_000, 17_000);
            }
        }

        /// <summary>Section 06 and 32 again, drawn separately with decimals. Every cell must agree.</summary>
        [Fact]
        public void Ground_is_the_union_in_section_06()
        {
            bool[] ground = CrossroadsMap.Ground(FallenGates.None), opened = CrossroadsMap.Ground(FallenGates.BlueUpper | FallenGates.RedLower);
            for (int i = 0; i < ground.Length; i++)
            {
                double realX = (i % CrossroadsMap.GridWidth + 0.5) / 4 - 72, realY = (i / CrossroadsMap.GridWidth + 0.5) / 4 - 40;
                double x = -Math.Abs(realX), y = Math.Abs(realY); // the lower half is the upper half turned over
                bool Disc(double cx, double cy, double r) => (x - cx) * (x - cx) + (y - cy) * (y - cy) <= r * r;
                bool Path(double wide, params double[] p)
                {
                    for (int n = 0; n + 3 < p.Length; n += 2)
                    {
                        double dx = p[n + 2] - p[n], dy = p[n + 3] - p[n + 1];
                        double t = Math.Clamp(((x - p[n]) * dx + (y - p[n + 1]) * dy) / (dx * dx + dy * dy), 0, 1);
                        if (Disc(p[n] + t * dx, p[n + 1] + t * dy, wide / 2)) return true;
                    }
                    return false;
                }
                bool open = Path(8, -62, 0, -46, 26, 0, 26) || Disc(-62, 0, 11) || Disc(-27, 13, 5) || Disc(-39, 0, 5) || Disc(0, 0, 9)
                    || Path(5, -27, 13, -39, 0) || Path(5, -62, 0, -39, 0, 0, 0) || Path(5, -46, 26, -27, 13, -15, 19, -9, 26)
                    || Path(5, -27, 13, -7, 6) || Path(5, -68, 0, -27, 13);
                bool solid = (Math.Abs(x + 21) <= 4 && Math.Abs(y - 6) <= 1.5) || Disc(-62, 0, 3);
                bool gate = Disc(-46, 26, 2), fell = realX * realY < 0; // blue upper is north-west, red lower south-east
                Assert.True(ground[i] == (open && !solid && !gate), $"({realX}, {realY})");
                Assert.True(opened[i] == (open && !solid && (!gate || fell)), $"({realX}, {realY}) with two gates down");
            }
        }

        [Fact]
        public void T01_everything_is_reachable()
        {
            Assert.Equal((6, 6, 4, 2), (CrossroadsMap.Spawns.Count, CrossroadsMap.Camps.Count, CrossroadsMap.Gates.Count, CrossroadsMap.Cores.Count));

            for (int seat = 0; seat < 6; seat++)
            {
                MapSide side = seat < 3 ? MapSide.West : MapSide.East;
                Vec2 spawn = CrossroadsMap.Spawns[seat];
                Assert.True(Grid.Fits(spawn));
                foreach (Vec2 open in CrossroadsMap.Camps.Select(c => c.Home).Append(CrossroadsMap.Pit.Center).Concat(CrossroadsMap.PitEntrances))
                {
                    var (result, points, _) = Walk(Grid, side, spawn, open);
                    Assert.Equal((PathResult.Goal, open), (result, points[^1]));
                    for (int i = 1; i < points.Count; i++) Assert.True(Grid.FitsAlong(points[i - 1], points[i]));
                }
                foreach (MapDisc solid in CrossroadsMap.Gates.Select(g => g.Footprint).Concat(CrossroadsMap.Cores))
                {
                    // It cannot be stood on, so the walk ends beside it, close enough for the shortest reach (Vex, 1.9 m).
                    var (result, points, _) = Walk(Grid, side, spawn, solid.Center);
                    Assert.Equal(PathResult.NearestToGoal, result);
                    Assert.InRange(Distance(points[^1], solid.Center) - solid.RadiusMm, 0, 1000);
                }
            }

            // Both roads, walked from end to end along the centre line, for heroes and for minions.
            foreach (int radius in new[] { HeroRadius, MinionRadius })
            {
                NavGrid allDown = CrossroadsMap.Grid(radius, FallenGates.All);
                foreach (Lane lane in new[] { Lane.Upper, Lane.Lower })
                {
                    var road = CrossroadsMap.Road(lane).Points;
                    foreach (int end in new[] { -1, 1 }) // from halfway between core and gate
                        Assert.True(allDown.FitsAlong(new Vec2(end * 54_000, road[1].Y / 2), new Vec2(end * 46_000, road[1].Y)));
                    for (int i = 1; i < road.Count - 2; i++) Assert.True(allDown.FitsAlong(road[i], road[i + 1]));
                }
            }
        }

        [Fact]
        public void Structures_block_with_a_way_around()
        {
            foreach (MapDisc solid in CrossroadsMap.Gates.Select(g => g.Footprint).Concat(CrossroadsMap.Cores))
            {
                int reach = solid.RadiusMm - NavGrid.CellMm;
                for (int x = -reach; x <= reach; x += 125)
                    for (int y = -reach; y <= reach; y += 125)
                        if ((long)x * x + (long)y * y <= (long)reach * reach) Assert.False(Grid.IsGround(Grid.CellAt(solid.Center + new Vec2(x, y), MapSide.West)));
            }

            NavGrid minions = CrossroadsMap.Grid(MinionRadius, FallenGates.None);
            foreach (MapGate gate in CrossroadsMap.Gates)
            {
                // From the road on one side of the gate to the road on the other.
                Vec2 center = gate.Footprint.Center;
                int inward = center.X < 0 ? 1 : -1, up = Math.Sign(center.Y);
                Vec2 baseSide = center + new Vec2(-3200 * inward, -5200 * up), roadSide = center + new Vec2(6000 * inward, 0);
                MapSide side = MapSides.Of(gate.Team);
                Assert.False(Grid.FitsAlong(baseSide, center));
                var (result, points, length) = Walk(Grid, side, baseSide, roadSide);
                Assert.Equal(PathResult.Goal, result);
                Assert.InRange(length, Distance(baseSide, roadSide), 14_000);
                for (int i = 1; i < points.Count; i++) Assert.True(Grid.FitsAlong(points[i - 1], points[i]));

                // There is room all the way round, so a wave can split 2.75 m to both sides (section 32).
                foreach (var (x, y) in new[] { (2750, 0), (2200, 1650), (1650, 2200), (0, 2750) })
                    foreach (int signX in new[] { -1, 1 })
                        foreach (int signY in new[] { -1, 1 })
                            Assert.True(minions.Fits(center + new Vec2(x * signX, y * signY)), $"{gate.Team} {gate.Lane} at {x * signX}, {y * signY}");

                // Once it has fallen, the way is straight through. The other gates still stand.
                NavGrid after = CrossroadsMap.Grid(HeroRadius, gate.Flag);
                Assert.True(after.Fits(center));
                Assert.All(CrossroadsMap.Gates.Where(g => g.Flag != gate.Flag), g => Assert.False(after.Fits(g.Footprint.Center)));
            }
        }

        [Fact]
        public void Reference_distances()
        {
            var legs = new[] { (Name: "Fountain to camp 1", Section38: 43.0, Budget: 10.0), (Name: "Camp 1 to camp 2", Section38: 17.7, Budget: 5.0) };
            var stops = new Vec2[2][];
            for (int team = 0; team < 2; team++)
                stops[team] = new[] { CrossroadsMap.Fountains[team].Center, CrossroadsMap.Camps[team * 3].Home, CrossroadsMap.Camps[team * 3 + 1].Home };
            for (int leg = 0; leg < 2; leg++)
            {
                double straight = Distance(stops[0][leg], stops[0][leg + 1]) / 1000;
                double blue = Walk(Grid, MapSide.West, stops[0][leg], stops[0][leg + 1]).Length / 1000;
                double red = Walk(Grid, MapSide.East, stops[1][leg], stops[1][leg + 1]).Length / 1000;
                _output.WriteLine($"{legs[leg].Name}: blue {blue:F2} m, red {red:F2} m, {blue / 5:F2} s at 5 m/s. "
                    + $"Section 38: {legs[leg].Section38:F1} m straight ({straight:F2} m from the coordinates).");
                Assert.Equal(blue, red);
                Assert.Equal(legs[leg].Section38, straight, 0.05);
                Assert.True(blue >= straight - 0.001);
                Assert.True(blue / 5 < legs[leg].Budget, "Section 06 allows 10 s for the first camp and 5 s between camps.");
            }
        }
    }
}
