using System.Diagnostics;
using Relay.Sim.Tests.Loop;
using Relay.Sim.Tests.World;
using Xunit.Abstractions;

namespace Relay.Sim.Tests.Movement
{
    /// <summary>Walking, pushing and dashing with walls around. The rules without walls are in <see cref="MovementTests"/>.</summary>
    public class MapMovementTests
    {
        private const int Speed = 5_500, StepMm = 184;

        private readonly ITestOutputHelper _output;

        public MapMovementTests(ITestOutputHelper output) => _output = output;

        private static Vec2 At(int x, int y) => new Vec2(x, y);
        private static Vec2 Flip(Vec2 v) => new Vec2(-v.X, v.Y);

        private static string Describe(WorldState world) => string.Join("\n", world.Heroes.Select(h =>
            $"{h.Seat}: {h.Position} {h.MoveRemainder} {h.Order} {h.MoveGoal} way {string.Join(" ", h.Route)}"));

        // Around the core, around the gate and the forest behind it, through the jungle, and to the other base.
        [Theory]
        [InlineData(-66_000, 0, -50_000, 300)]
        [InlineData(-60_000, 6_000, -30_000, 26_000)]
        [InlineData(-46_000, 22_500, -46_000, 29_000)]
        [InlineData(-24_000, 0, -21_000, 9_000)]
        [InlineData(-65_000, -5_000, -1_000, 0)]
        [InlineData(-27_000, 13_000, 60_000, 8_000)]
        [InlineData(0, 26_000, 0, -26_000)]
        public void Walks_around(int fromX, int fromY, int toX, int toY)
        {
            Vec2 from = At(fromX, fromY), to = At(toX, toY);
            var way = new List<Vec2>();
            Assert.Equal(PathResult.Goal, new PathFinder(RealMap.Grid).Find(MapSide.West, from, to, way));
            Assert.True(way.Count > 1, "Nothing is in the way.");
            double length = way.Prepend(from).Zip(way, (a, b) => Math.Sqrt((b - a).LengthSquared)).Sum();

            // Red walks the mirrored way at the same time.
            var match = new MapMatch().Place(0, from.X, from.Y);
            bool mirrored = Math.Max(from.X, to.X) < 0; // or they would meet
            if (mirrored) match.Place(3, -from.X, from.Y).Move(3, Flip(to));
            HeroState hero = match[0];
            match.Move(0, to);
            int ticks = 0;
            for (Vec2 before = hero.Position; ticks == 0 || hero.MoveGoal != null; ticks++)
            {
                Assert.True(ticks < 2_000, "Never arrives.\n" + Describe(match.World));
                match.Step();
                Assert.InRange((hero.Position - before).Length, 0, StepMm);
                before = hero.Position;
                if (mirrored) Assert.Equal(Flip(hero.Position), match[3].Position);
            }

            Assert.Equal((to, OrderKind.None, default), (hero.Position, hero.Order, hero.MoveRemainder));
            // A thirtieth of a millimetre may be lost at each turn, never more, and nothing is won.
            double exact = length * 30 / Speed;
            Assert.InRange(ticks, exact - 0.001, exact + 1.02);
        }

        [Fact]
        public void A_click_on_a_wall_leads_next_to_it()
        {
            // The middle of a sight wall, the core, a standing gate, the deep forest, and outside the map.
            foreach (var click in new[] { At(-21_000, 6_500), At(-62_000, 1_000), At(-46_000, 27_000), At(-60_000, 38_000), At(90_000, 0) })
            {
                var match = new MapMatch().Place(0, -39_000, 0);
                HeroState hero = match[0];
                hero.Order = OrderKind.Move;
                hero.MoveGoal = click;
                for (int i = 0; i < 1_000 && hero.MoveGoal != null; i++) match.Step();
                Assert.Equal(OrderKind.None, hero.Order);

                double nearest = Enumerable.Range(0, RealMap.Grid.CellCount).Where(RealMap.Grid.CanStand)
                    .Min(cell => (double)(RealMap.Grid.CenterOf(cell) - Clamp(click)).Length);
                Assert.True((hero.Position - Clamp(click)).Length <= nearest + 1, $"{click}: ends on {hero.Position}, {nearest} is possible");
            }
        }

