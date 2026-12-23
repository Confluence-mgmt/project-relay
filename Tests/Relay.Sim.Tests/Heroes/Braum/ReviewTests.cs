using System.Diagnostics;
using Relay.Sim.Tests.World;
using Relay.Sim.Tests.Movement;
using Xunit.Abstractions;

namespace Relay.Sim.Tests.Heroes.Braum
{
    public class ReviewTests
    {
        private readonly ITestOutputHelper _o;
        public ReviewTests(ITestOutputHelper o) => _o = o;
        private sealed class Ground
        {
            private readonly PathFinder _finder = new PathFinder(RealMap.Grid);
            public bool FitsAlong(Vec2 a, Vec2 b, int r) => RealMap.Grid.FitsAlong(a, b);
            public bool FindRoute(MapSide side, Vec2 a, Vec2 b, int r, List<Vec2> way) => _finder.Find(side, a, b, way) != PathResult.NoRoute;
        }

        private static Vec2 At(int x, int y) => new Vec2(x, y);
        private static HeroDef Quick(HeroDef of, int cd = 200) => new HeroDef(of.MaxHp, of.SpeedMmPerSec, of.RadiusMm, of.Basic, of.Q, of.W, of.E,
            new AbilityDef(cd, 22, wall: BraumKit.Practice.R!.Wall));

        private static long LengthOf(NavGrid grid, Vec2 a, Vec2 b)
        {
            if (!grid.Fits(a)) return -2;
            var way = new List<Vec2>();
            if (new PathFinder(grid).Find(MapSide.West, a, b, way) == PathResult.NoRoute) return -1;
            long len = 0; var at = a; foreach (var p in way) { len += (p - at).Length; at = p; }
            return (at - b).Length > 700 ? -1 : len;
        }
        private static string Detour(Rampart wall, Vec2 a, Vec2 b)
        {
            var g = RealMap.Grid;
            var ground = Enumerable.Range(0, g.CellCount).Select(c => g.IsGround(c) && !wall.Overlaps(g.CenterOf(c), g.CenterOf(c), 180)).ToArray();
            return $"by foot {LengthOf(g, a, b)}, with the wall {LengthOf(new NavGrid(g.Origin, g.Width, g.Height, ground, 500), a, b)}";
        }

