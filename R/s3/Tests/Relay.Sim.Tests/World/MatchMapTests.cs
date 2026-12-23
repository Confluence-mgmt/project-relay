using Relay.Sim.Tests.Movement;
using Xunit.Abstractions;

namespace Relay.Sim.Tests.World
{
    /// <summary>The rest of MatchMapTests is in Relay.Content.Tests, because it needs the real gates.</summary>
    public class MatchMapTests
    {
        private readonly ITestOutputHelper _output;

        public MatchMapTests(ITestOutputHelper output) => _output = output;

        [Fact]
        public void Shots_look_only_along_their_path()
        {
            NavGrid real = RealMap.Grid;
            var random = new Random(45);
            int stopped = 0, most = 0;
            long looked = 0, before = 0;
            for (int i = 0; i < 10_000; i++)
            {
                // Mostly one tick of a shot on the real map, some far longer ones, and small grids where the outer edge matters.
                NavGrid grid = i % 4 == 0 ? Grids.Random(random, 12, 9, 500, 25, 1) : real;
                int reach = i % 500 == 1 ? 60_000 : i % 10 == 1 ? 6_000 : 900;
                Vec2 size = new Vec2(grid.Width * 250, grid.Height * 250);
                Vec2 from = grid.Origin + new Vec2(random.Next(-300, size.X + 300), random.Next(-300, size.Y + 300));
                Vec2 way = new Vec2(random.Next(-reach, reach + 1), random.Next(-reach, reach + 1));
                // Lines along and through the edges and corners of squares are where a square is easily missed.
                if (i % 3 == 0) from = grid.Origin + new Vec2(random.Next(0, grid.Width + 1) * 250, random.Next(0, grid.Height + 1) * 250);
                if (i % 5 == 0) way = new Vec2(way.X, 0);
                if (i % 7 == 0) way = new Vec2(0, way.Y);
                if (i % 11 == 0) way = new Vec2(way.X, random.Next(2) == 0 ? way.X : -way.X);
                Vec2 to = from + way;

                bool stops = grid.FirstSolid(from, to, out ImpactTime time, out int squares);
                Assert.True((AllInTheBox(grid, from, to, out ImpactTime expected, out int box), expected) == (stops, time), $"{from} to {to}: {stops} {time}, expected {expected}");
                Assert.True(squares <= (Math.Abs(way.X) + 3 * Math.Abs(way.Y)) / 250 + 7, $"{from} to {to}: looked at {squares}");
                if (stops) stopped++;
                looked += squares;
                before += box;
                most = Math.Max(most, squares);
            }
            _output.WriteLine($"{stopped} of 10,000 stopped. Looked at {looked} squares, {before} when all squares in the box count. At most {most} for one shot.");
            Assert.InRange(stopped, 2_000, 9_000);
            Assert.True(looked * 5 < before);

            // From corner to corner over open ground, the worst there can be.
            var ground = new bool[576 * 320];
            Array.Fill(ground, true);
            var open = new NavGrid(new Vec2(-72_000, -40_000), 576, 320, ground, 500);
            Assert.False(open.FirstSolid(new Vec2(-72_000, -40_000), new Vec2(72_000, 40_000), out _, out int across));
            Assert.InRange(across, 576, 1_600);
        }

        /// <summary>How it was before T-045: every square in the box around the way, one by one.</summary>
        private static bool AllInTheBox(NavGrid grid, Vec2 from, Vec2 to, out ImpactTime time, out int looked)
        {
            time = default;
            looked = 0;
            bool stops = false;
            int first = int.MaxValue;
            int Column(int x) => Math.Clamp((x - grid.Origin.X) / 250, 0, grid.Width - 1);
            int Row(int y) => Math.Clamp((y - grid.Origin.Y) / 250, 0, grid.Height - 1);
            for (int row = Row(Math.Min(from.Y, to.Y) - 1); row <= Row(Math.Max(from.Y, to.Y)); row++)
            {
                for (int column = Column(Math.Min(from.X, to.X) - 1); column <= Column(Math.Max(from.X, to.X)); column++)
                {
                    looked++;
                    int cell = row * grid.Width + column;
                    if (grid.IsGround(cell)) continue;
                    Vec2 square = grid.CenterOf(cell);
                    long enter = 0, enterOf = 1, leave = 1, leaveOf = 1; // the part of the way inside the square, as two fractions
                    if (!Narrow(from.X - square.X, to.X - from.X) || !Narrow(from.Y - square.Y, to.Y - from.Y)) continue;
                    if (enter * leaveOf > leave * enterOf) continue;
                    stops = true;
                    first = Math.Min(first, (int)(enter * ImpactTime.Denominator / enterOf));

                    bool Narrow(long start, long move)
                    {
                        if (move < 0) (start, move) = (-start, -move);
                        long near = -125 - start, far = 125 - start;
                        if (move == 0) return near <= 0 && far >= 0;
                        if (near * enterOf > enter * move) (enter, enterOf) = (near, move);
                        if (far * leaveOf < leave * move) (leave, leaveOf) = (far, move);
                        return true;
                    }
                }
            }
            // Only the simulation can make a time, so take one from a sweep that hits at the same step.
            if (stops) time = TimeOf(first);
            return stops;
        }