        /// <summary>A block two metres wide, from the south side of the room up to its middle.</summary>
        private static bool Block(Vec2 p) => Math.Abs(p.X) < 1_000 && p.Y < 0;

        [Fact]
        public void A_click_on_its_own_spot_moves_nobody()
        {
            // Pressed against the wall, off the middle of a cell.
            var match = MapMatch.InRoom(Block).Place(0, -1_500, -3_013);
            match.Move(0, match[0].Position).Steps(3);
            Assert.Equal((At(-1_500, -3_013), OrderKind.None, (Vec2?)null), (match[0].Position, match[0].Order, match[0].MoveGoal));

            // A little into the wall is as good as it.
            match.Move(0, At(-1_470, -3_013)).Steps(10);
            Assert.InRange((match[0].Position - At(-1_500, -3_013)).Length, 0, 200);
            Assert.Null(match[0].MoveGoal);
        }

        [Fact]
        public void Chases_around_walls()
        {
            var match = MapMatch.InRoom(Block).Place(0, -3_000, -4_000).Place(3, 3_000, -4_000);
            match.Order(0, Verb.AttackTarget, target: 4).Move(3, At(6_000, 2_000));
            for (int i = 0; i < 200 && match[3].Hp == match[3].Def.MaxHp; i++) match.Step();
            Assert.True(match[3].Hp < match[3].Def.MaxHp, Describe(match.World));
        }

        [Fact]
        public void A_new_click_is_followed_at_once()
        {
            var match = new MapMatch().Place(0, -27_000, 13_000);
            match.Move(0, At(30_000, 26_000)).Steps(30);
            foreach (var click in new[] { At(-39_000, 0), At(20_000, 26_000), At(-62_000, 8_000) })
            {
                Vec2 before = match[0].Position;
                var way = new List<Vec2>();
                new PathFinder(RealMap.Grid).Find(MapSide.West, before, click, way);
                match.Move(0, click).Step();
                Assert.True((way[0] - match[0].Position).Length < (way[0] - before).Length - 150, $"{click}\n{Describe(match.World)}");
                match.Steps(20);
            }

            // One new click on every tick, as when the button is held, does not hold the hero up.
            for (int i = 0; i < 60; i++) match.Move(0, At(-39_000 + i, 0)).Step();
            Vec2 start = match[0].Position;
            for (int i = 0; i < 30; i++) match.Move(0, At(-39_000 + i, i % 2)).Step();
            Assert.InRange((match[0].Position - start).Length, 3_000, 5_520);
        }

        // A chase searches less often, but it never keeps a new click waiting for that.
        [Fact]
        public void A_click_ends_a_chase_at_once()
        {
            var match = MapMatch.InRoom(Block).Place(0, -3_000, -4_000).Place(3, 3_000, -4_000);
            match.Order(0, Verb.AttackTarget, target: 4).Order(3, Verb.Hold).Step();
            Assert.True(match[0].Route.Length > 1, Describe(match.World));
            match.Move(0, At(3_000, -1_500)).Steps(3);
            Assert.Equal(At(3_000, -1_500), match[0].Route[^1]);
        }