        // Two walls on one long winding route: how long does he stand still?
        [Fact]
        public void Far_wall_on_the_same_route()
        {
            var map = TestField.Map; var terr = new Ground();
            int cases = 0, worse = 0, stuckBoth = 0, turnStuck = 0, turnCases = 0, twoStill = 0; ulong hash = 17; double msAll = 0; int steps = 0; double worstMs = 0;
            var rnd = new Random(1);
            for (int n = 0; n < 300 && cases < 60; n++)
            {
                Vec2 a = At(rnd.Next(-45_000, 45_000), rnd.Next(-30_000, 30_000)), b = At(rnd.Next(-45_000, 45_000), rnd.Next(-30_000, 30_000));
                if (!terr.FitsAlong(a, a, 500) || !terr.FitsAlong(b, b, 500)) continue;
                var route = new List<Vec2>();
                if (!terr.FindRoute(MapSide.West, a, b, 500, route) || route.Count < 4) continue;
                if ((route[0] - a).Length < 9_000 || (route[^1] - route[^2]).Length < 4_000) continue;
                Rampart Over(Vec2 p, Vec2 q, int off) { var d = Direction.From(q - p); return new Rampart(Team.Blue, 0, 0, p + d.Offset(off), d, 5_000, 500, 0, 5_000); }
                var near = Over(a, route[0], 4_000); var far = Over(route[^2], route[^1], (int)(route[^1] - route[^2]).Length / 2);
                (int still, int min) Run(params Rampart[] walls)
                {
                    var world = new WorldState(1, Enumerable.Repeat(BraumKit.Practice, 6).ToArray());
                    for (int s = 1; s < 6; s++) world.Heroes[s].Position = At(-40_000 + s * 1_200, -26_000);
                    world.Heroes[0].Position = a;
                    var idle = new IdleStages();
                    var sim = new Simulation(world, new StageSet { Lanes = idle, Camps = idle, Economy = idle, Smith = idle, Ending = idle }, map, field: TestField.Crossroads);
                    world.SetRamparts(walls);
                    int still = 0;
                    var positions = new List<Vec2>();
                    for (int t = 0; t < 90; t++)
                    {
                        var before = world.Heroes[0].Position;
                        var w = Stopwatch.StartNew();
                        sim.Step(t == 0 ? new[] { new StampedCommand(0, new Command(0, 1, 0, Verb.Move, EntityIds.None, b.X, b.Y)) } : Array.Empty<StampedCommand>());
                        if (t > 2) { double e = w.Elapsed.TotalMilliseconds; msAll += e; steps++; worstMs = Math.Max(worstMs, e); }
                        unchecked { hash = hash * 1000003 + (ulong)world.Heroes[0].Position.X * 31 + (ulong)world.Heroes[0].Position.Y; }
                        if ((world.Heroes[0].Position - before).Length < 20) still++;
                    }
                    _o.WriteLine($"END {n:D3} {walls.Length} {walls[0].Aim.X} {world.Heroes[0].Position.X} {world.Heroes[0].Position.Y}"); return (still, 0);
                }
                var one = Run(near); var two = Run(near, far);
                cases++;
                twoStill += two.still;
                // walls on every barred stretch at once, and one right on the first turn at three angles
                var every = new List<Rampart> { near }; for (int i = 1; i < route.Count && every.Count < 6; i++) if ((route[i] - route[i - 1]).Length > 1_500) every.Add(Over(route[i - 1], route[i], (int)(route[i] - route[i - 1]).Length / 2));
                var all = Run(every.ToArray());
                if (all.still > one.still + 15) _o.WriteLine($"ALL from {a} to {b}: one {one.still}, {every.Count} walls {all.still}");
                foreach (var d in new[] { At(1, 0), At(1, 1), At(0, 1), At(-1, 1) })
                {
                    turnCases++;
                    var on = Run(new Rampart(Team.Blue, 0, 0, route[0], Direction.From(d), 5_000, 500, 0, 5_000));
                    if (on.still > 15) { turnStuck++; if (turnStuck < 9) _o.WriteLine($"TURN from {a} to {b}, wall on {route[0]} across {d}: stands {on.still}, {Detour(new Rampart(Team.Blue, 0, 0, route[0], Direction.From(d), 5_000, 500, 0, 5_000), a, b)}"); }
                }
                if (two.still > one.still + 15) { worse++; if (worse < 5) _o.WriteLine($"from {a} to {b}: stands {one.still} ticks of 90 with the near wall, {two.still} when another is {(far.Place - a).Length / 1000} m away"); }
                if (one.still > 30) { stuckBoth++; _o.WriteLine($"ALL shut? {n:D3} {a} stands {one.still}: {Detour(near, a, b)}; to the first turn {Detour(near, a, route[0])}; wall {near.Place} along {near.Along.X},{near.Along.Y}, turns {string.Join(" ", route.Take(3))}"); }
            }
            _o.WriteLine($"FAR cases {cases}, worse with a far wall {worse}, stuck with one {stuckBoth}, on a turn {turnStuck} of {turnCases}, two walls still {twoStill}, {msAll / steps:F3} ms, worst {worstMs:F1}, walk hash {hash:x}");
        }