        private static ImpactTime TimeOf(int step)
        {
            Assert.True(Sweep.TryHit(default, new Vec2(ImpactTime.Denominator, 0), new Vec2(step, 0), 0, out ImpactTime time));
            Assert.Equal(step, time.Numerator);
            return time;
        }

        [Fact]
        public void Made_only_when_asked()
        {
            var made = new List<string>();
            MatchMap map = Room(made);
            Assert.Empty(made);
            Assert.Equal(4, map.StateCount);

            // A match only needs its own heroes, and only while all gates stand.
            var match = Start(map);
            match.Step(Array.Empty<StampedCommand>());
            Assert.Equal(new[] { "all standing for 500" }, made);
            _ = Start(map);
            Assert.Single(made);

            // Forgetting to make them all is slow, not wrong.
            match.World.DropGates(2);
            Assert.True(match.Step(Array.Empty<StampedCommand>()).Terrain.FitsAlong(new Vec2(-3_000, -3_000), new Vec2(3_000, -3_000), 500));
            Assert.Equal(new[] { "all standing for 500", "ground after 2" }, made);

            // From many threads at once each one is still made once, and all matches go on the same way.
            made.Clear();
            map = Room(made);
            var sums = new ulong[8];
            Parallel.For(0, sums.Length, new ParallelOptions { MaxDegreeOfParallelism = sums.Length }, i =>
            {
                if (i % 4 == 3) map.MakeAll();
                sums[i] = Play(map);
            });
            map.MakeAll();
            Assert.All(sums, sum => Assert.Equal(sums[0], sum));
            Assert.Equal(new[] { "all standing for 350", "all standing for 500", "ground after 1", "ground after 1", "ground after 2", "ground after 2", "ground after 3", "ground after 3" }, made.Order());
            foreach (int radius in new[] { 500, 350 })
                for (int fallen = 0; fallen < 4; fallen++) Assert.Equal(radius, map.GridOf(radius, fallen).BodyRadiusMm);
            Assert.Throws<ArgumentException>(() => map.GridOf(400, 0));

            Assert.Throws<ArgumentException>(() => new MatchMap(RealMap.Sight, 1, _ => RealMap.Grid, _ => Array.Empty<bool>()));
            Assert.Throws<ArgumentException>(() => new MatchMap(RealMap.Sight, 1, _ => RealMap.Grid, _ => Array.Empty<bool>(), 500, 500));
            Assert.Throws<ArgumentOutOfRangeException>(() => new MatchMap(RealMap.Sight, 9, _ => RealMap.Grid, _ => Array.Empty<bool>(), 500));

            static Simulation Start(MatchMap map)
            {
                var world = TestWorlds.New();
                foreach (var hero in world.Heroes) hero.Position = new Vec2(-7_000 + 1_100 * hero.Seat, 0);
                return new Simulation(world, map);
            }

            // Everyone walks to the other side of the wall while the gates fall.
            static ulong Play(MatchMap map)
            {
                var match = Start(map);
                for (int tick = 0; tick < 90; tick++)
                {
                    if (tick == 20) match.World.DropGates(1);
                    if (tick == 30) match.World.DropGates(2);
                    match.Step(tick != 5 ? Array.Empty<StampedCommand>() : Enumerable.Range(0, 6)
                        .Select(seat => new StampedCommand(5, new Command(seat, 1, 0, Verb.Move, EntityIds.None, 6_000, seat * 800 - 2_000))).ToArray());
                }
                return TestWorlds.Checksum(match.World);
            }
        }

        /// <summary>A room of 16 by 12 metres with a wall down the middle, open at its north end, with a gate north and south.</summary>
        private static MatchMap Room(List<string> made)
        {
            const int width = 64, height = 48;
            bool[] Ground(int fallen)
            {
                var ground = new bool[width * height];
                for (int cell = 0; cell < ground.Length; cell++)
                {
                    int x = cell % width * 250 - 7_875, y = cell / width * 250 - 5_875;
                    bool open = (fallen & 1) != 0 && Math.Abs(y - 1_500) < 1_000 || (fallen & 2) != 0 && Math.Abs(y + 3_000) < 1_000;
                    ground[cell] = Math.Abs(x) > 1_000 || y > 4_000 || open;
                }
                return ground;
            }
            return new MatchMap(RealMap.Sight, 2,
                radius => { Note($"all standing for {radius}"); return new NavGrid(new Vec2(-8_000, -6_000), width, height, Ground(0), radius); },
                fallen => { Note($"ground after {fallen}"); return Ground(fallen); }, 500, 350);

            void Note(string what)
            {
                lock (made) made.Add(what);
            }
        }
    }
}