        [Fact]
        public void Always_on_walkable_ground()
        {
            // Crowds in narrow places, where everyone clicks, dashes, slides, attacks and is thrown around. MapMatch checks every tick.
            var places = new[] { At(-21_000, 3_000), At(-46_000, 28_800), At(-62_000, 4_000), At(-7_000, 6_000), At(0, 30_000), At(-33_000, 6_500) };
            var random = new Random(28);
            int blocked = 0;
            for (int round = 0; round < 24; round++)
            {
                Vec2 center = places[round % places.Length];
                var one = new PushedMatch(TestWorlds.New());
                var two = new PushedMatch(TestWorlds.New());
                Vec2 Near(int reach) => Clamp(center + At(random.Next(-reach, reach + 1), random.Next(-reach, reach + 1)));
                for (int seat = 0; seat < 6; seat++)
                {
                    Vec2 spot;
                    do spot = Near(3_000);
                    while (!RealMap.Grid.Fits(spot));
                    one.World.Heroes[seat].Position = spot;
                    two.World.Heroes[(seat + 3) % 6].Position = Flip(spot);
                }
                for (int t = 0; t < 250; t++)
                {
                    for (int seat = 0; seat < 6; seat++)
                    {
                        int kind = random.Next(100);
                        Vec2 aim = Near(4_000);
                        if (kind < 6) Both(seat, Verb.Move, aim);
                        else if (kind < 9) Both(seat, Verb.CastE, aim - center);
                        else if (kind < 10) Both(seat, Verb.CastR, aim - center);
                        else if (kind < 12) Both(seat, Verb.AttackTarget, default, seat < 3 ? 4 + random.Next(3) : 1 + random.Next(3));
                        else if (kind < 14 && aim != center)
                        {
                            int distance = random.Next(4_000);
                            one.Push(seat, Direction.From(aim - center), distance);
                            two.Push((seat + 3) % 6, Direction.From(Flip(aim - center)), distance);
                        }
                    }
                    one.Step();
                    two.Step();
                    blocked += one.World.Heroes.Count(h => h.Cast?.DashStopped == true);
                    foreach (var hero in one.World.Heroes)
                        if (!RealMap.Grid.Fits(hero.Position)) Assert.Fail($"Round {round} tick {t}: seat {hero.Seat} is in a wall at {hero.Position}");
                    SimulationTests.AssertMirrored(one.World, two.World);
                }

                void Both(int seat, Verb verb, Vec2 aim, int target = EntityIds.None)
                {
                    one.Order(seat, verb, aim, target);
                    two.Order((seat + 3) % 6, verb, Flip(aim), target == EntityIds.None ? target : CommandScript.MirroredId(target));
                }
            }
            Assert.True(blocked > 100, $"Only {blocked} dashes met something.");
        }

        /// <summary>The real rules on the real map, and pushes that come out of nowhere. No hero has a push yet.</summary>
        private sealed class PushedMatch : IProjectileStage
        {
            private readonly Simulation _simulation;
            private readonly List<StampedCommand> _next = new List<StampedCommand>();
            private readonly List<PendingHit> _pushes = new List<PendingHit>();
            private int _sequence;

            public PushedMatch(WorldState world) => _simulation = new Simulation(world, new CommandIntake(), new MovementStage(),
                new CombatStage(), new CastingStage(), this, RealMap.Map);

            public WorldState World => _simulation.World;

            public void Order(int seat, Verb verb, Vec2 aim, int target) =>
                _next.Add(new StampedCommand(World.Tick, new Command(seat, ++_sequence, 0, verb, target, aim.X, aim.Y)));

            public void Push(int seat, Direction direction, int distance) =>
                _pushes.Add(new PendingHit(1_000_000 + seat, 0, seat + 1, 1, toSource: At(1, 0), push: new HitPush(direction, distance)));

            public TickData Step()
            {
                foreach (var hero in World.Heroes) hero.Hp = hero.Def.MaxHp;
                var tick = _simulation.Step(_next.ToArray());
                _next.Clear();
                _pushes.Clear();
                return tick;
            }

            void IProjectileStage.FlyShots(WorldState world, TickData tick)
            {
                new ProjectileStage().FlyShots(world, tick);
                tick.Hits.AddRange(_pushes);
            }
        }