        // One wall that stands for its real 2.5 s, 4 m ahead on many routes: does he lose more than the way around costs?
        [Fact]
        public void Far_one_wall()
        {
            var terr = new Ground(); var rnd = new Random(11);
            int cases = 0, short_ = 0, stood = 0, lost = 0;
            for (int n = 0; n < 900 && cases < 200; n++)
            {
                Vec2 a = At(rnd.Next(-45_000, 45_000), rnd.Next(-30_000, 30_000)), b = At(rnd.Next(-45_000, 45_000), rnd.Next(-30_000, 30_000));
                if (!terr.FitsAlong(a, a, 500) || !terr.FitsAlong(b, b, 500)) continue;
                var route = new List<Vec2>();
                if (!terr.FindRoute(MapSide.West, a, b, 500, route) || (route[0] - a).Length < 5_000) continue;
                var d = Direction.From(route[0] - a);
                var wall = new Rampart(Team.Blue, 0, 0, a + d.Offset(4_000), d, 5_000, 500, 0, 75);
                cases++;
                var g = RealMap.Grid;
                var ground = Enumerable.Range(0, g.CellCount).Select(c => g.IsGround(c) && !wall.Overlaps(g.CenterOf(c), g.CenterOf(c), 180)).ToArray();
                long free = LengthOf(g, a, b), around = LengthOf(new NavGrid(g.Origin, g.Width, g.Height, ground, 500), a, b);
                if (around < 0 || around - free > 4_000) continue;
                short_++;
                var world = new WorldState(1, Enumerable.Repeat(BraumKit.Practice, 6).ToArray());
                for (int s = 1; s < 6; s++) world.Heroes[s].Position = At(-40_000 + s * 1_200, -26_000);
                world.Heroes[0].Position = a;
                var idle = new IdleStages();
                var sim = new Simulation(world, new StageSet { Lanes = idle, Camps = idle, Economy = idle, Smith = idle, Ending = idle }, TestField.Map, field: TestField.Crossroads);
                world.SetRamparts(new[] { wall });
                int still = 0;
                for (int t = 0; t < 75; t++)
                {
                    var p = world.Heroes[0].Position;
                    sim.Step(t == 0 ? new[] { new StampedCommand(0, new Command(0, 1, 0, Verb.Move, EntityIds.None, b.X, b.Y)) } : Array.Empty<StampedCommand>());
                    if ((world.Heroes[0].Position - p).Length < 20) still++;
                }
                if (still > 15) { stood++; lost += still; if (stood < 9) _o.WriteLine($"ALL ONE from {a} to {b}: detour {around - free} mm, stands {still} of 75 at {world.Heroes[0].Position}, wall {wall.Place}, turns {string.Join(" ", route.Take(3))}"); }
            }
            _o.WriteLine($"ALL ONE cases {cases}, detour under 4 m {short_}, stands anyway {stood}, on average {lost / Math.Max(1, stood)} ticks");
        }

        // Whoever is put aside: is the new place reachable, or was he thrown through a wall of the map?
        [Theory]
        [InlineData(0)]
        [InlineData(3)]
        public void Thrown_through_walls(int bodies)
        {
            var map = TestField.Map; var terr = new Ground();
            var rnd = new Random(7);
            int moved = 0, through = 0, far = 0, inside = 0, most = 0, tried = 0;
            for (int n = 0; n < 6_000; n++)
            {
                Vec2 victim = At(rnd.Next(-66_000, 66_000), rnd.Next(-36_000, 36_000));
                if (!terr.FitsAlong(victim, victim, 500)) continue;
                var aim = Direction.From(At(rnd.Next(-1000, 1001), rnd.Next(1, 1001)));
                Vec2 stand = victim - aim.Offset(4_000 + rnd.Next(-400, 400));
                if (!terr.FitsAlong(stand, stand, 500)) continue;
                var world = new WorldState(1, Enumerable.Repeat(BraumKit.Practice, 6).ToArray());
                for (int s = 1; s < 6; s++) world.Heroes[s].Position = At(-40_000 + s * 1_200, -26_000);
                world.Heroes[0].Position = stand; world.Heroes[3].Position = victim;
                for (int s = 0; s < bodies; s++)
                {
                    Vec2 p = victim + At(rnd.Next(-1_800, 1_800), rnd.Next(-1_800, 1_800));
                    if (terr.FitsAlong(p, p, 500)) world.Heroes[new[] { 1, 2, 4 }[s]].Position = p;
                }
                var idle = new IdleStages();
                var sim = new Simulation(world, new StageSet { Lanes = idle, Camps = idle, Economy = idle, Smith = idle, Ending = idle }, map, field: TestField.Crossroads);
                Vec2[] before = null!;
                for (int t = 0; t < 19; t++)
                {
                    if (t == 17) before = world.Heroes.Select(h => h.Position).ToArray();
                    sim.Step(t == 0 ? new[] { new StampedCommand(0, new Command(0, 1, 0, Verb.CastR, EntityIds.None, (victim - stand).X, (victim - stand).Y)) } : Array.Empty<StampedCommand>());
                }
                if (world.Ramparts.Length == 0) continue;
                tried++;
                for (int s = 0; s < 6; s++)
                {
                    var h = world.Heroes[s];
                    if (world.Ramparts[0].Overlaps(h.Position, h.Position, 500) || !terr.FitsAlong(h.Position, h.Position, 500)) inside++;
                    long straight = (h.Position - before[s]).Length;
                    if (straight < 100) continue;
                    moved++;
                    most = Math.Max(most, (int)straight);
                    var way = new List<Vec2>();
                    bool ok = terr.FindRoute(MapSides.Of(h.Team), before[s], h.Position, 500, way);
                    long len = 0; var at = before[s];
                    foreach (var p in way) { len += (p - at).Length; at = p; }
                    if (!ok || (at - h.Position).Length > 600 || len > straight + 3_000)
                    { through++; if (through < 7) _o.WriteLine($"seat {s} from {before[s]} to {h.Position}: {straight} mm straight, {len} by foot, ok {ok}, wall {world.Ramparts[0].Place}"); }
                    if (straight > 1_500) far++;
                }
            }
            _o.WriteLine($"ASIDE bodies {bodies}: walls {tried}, moved {moved}, through a map wall {through}, over 1.5 m {far}, most {most}, inside {inside}");
        }