        [Fact]
        public void No_shaking()
        {
            var random = new Random(5);
            var places = new[] { At(-21_000, 3_600), At(-46_000, 28_800), At(-65_400, 0), At(-7_000, 6_000), At(-1_000, 30_000), At(-33_000, 6_500) };
            for (int round = 0; round < 60; round++)
            {
                // Everyone to one spot in a narrow place, or through each other to the spots of the others.
                Vec2 center = places[round % places.Length];
                bool swap = round % 4 == 3;
                var match = new MapMatch();
                var spots = new Vec2[6];
                for (int seat = 0; seat < 6; seat++)
                {
                    do spots[seat] = center + At(random.Next(-6_000, 6_001), random.Next(-6_000, 6_001));
                    while (!Crossroads.Contains(spots[seat]) || !RealMap.Grid.Fits(spots[seat]));
                    match.Place(seat, spots[seat].X, spots[seat].Y);
                }
                int count = 2 + random.Next(5);
                for (int seat = 0; seat < count; seat++) match.Move(seat, swap ? spots[(seat + 1) % count] : center);

                var last = new Vec2[6];
                var turns = new int[6];
                for (int t = 0; t < 600; t++)
                {
                    var before = match.World.Heroes.Select(h => h.Position).ToArray();
                    match.Step();
                    for (int seat = 0; seat < 6; seat++)
                    {
                        Vec2 step = match[seat].Position - before[seat];
                        // Shaking is going back and forth by what a player can see: 5 cm are 3 pixels on a full HD screen.
                        if (step.Length > 50 && last[seat].Length > 50 && Vec2.Dot(step, last[seat]) < 0) turns[seat]++;
                        last[seat] = step;
                    }
                }
                Assert.True(turns.Max() <= 3, $"Round {round}: turned back {string.Join(" ", turns)} times\n{Describe(match.World)}");
                Assert.True(match.World.Heroes.All(h => h.Order == OrderKind.None), $"Round {round}: still wants something\n{Describe(match.World)}");
                string settled = Describe(match.World);
                match.Steps(5);
                Assert.Equal(settled, Describe(match.World));
            }
        }

        [Fact]
        public void Dash_ends_at_a_wall()
        {
            var match = MapMatch.InRoom(Block).Place(0, -2_500, -3_000);
            match.Order(0, Verb.CastE, 1_000).Steps(3);
            // The wall begins at -1000, and the body is half a metre wide to each side.
            Assert.Equal(At(-1_500, -3_000), match[0].Position);
            Assert.True(match[0].Cast!.Value.DashStopped);

            // Pushed clear of the wall by a friend: the dash does not go on.
            match.Place(1, -1_500, -3_000).Step();
            Vec2 pushed = match[0].Position;
            Assert.True(match[0].Cast.HasValue);
            Assert.NotEqual(At(-1_500, -3_000), pushed);
            match.Place(1, -6_000, 3_000).Steps(4);
            Assert.Equal(pushed, match[0].Position);

            // The slide of an ultimate stops there too, and its shot dies in the wall.
            var slide = MapMatch.InRoom(Block).Place(0, -2_500, -3_000).Place(3, 2_000, -3_000);
            slide.Order(0, Verb.CastR, 1_000).Steps(60);
            Assert.Equal(At(-1_500, -3_000), slide[0].Position);
            Assert.Contains(slide.Events, e => e.Kind == SimEventKind.CastReleased);
            Assert.Equal(slide[3].Def.MaxHp, slide[3].Hp);
        }

        [Theory]
        [InlineData(100, true)]
        [InlineData(1, true)]
        [InlineData(0, false)]
        [InlineData(-100, false)]
        public void A_shot_ends_where_its_centre_meets_a_wall(int y, bool hits)
        {
            // The dragon is 2.5 m wide, and the wall ends at y 0.
            var match = MapMatch.InRoom(Block).Place(3, 4_000, 1_000).Place(0, -4_000, y);
            match[0].Facing = Direction.From(At(1, 0));
            match.World.FireShot(match[0], 1, match[0].Def.R!.Shot!.Value);
            match.Steps(40);
            Assert.Equal(hits, match[3].Hp < match[3].Def.MaxHp);
            Assert.Empty(match.World.Projectiles);
        }

        // Every way of a shot against the plain definition: the first moment it touches a solid square.
        [Fact]
        public void Shots_stop_exactly()
        {
            var random = new Random(3);
            ITerrain terrain = Probe.TerrainOf(RealMap.Map);
            int stopped = 0;
            for (int i = 0; i < 4_000; i++)
            {
                Vec2 from = At(random.Next(-60_000, 60_001), random.Next(-32_000, 32_001));
                Vec2 to = from + At(random.Next(-900, 901), i % 7 == 0 ? 0 : random.Next(-900, 901));
                bool stops = terrain.StopsShot(from, to, out ImpactTime time);
                Assert.Equal(stops, terrain.StopsShot(Flip(from), Flip(to), out ImpactTime mirrored));
                Assert.Equal(time, mirrored);
                int first = Enumerable.Range(0, 257).Cast<int?>().FirstOrDefault(s =>
                    Solid(from.X + (to.X - from.X) * s!.Value / 256.0, from.Y + (to.Y - from.Y) * s.Value / 256.0)) ?? 999;
                if (first < 999) Assert.True(stops, $"{from} to {to}");
                if (!stops) continue;
                stopped++;
                // Never later than the first sample inside. Earlier only when it touched a corner between two samples.
                Assert.True(time.Numerator <= first * 256 || first == 999, $"{from} to {to}: {time}, but inside at {first}/256");
                double x = from.X + (to.X - from.X) * (time.Numerator / 65_536.0), y = from.Y + (to.Y - from.Y) * (time.Numerator / 65_536.0);
                Assert.True(Around(x, y), $"{from} to {to}: nothing solid at {x}, {y}");
            }
            Assert.InRange(stopped, 500, 3_900);

            static bool Solid(double x, double y) => !RealMap.Grid.IsGround((int)Math.Floor((y + 40_000) / 250) * 576 + (int)Math.Floor((x + 72_000) / 250));
            static bool Around(double x, double y) => Solid(x - 0.1, y - 0.1) || Solid(x + 0.1, y - 0.1) || Solid(x - 0.1, y + 0.1) || Solid(x + 0.1, y + 0.1);
        }

        /// <summary>Takes the terrain out of a tick of a real match.</summary>
        private static class Probe
        {
            public static ITerrain TerrainOf(MatchMap map) => new Simulation(TestWorlds.New(), map).Step(Array.Empty<StampedCommand>()).Terrain;
        }

        [Fact]
        public void Orders_end_for_a_reason()
        {
            // Someone crosses the goal while the hero is on its way: it still arrives, on the exact spot.
            for (int y = -3_000; y <= 3_000; y += 250)
            {
                var crossing = new MapMatch().Place(0, -4_000, 0).Place(3, 100, y);
                crossing.Move(0, At(0, 0)).Move(3, At(100, y > 0 ? -7_000 : 7_000)).Steps(90);
                Assert.Equal((At(0, 0), OrderKind.None), (crossing[0].Position, crossing[0].Order));
            }

            // The same when a dash or the slide of an ultimate crosses the goal. Whoever is in one does not stand there.
            foreach (var (verb, y) in new[] { (Verb.CastE, -2_500), (Verb.CastR, -1_000) })
            {
                for (int tick = 0; tick <= 24; tick++)
                {
                    var dashing = new MapMatch().Place(0, -4_000, 0).Place(3, -600, y);
                    dashing.Move(0, At(0, 0)).Steps(tick);
                    // Looked at when the order ends, because a dash can still push a hero that has arrived.
                    dashing.Order(3, verb, 0, 1_000);
                    do dashing.Step();
                    while (dashing.World.Tick < 120 && dashing[0].Order != OrderKind.None);
                    Assert.True((At(0, 0), OrderKind.None) == (dashing[0].Position, dashing[0].Order), $"{verb} on tick {tick}\n{Describe(dashing.World)}");
                }
            }

            // Two pressed head-on can only push each other. After 30 ticks without progress both give up.
            var headOn = new MapMatch().Place(0, -600, 0).Place(3, 600, 0);
            headOn.Move(0, At(8_000, 0)).Move(3, At(-8_000, 0)).Steps(29);
            Assert.Equal((OrderKind.Move, OrderKind.Move), (headOn[0].Order, headOn[3].Order));
            headOn.Steps(4);
            Assert.Equal((OrderKind.None, OrderKind.None), (headOn[0].Order, headOn[3].Order));
            Assert.Null(headOn[0].MoveGoal);

            // The goal is at the end of a lane that is as wide as a hero, and two friends fill it. Standing behind them is as good as there.
            var chain = MapMatch.InRoom(Lane).Place(1, 5_500, 0).Place(2, 4_500, 0).Place(0, 0, 0);
            chain.Move(0, At(5_500, 0));
            int ticks = 0;
            do chain.Step();
            while (++ticks < 200 && chain[0].Order != OrderKind.None);
            Assert.InRange(ticks, 15, 25);
            Assert.InRange(chain[0].Position.X, 3_300, 3_500);

            // A root, a stun or a cast is not a lack of progress.
            var held = new MapMatch().Place(0, 0, 0);
            held[0].Statuses = new[] { new Status(StatusKind.Root, 4, 0, 90) };
            held.Move(0, At(5_000, 0)).Steps(90);
            Assert.Equal(OrderKind.Move, held[0].Order);
            held.Steps(60);
            Assert.Equal(At(5_000, 0), held[0].Position);

            // From x 1000 to the east there is only a lane, which ends at x 6000.
            static bool Lane(Vec2 p) => p.X > 6_000 || (p.X > 1_000 && Math.Abs(p.Y) > 500);
        }