        // Whole match of bots, everybody with a quick wall.
        [Theory]
        [InlineData(1ul)]
        [InlineData(2ul)]
        public void Whole_match(ulong seed)
        {
            ulong last = 0;
            for (int run = 0; run < 2; run++)
            {
                var kits = new[] { Quick(BraumKit.Practice), Quick(JinwooKit.Practice), Quick(KiteKit.Practice) };
                var world = new WorldState(seed, kits.Concat(kits).ToArray());
                var sim = new Simulation(world, TestField.Map);
                var bots = new MatchBots(TestField.Map, Enumerable.Range(0, 6).Select(s => new BotPlayer(s, MatchBots.RoleOf(s), BotSkill.Strong, seed, $"p{s}")).ToArray());
                int walls = 0, heroIn = 0, minionIn = 0, campIn = 0, misfit = 0, up6 = 0; double max = 0, sum = 0, calm = 0; int nWall = 0, nCalm = 0, reject = 0;
                var rnd = new Random(5);
                while (world.Tick < 9_000 && !world.IsOver)
                {
                    var orders = bots.Think(world).ToList();
                    var watch = Stopwatch.StartNew();
                    var tick = sim.Step(orders);
                    double ms = watch.Elapsed.TotalMilliseconds;
                    int up = world.Ramparts.Count(r => r.IsUp(world.Tick));
                    if (up > 0) { sum += ms; nWall++; if (world.Tick > 500) max = Math.Max(max, ms); } else { calm += ms; nCalm++; }
                    if (up >= 4) up6++;
                    reject += tick.CastRefusals.Count(r => r.Reason == CastRefusalReason.NoRoom);
                    walls += tick.Events.Count(e => e.Kind == SimEventKind.CastReleased && e.Amount == (int)AbilitySlot.R);
                    foreach (var r in world.Ramparts.Where(r => r.IsUp(world.Tick)))
                    {
                        heroIn += world.Heroes.Count(h => h.IsAlive && r.Overlaps(h.Position, h.Position, 500));
                        minionIn += world.Minions.Count(m => m.IsAlive && r.Overlaps(m.Place, m.Place, 350));
                        campIn += world.Camps.Count(c => c.IsAlive && r.Overlaps(c.Place, c.Place, Camp.RadiusMm));
                    }
                    misfit += world.Heroes.Count(h => h.IsAlive && !tick.Terrain.FitsAlong(h.Position, h.Position, 500));
                }
                ulong sumNow = TestWorlds.Checksum(world);
                _o.WriteLine($"MATCH seed {seed}: end {world.Tick}, walls {walls}, refused {reject}, hero in {heroIn}, minion in {minionIn}, camp in {campIn}, misfit {misfit}, 4+ walls {up6} ticks, ms per tick with walls {sum / Math.Max(1, nWall):F3}, calm {calm / Math.Max(1, nCalm):F3}, worst {max:F1}, {sumNow:x}");
                if (run == 1) Assert.Equal(last, sumNow);
                last = sumNow;
            }
        }