        [Fact]
        public void A_push_against_a_dash_or_slide_follows_the_ruling()
        {
            // Ruling R21. The slide of an ultimate from tick 0 moves on the ticks 6 to 23.
            foreach (var (tick, goesOn) in new[] { (0, true), (5, true), (6, false), (10, false) })
            {
                var match = new PushedMatch(TestWorlds.New());
                match.World.Heroes[0].Position = default;
                match.Order(0, Verb.CastR, At(1_000, 0), EntityIds.None);
                while (match.World.Tick < tick) match.Step();
                match.Push(0, Direction.From(At(0, 1)), 300);
                match.Step();
                while (match.World.Tick < 30) match.Step();
                Assert.Equal(!goesOn, match.World.Heroes[0].Cast!.Value.DashStopped);
                Assert.Equal(300, match.World.Heroes[0].Position.Y);
                Assert.Equal(goesOn, match.World.Heroes[0].Position.X == 2_000);
            }
        }

        [Fact]
        public void Attacking_from_brush_reveals()
        {
            var match = new MapMatch().Place(0, -15_000, 19_000).Place(1, -10_000, 25_000).Place(3, -14_000, 19_000);
            match.Order(0, Verb.AttackTarget, target: 4).Order(1, Verb.CastQ, 1_000).Step();
            Assert.Equal((45, 0, 0), (match[0].BrushRevealEndTick, match[1].BrushRevealEndTick, match[3].BrushRevealEndTick));
            match.Order(3, Verb.CastQ, 1_000).Step();
            Assert.Equal(46, match[3].BrushRevealEndTick); // from the start of the cast, long before its first blow
        }

        [Fact]
        public void A_fallen_gate_shortens_the_way()
        {
            // A wall through the room, open at its north end. The gate is in the middle.
            static bool Standing(Vec2 p) => Math.Abs(p.X) < 1_000 && p.Y < 4_000;
            static bool Fallen(Vec2 p) => Standing(p) && Math.Abs(p.Y) > 1_000;
            static MapMatch Start()
            {
                var match = MapMatch.InRoom(Standing, Fallen).Place(0, -6_000, 0);
                for (int seat = 1; seat < 6; seat++) match.Place(seat, -7_000 + 1_100 * (seat - 1), -5_000);
                return match.Move(0, At(6_000, 0));
            }

            Assert.InRange(TicksToArrive(Start()), 85, 110);
            var opened = Start().Steps(10);
            Assert.True(opened[0].Position.Y > 500);
            opened.World.DropGates(1);
            Assert.InRange(TicksToArrive(opened), 50, 62);

            static int TicksToArrive(MapMatch match)
            {
                int ticks = 0;
                for (; match[0].MoveGoal != null || ticks == 0; ticks++) match.Step();
                Assert.Equal(At(6_000, 0), match[0].Position);
                return ticks;
            }
        }

        [Fact]
        public void A_match_needs_a_map_that_fits_it()
        {
            Assert.Throws<ArgumentException>(() => new MatchMap(RealMap.Sight));
            Assert.Throws<ArgumentException>(() => new MatchMap(RealMap.Sight, new[] { RealMap.Grid }, new[] { RealMap.Grid }));

            var big = new HeroDef(1, 5_000, 600, HeroDef.Jinwoo.Basic);
            Assert.Throws<ArgumentException>(() => new Simulation(1, Enumerable.Repeat(big, 6).ToArray(), RealMap.Map));
            var world = TestWorlds.New();
            world.Heroes[2].Position = At(-62_000, 0); // inside the core
            Assert.Throws<ArgumentException>(() => new Simulation(world, RealMap.Map));
        }