        // Six walls criss-cross, six heroes ordered through them: time and that nobody freezes for ever.
        [Theory]
        [InlineData(0)]
        [InlineData(1)]
        [InlineData(2)]
        [InlineData(3)]
        [InlineData(6)]
        public void Six_walls(int count)
        {
            var world = new WorldState(1, Enumerable.Repeat(BraumKit.Practice, 6).ToArray());
            var sim = new Simulation(world, TestField.Map);
            var rnd = new Random(3);
            double max = 0, sum = 0; int n = 0, free = 0, frozen = 0;
            for (int round = 0; round < 40; round++)
            {
                for (int s = 0; s < 6; s++) { world.Heroes[s].Hp = 1500; world.Heroes[s].Position = At((s < 3 ? -1 : 1) * 9_000, 24_500 + 1_300 * (s % 3)); }
                var walls = Enumerable.Range(0, count).Select(i => new Rampart(i % 2 == 0 ? Team.Blue : Team.Red, 0, 0, At(rnd.Next(-6_000, 6_000), rnd.Next(23_500, 28_500)), Direction.From(At(rnd.Next(-9, 10), rnd.Next(1, 10))), 5_000, 500, world.Tick, world.Tick + 75)).ToArray();
                int start = world.Tick;
                sim.Step(Enumerable.Range(0, 6).Select(s => new StampedCommand(start, new Command(s, round + 1, 0, Verb.Move, EntityIds.None, s < 3 ? 9_000 : -9_000, 24_500 + 1_300 * (s % 3)))).ToArray());
                world.SetRamparts(walls);
                for (int t = 0; t < 150; t++)
                {
                    var w = Stopwatch.StartNew(); sim.Step(Array.Empty<StampedCommand>()); double ms = w.Elapsed.TotalMilliseconds;
                    if (t < 74) { sum += ms; n++; if (round > 3) max = Math.Max(max, ms); }
                }
                for (int s = 0; s < 6; s++) { if ((world.Heroes[s].Position.X > 0) == (s < 3)) free++; else frozen++; }
            }
            _o.WriteLine($"SIX {count}: {sum / n:F3} ms, worst {max:F1}, got through {free}, did not {frozen}");
        }

        [Fact]
        public void More()
        {
            // A foe held between two friends, and the wall under him.
            foreach (int y in new[] { 0, 1_000, 2_000 })
            {
                var world = new WorldState(1, Enumerable.Repeat(BraumKit.Practice, 6).ToArray());
                for (int s = 4; s < 6; s++) world.Heroes[s].Position = At(60_000, s * 1_300);
                world.Heroes[0].Position = At(0, 0); world.Heroes[3].Position = At(4_000, y); world.Heroes[1].Position = At(2_950, y); world.Heroes[2].Position = At(5_050, y);
                var sim = new Simulation(world);
                for (int t = 0; t < 18; t++) sim.Step(t == 0 ? new[] { new StampedCommand(0, new Command(0, 1, 0, Verb.CastR, EntityIds.None, 4_000, 0)) } : Array.Empty<StampedCommand>());
                _o.WriteLine($"MORE between two friends, {y}: he goes to {world.Heroes[3].Position}, friends {world.Heroes[1].Position} {world.Heroes[2].Position}");
            }
            // The same two walls with their real length of time.
            foreach (bool two in new[] { false, true })
            {
                var grid = RealMap.Grid; var world = new WorldState(1, Enumerable.Repeat(BraumKit.Practice, 6).ToArray());
                for (int s = 1; s < 6; s++) world.Heroes[s].Position = At(-40_000 + s * 1_200, -26_000);
                Vec2 a = At(-5_722, 26_395), b = At(40_091, -8_294);
                world.Heroes[0].Position = a;
                var way = new List<Vec2>(); new Ground().FindRoute(MapSide.West, a, b, 500, way);
                var idle = new IdleStages();
                var sim = new Simulation(world, new StageSet { Lanes = idle, Camps = idle, Economy = idle, Smith = idle, Ending = idle }, TestField.Map, field: TestField.Crossroads);
                Rampart Over(Vec2 p, Vec2 q, int off) { var d = Direction.From(q - p); return new Rampart(Team.Blue, 0, 0, p + d.Offset(off), d, 5_000, 500, 0, 75); }
                var walls = new List<Rampart> { Over(a, way[0], 4_000) }; if (two) walls.Add(Over(way[^2], way[^1], 3_000));
                world.SetRamparts(walls.ToArray());
                int still = 0;
                for (int t = 0; t < 110; t++) { var p = world.Heroes[0].Position; sim.Step(t == 0 ? new[] { new StampedCommand(0, new Command(0, 1, 0, Verb.Move, EntityIds.None, b.X, b.Y)) } : Array.Empty<StampedCommand>()); if ((world.Heroes[0].Position - p).Length < 20) still++; }
                _o.WriteLine($"MORE real time, far wall {two}: stood {still} ticks of 110, ends {world.Heroes[0].Position}, wall one {walls[0].Place}, route {string.Join(" ", way)}, far {walls[^1].Place}");
            }
            // Recall of a friend who is put aside.
            var w = new WorldState(1, Enumerable.Repeat(BraumKit.Practice, 6).ToArray());
            var m = new Simulation(w, TestField.Map);
            for (int s = 0; s < 6; s++) w.Heroes[s].Position = At((s < 3 ? -1 : 1) * 20_000, 24_000 + 1_300 * (s % 3));
            w.Heroes[1].Position = At(-16_000, 24_000);
            for (int t = 0; t < 40; t++) m.Step(t == 0 ? new[] { new StampedCommand(0, new Command(0, 1, 0, Verb.CastR, EntityIds.None, 4_000, 0)), new StampedCommand(0, new Command(1, 1, 0, Verb.Recall, EntityIds.None, 0, 0)) } : Array.Empty<StampedCommand>());
            _o.WriteLine($"MORE recall of a friend in the wall: at {w.Heroes[1].Position}, recalling {w.Heroes[1].RecallStartTick}");
        }

        // What an unseen wall tells through my own press; and a seam behind a wall.
        [Fact]
        public void Leaks()
        {
            var sight = new SightMap(new[] { new MapRect(At(2_000, -30_000), At(2_100, 30_000)) }, Array.Empty<MapRect>());
            var grid = new NavGrid(At(-72_000, -40_000), 576, 320, Enumerable.Repeat(true, 576 * 320).ToArray(), 500);
            foreach (bool hidden in new[] { false, true })
            {
                var world = new WorldState(1, Enumerable.Repeat(BraumKit.Practice, 6).ToArray());
                for (int s = 1; s < 6; s++) world.Heroes[s].Position = At(60_000, s * 1_300);
                world.Heroes[0].Position = At(0, 0);
                var sim = new Simulation(world, new MatchMap(sight, new[] { grid }));
                if (hidden) world.SetRamparts(new[] { new Rampart(Team.Red, 0, 0, At(5_000, 0), Direction.From(At(1, 0)), 5_000, 500, 0, 500) });
                sim.Step(Array.Empty<StampedCommand>());
                bool sees = world.Ramparts.Any(r => TeamSight.Sees(world, sight, Team.Blue, r));
                sim.Step(new[] { new StampedCommand(1, new Command(0, 1, 0, Verb.CastR, EntityIds.None, 5_000, 0)) });
                _o.WriteLine($"LEAK press: hidden enemy wall {hidden}, seen {sees}, mine at {world.Ramparts.Last().Place}");
            }
            var open = new SightMap(Array.Empty<MapRect>(), Array.Empty<MapRect>());
            var w2 = new WorldState(1, Enumerable.Repeat(BraumKit.Practice, 6).ToArray()) { Tick = 10 };
            for (int s = 0; s < 3; s++) w2.Heroes[s].Position = At(0, 0);
            for (int s = 3; s < 6; s++) w2.Heroes[s].Position = At(6_000, 0);
            w2.SetRamparts(new[] { new Rampart(Team.Blue, 0, 0, At(3_000, 0), Direction.From(At(1, 0)), 5_000, 500, 0, 500), new Rampart(Team.Red, 0, 0, At(4_500, 0), Direction.From(At(1, 0)), 5_000, 500, 20, 500) });
            _o.WriteLine($"LEAK behind: red hero seen {TeamSight.Sees(w2, open, Team.Blue, At(6_000, 0))}, red seam seen {TeamSight.Sees(w2, open, Team.Blue, w2.Ramparts[1])}");
        }

    }
}