        /// <summary>Six heroes who now and then get an order for anywhere on the map, or to hunt someone.</summary>
        private static List<IReadOnlyList<StampedCommand>> Wandering(int seed, int ticks)
        {
            var random = new Random(seed);
            var script = new List<IReadOnlyList<StampedCommand>>();
            int sequence = 0;
            for (int tick = 0; tick < ticks; tick++)
            {
                var arrived = new List<StampedCommand>();
                for (int seat = 0; seat < 6; seat++)
                {
                    int kind = random.Next(100);
                    if (tick != 0 && kind > 1) continue;
                    arrived.Add(new StampedCommand(tick, kind == 1
                        ? new Command(seat, ++sequence, tick, Verb.AttackTarget, seat < 3 ? 4 + random.Next(3) : 1 + random.Next(3), 0, 0)
                        : new Command(seat, ++sequence, tick, Verb.Move, EntityIds.None, random.Next(-72_000, 72_001), random.Next(-40_000, 40_001))));
                }
                script.Add(arrived);
            }
            return script;
        }

        private static WorldState Lasting() => new WorldState(4, Enumerable.Repeat(new HeroDef(1_000_000, Speed, 500, HeroDef.Jinwoo.Basic), 6).ToArray());

        [Fact]
        public void A_copy_goes_on_the_same()
        {
            const int ticks = 900, ahead = 60;
            var script = Wandering(9, ticks + ahead);
            var simulation = new Simulation(Lasting(), RealMap.Map);
            var copies = new List<WorldState>();
            var log = ChecksumLog.Run(simulation, script.Take(ticks).Select(arrived =>
            {
                copies.Add(simulation.World.Clone());
                return arrived;
            }));
            log.AddRange(ChecksumLog.Run(simulation, script.Skip(ticks)));
            Assert.Contains(copies, w => w.Heroes.Any(h => h.Route.Length > 2));
            foreach (var copy in copies.Where((_, tick) => tick % 45 == 7))
            {
                int tick = copy.Tick;
                ChecksumLog.AssertSame(log.GetRange(tick, ahead), ChecksumLog.Run(new Simulation(copy, RealMap.Map), script.GetRange(tick, ahead)), tick);
            }
        }

        [Fact]
        public void A_recording_plays_back_on_the_same_map()
        {
            var original = new Simulation(Lasting(), RealMap.Map);
            var recorder = new ReplayRecorder(original, RulesVersion.Current);
            foreach (var arrived in Wandering(12, 600)) recorder.Step(arrived);
            Assert.Equal(ReplayReadStatus.Ok, MatchReplay.TryRead(recorder.ToReplay().ToBytes(), out var replay, out _));
            var player = new ReplayPlayer(replay!, world => new Simulation(world, RealMap.Map));
            while (!player.IsAtEnd) player.Step();
            Assert.Equal(TestWorlds.Checksum(original.World), TestWorlds.Checksum(player.World));
        }

        [Fact]
        public void Fast_enough()
        {
            const int ticks = 10_000;
            var script = Wandering(1, ticks);
            var simulation = new Simulation(Lasting(), RealMap.Map);
            simulation.Step(script[0]); // compiles most of it
            var clock = new Stopwatch();
            var times = new List<double>();
            double walked = 0;
            foreach (var arrived in script.Skip(1))
            {
                var before = simulation.World.Heroes.Select(h => h.Position).ToArray();
                clock.Restart();
                simulation.Step(arrived);
                times.Add(clock.Elapsed.TotalMilliseconds);
                foreach (var hero in simulation.World.Heroes) walked += (hero.Position - before[hero.Seat]).Length;
            }
            times.Sort();
            _output.WriteLine($"{ticks} ticks in {times.Sum():0} ms. A tick: {times.Average():0.000} ms on average, "
                + $"{times[times.Count / 2]:0.000} in the middle, {times[times.Count * 99 / 100]:0.0} at 99%, {times[^1]:0.0} at most. {walked / 6 / ticks:0} mm walked per hero");
            Assert.True(walked / 6 / ticks > 120, "They hardly walked.");
            Assert.True(times.Average() < 4, $"{times.Average()} ms for a tick of 33 ms.");
        }

        private static Vec2 Clamp(Vec2 p) => At(Math.Clamp(p.X, -72_000, 72_000), Math.Clamp(p.Y, -40_000, 40_000));
    }
}
