using Relay.Sim;
using Relay.Sim.Tests.Loop;
using Relay.Sim.Tests.Movement;
using Relay.Sim.Tests.Replay;
using Relay.Sim.Tests.World;
using static Relay.Sim.Tests.Projectiles.Hunt;

namespace Relay.Sim.Tests.Projectiles
{
    public class FollowingShotTests
    {
        private const int Whole = ImpactTime.Denominator;

        private static ShootingRange Range(int speed = 18_000, ITerrain? terrain = null) => new ShootingRange(terrain, NewWorld(speed));

        private static FollowingShot Follow(ShootingRange range, Vec2 from, int seat = 0, int target = 4, int castId = 1)
        {
            var owner = range.World.Heroes[seat];
            owner.Position = from;
            return range.World.FireFollowingShot(owner, castId, target);
        }

        [Theory]
        // It touches at 500 mm, the radius of the target. The number of steps is worked out by hand: distance minus 500, over speed / 30.
        [InlineData(18_000, 6_500, 0, 10)] // 600 per tick
        [InlineData(18_000, 6_501, 0, 11)]
        [InlineData(18_000, 1_100, 0, 1)]
        [InlineData(19_000, 6_200, 0, 9)] // 633.33 per tick, and 1900 in three
        [InlineData(19_000, 6_201, 0, 10)]
        [InlineData(19_000, 1_767, 0, 2)] // 1266.67 after two, and places count to the nearest millimetre: 1267 is enough
        [InlineData(19_000, 1_768, 0, 3)]
        [InlineData(22_000, 4_900, 0, 6)] // 733.33 per tick, and 2200 in three
        [InlineData(22_000, 4_901, 0, 7)]
        [InlineData(22_000, 7_000, 0, 9)]
        [InlineData(22_000, 2_940, 3_920, 6)] // the same 4900 at a slant
        [InlineData(22_000, 2_941, 3_921, 7)]
        [InlineData(18_000, -3_900, -5_200, 10)]
        public void Hits_on_the_exact_tick(int speed, int x, int y, int steps)
        {
            var hunt = new Hunt(speed).Place(0, 0, 0).Place(3, x, y).Shoot();
            int landsOn = Release + steps - 1;
            hunt.Until(Release);
            Assert.Empty(hunt.World.FollowingShots);
            Assert.NotNull(hunt.Archer1.Windup);

            // In the air after every tick from the release to the one before the hit, each time one step further.
            for (int flown = 1; flown < steps; flown++)
            {
                hunt.Until(Release + flown);
                Assert.Null(hunt.Archer1.Windup);
                Assert.Equal(100 + 26, hunt.Archer1.AttackReadyTick);
                var shot = Assert.Single(hunt.World.FollowingShots);
                Assert.Equal((1, 4, Release), (shot.OwnerId, shot.TargetId, shot.StartTick));
                Assert.InRange(Math.Sqrt(shot.Position.LengthSquared) - speed * flown / 30.0, -1, 1);
                if (y == 0) Assert.Equal((2 * speed * flown + 30) / 60, shot.Position.X); // to the nearest millimetre
                Assert.Equal(1_200, hunt.Prey.Hp);
                Assert.Empty(hunt.Ends);
            }
            hunt.Until(landsOn + 1);
            Assert.Empty(hunt.World.FollowingShots);
            Assert.Equal((1_124, 126), (hunt.Prey.Hp, hunt.Archer1.AttackReadyTick));
            hunt.Until(landsOn + 70);
            Assert.Equal(new[] { (SimEventKind.Damage, landsOn, 76) }, hunt.Ends);
            Assert.Equal(new[] { 1 }, hunt.Events.Select(e => e.CastId).Distinct());
        }

        [Theory]
        [InlineData(18_000)]
        [InlineData(19_000)]
        [InlineData(22_000)]
        public void It_chases_a_hero_who_moves(int speed)
        {
            foreach (int step in new[] { 183, -183, 400 })
            foreach (int start in new[] { 3_000, 5_000, 6_999 })
            {
                var range = Range(speed);
                range.Place(3, start, 0);
                Follow(range, default);
                range.Finish(() =>
                {
                    range.World.Heroes[3].Position += new Vec2(step, 0);
                    range.World.Heroes[1].Position = range.World.Heroes[3].Position; // a friend of the archer keeps him in sight
                });
                // Along one line: gap closed per tick is speed / 30 minus the step.
                double ticks = (start - 500) / (speed / 30.0 - step);
                var (tick, hit) = Assert.Single(range.Hits);
                Assert.Equal(100 + (int)Math.Ceiling(ticks) - 1, tick);
                Assert.InRange(hit.Time.Numerator / (double)Whole, ticks - Math.Floor(ticks) - 0.005, ticks - Math.Floor(ticks) + 0.005);
            }

            // Round a corner: it turns with him, and passes through those in between.
            var turning = Range(speed);
            turning.Place(3, 6_000, 0);
            turning.Place(4, 3_000, 0);
            var shot = Follow(turning, default);
            for (int i = 0; i < 4; i++)
            {
                turning.Step(() => turning.World.Heroes[3].Position += new Vec2(0, 640));
                // Toward where he is after his step: 640 to the north for every 6000 to the east.
                if (i == 0) Assert.Equal(Direction.From(new Vec2(6_000, 640)).Offset(speed), shot.Place);
            }
            Assert.True(shot.Position.Y > 300, $"{shot.Position}");
            Vec2 before = shot.Place;
            turning.Step();
            // From here he stands still, and it flies at him.
            Vec2 way = shot.Place - before, there = new Vec2(6_000 * 30, 2_560 * 30) - before;
            Assert.InRange(Vec2.Dot(way, there) / Math.Sqrt((double)way.LengthSquared * there.LengthSquared), 0.999999, 1.000001);
            turning.Finish();
            Assert.Equal(4, Assert.Single(turning.Hits).Hit.TargetId);
        }

        [Fact]
        public void When_in_the_tick_it_lands()
        {
            // 600 mm per tick, touching at 500. The time is the same however near the target's centre is.
            foreach (var (distance, time) in new[] { (1_100, Whole), (800, Whole / 2), (650, Whole / 4), (500, 0), (300, 0), (0, 0) })
            {
                var range = Range();
                range.Place(3, distance, 0);
                Follow(range, default, castId: 9);
                var hit = Assert.Single(range.Step());
                Assert.Equal(time, hit.Time.Numerator);
                Assert.Equal((9, 1, 4, 76, 10_000), (hit.CastId, hit.SourceId, hit.TargetId, hit.BaseDamage, hit.AttackerBp));
                Assert.Equal(new Vec2(-distance, 0), hit.ToSource);
                Assert.True(hit.ExecuteBelowBp == 0 && hit.Status == null && hit.Push == null);
            }

            // He dashes to just before the shot, which flies faster than he does. It does not fly on past him.
            var dash = Range(22_000);
            dash.Place(3, -520, 0);
            Follow(dash, default);
            Assert.Single(dash.Step(() => dash.Place(3, 120, 0)));

            // However fast it is, it only gets there within the tick.
            var fast = Range(int.MaxValue);
            fast.Place(3, 7_000, 0);
            Follow(fast, default);
            Assert.Equal(Whole * 6_500 / 20_000, Assert.Single(fast.Step()).Time.Numerator);
        }

        [Fact]
        public void The_target_may_run_during_the_windup()
        {
            // At the release he is 9 m away, further than range and grace. An arrow leaves all the same (SPEC section 11).
            var hunt = new Hunt(18_000).Place(0, 0, 0).Place(3, 6_500, 0).Shoot();
            hunt.MoveAt(Release, () => hunt.Place(3, 9_000, 0)).Until(130);
            Assert.Equal(new[] { (SimEventKind.Damage, Release + 14, 76) }, hunt.Ends); // 8500 at 600 per tick

            // Who stops before the release does not shoot.
            hunt = new Hunt(18_000).Place(0, 0, 0).Place(3, 6_500, 0).Shoot();
            hunt.Until(Release).Send(0, Verb.Stop).Step();
            Assert.Empty(hunt.World.FollowingShots);
            Assert.Empty(hunt.Until(130).Ends);
        }

        [Fact]
        public void Gives_up()
        {
            // After 2 s, on ticks 106 to 165. At 1 m/s it gets 2 m far, so to a hero 2.5 m away, on its last tick.
            foreach (var (distance, end) in new[] { (2_500, SimEventKind.Damage), (2_501, SimEventKind.Miss) })
            {
                var slow = new Hunt(1_000).Place(0, 0, 0).Place(3, distance, 0).Shoot().Until(165);
                Assert.Single(slow.World.FollowingShots);
                Assert.Empty(slow.Ends);
                slow.Step();
                Assert.Empty(slow.World.FollowingShots);
                Assert.Equal(new[] { (end, 165, end == SimEventKind.Miss ? 0 : 76) }, slow.Ends);
                Assert.Equal(end == SimEventKind.Miss ? 1_200 : 1_124, slow.Prey.Hp);
            }

            // When the target dies, on the next tick. The event says which attack it was, and nobody else is hit.
            var dead = new Hunt(18_000).Place(0, 0, 0).Place(4, 6_000, 1_000).Place(3, 6_500, 0).Shoot().Until(110);
            Assert.Single(dead.World.FollowingShots);
            dead.Prey.Hp = 0;
            dead.Step();
            Assert.Empty(dead.World.FollowingShots);
            Assert.Equal(new[] { (SimEventKind.Miss, 110, 0) }, dead.Until(130).Ends);
            var miss = dead.Events.Single(e => e.Kind == SimEventKind.Miss);
            Assert.Equal((1, 1, 4), (miss.CastId, miss.SourceId, miss.TargetId));

            // When nobody sees him any more. A hero sees 12 m, edge included.
            foreach (var (x, isSeen) in new[] { (12_000, true), (12_001, false) })
            {
                var far = new Hunt(18_000).Place(0, 0, 0).Place(3, 6_500, 0).Shoot();
                far.MoveAt(110, () => far.Place(3, x, 0)).Until(110);
                Assert.Single(far.World.FollowingShots);
                far.Step();
                Assert.Equal(isSeen ? 1 : 0, far.World.FollowingShots.Length);
                Assert.Equal(isSeen ? Array.Empty<(SimEventKind, int, int)>() : new[] { (SimEventKind.Miss, 110, 0) }, far.Ends);
                far.Until(160);
                Assert.Equal(isSeen ? 1_124 : 1_200, far.Prey.Hp);
            }

            // A friend can see for the archer, but not a dead one, and not an enemy.
            foreach (var (seat, isAlive, isSeen) in new[] { (1, true, true), (1, false, false), (4, true, false) })
            {
                var helped = new Hunt(18_000).Place(0, 0, 0).Place(3, 6_500, 0).Place(seat, 20_000, 0).Shoot();
                if (!isAlive) helped.World.Heroes[seat].Hp = 0;
                helped.MoveAt(110, () => helped.Place(3, 14_000, 0)).Until(111);
                Assert.Equal(isSeen ? 1 : 0, helped.World.FollowingShots.Length);
            }

            // Also on the very tick on which it would have landed, and on the tick of its release.
            foreach (int tick in new[] { Release, Release + 9 })
            {
                var last = new Hunt(18_000).Place(0, 0, 0).Place(3, 6_500, 0).Shoot();
                last.MoveAt(tick, () => last.Place(3, 30_000, 0)).Until(tick + 1);
                Assert.Empty(last.World.FollowingShots);
                Assert.Equal(new[] { (SimEventKind.Miss, tick, 0) }, last.Ends);
            }
        }

        /// <summary>
        /// A room of 16 by 12 metres. Something solid from x 1000 to 1500, south of y 0. A sight wall over it all the way north, which
        /// is not solid, or brush in the east.
        /// </summary>
        private static MatchMap Room(bool sightWall = false, bool brush = false)
        {
            const int width = 64, height = 48;
            var ground = new bool[width * height];
            for (int cell = 0; cell < ground.Length; cell++)
            {
                int x = cell % width * 250 - 7_875, y = cell / width * 250 - 5_875;
                ground[cell] = !(x > 1_000 && x < 1_500 && y < 0);
            }
            var walls = sightWall ? new[] { new MapRect(new Vec2(1_000, -6_000), new Vec2(1_500, 3_000)) } : Array.Empty<MapRect>();
            var patches = brush ? new[] { new MapRect(new Vec2(2_000, -6_000), new Vec2(5_000, 4_000)) } : Array.Empty<MapRect>();
            return new MatchMap(new SightMap(walls, patches), new[] { new NavGrid(new Vec2(-8_000, -6_000), width, height, ground, 500) });
        }

        [Fact]
        public void Walls_stop_it()
        {
            // The wall begins 3000 from the archer: five ticks at 600, and the end of the fifth step touches it.
            var wall = new Hunt(18_000, Room()).Place(0, -2_000, -3_000).Place(3, 3_000, -3_000).Shoot().Until(110);
            Assert.Single(wall.World.FollowingShots);
            Assert.Empty(wall.Ends);
            wall.Step();
            Assert.Empty(wall.World.FollowingShots);
            Assert.Equal(new[] { (SimEventKind.Miss, 110, 0) }, wall.Until(150).Ends);
            Assert.Equal(1_200, wall.Prey.Hp);

            // North of the wall there is nothing in the way.
            var open = new Hunt(18_000, Room()).Place(0, -2_000, 1_000).Place(3, 3_000, 1_000).Shoot().Until(150);
            Assert.Equal(new[] { (SimEventKind.Damage, 113, 76) }, open.Ends);

            // Brush stops nothing, but hides. Within 2 m he is seen in it, and when he comes in revealed: that does not run out in there.
            foreach (var (near, revealEnd, end) in new[] { (false, 200, 113), (false, 113, 113), (false, 111, 113), (false, 110, -110), (false, 0, -110), (true, 0, 113) })
            {
                var brush = new Hunt(18_000, Room(brush: true)).Place(0, -2_000, 1_000).Place(3, 1_900, 1_000);
                if (near) brush.Place(1, 3_000, 3_000);
                brush.Prey.BrushRevealEndTick = revealEnd;
                brush.Shoot().MoveAt(110, () => brush.Place(3, 3_000, 1_000)).Until(150);
                Assert.Equal(end > 0 ? new[] { (SimEventKind.Damage, end, 76) } : new[] { (SimEventKind.Miss, -end, 0) }, brush.Ends);
            }

            // A sight wall between the two ends it even where the shot could pass.
            var hidden = new Hunt(18_000, Room(sightWall: true)).Place(0, -2_000, 1_000).Place(3, 400, 1_000).Shoot();
            hidden.MoveAt(107, () => hidden.Place(3, 2_000, 1_000)).Until(107);
            Assert.Single(hidden.World.FollowingShots);
            Assert.Equal(new[] { (SimEventKind.Miss, 107, 0) }, hidden.Until(150).Ends);

            // Whom it touches before the wall, or at that very moment, is hit. The wall may also stand just behind him.
            foreach (var (x, over, isHit) in new[] { (3_300, 105, true), (3_799, 106, true), (3_800, 106, true), (3_801, 106, false) })
            {
                var range = Range(terrain: new Walls(3_300));
                range.Place(3, x, 0);
                Follow(range, default);
                range.Finish();
                Assert.Equal(isHit ? 1 : 0, range.Hits.Count);
                Assert.Equal(isHit ? 0 : 1, range.Events.Count);
                Assert.Equal(over, range.World.Tick);
            }

            // So is the edge of the map.
            var edge = Range();
            edge.Place(3, Crossroads.HalfWidthMm, 0);
            Follow(edge, new Vec2(Crossroads.HalfWidthMm - 600, 0));
            Assert.Single(edge.Step());
        }

        [Fact]
        public void Can_be_parried()
        {
            // It lands on tick 115. The window is six ticks: opened on 110 it still holds, opened on 109 it does not.
            foreach (var (opens, blocked) in new[] { (109, false), (110, true), (115, true), (116, false) })
            {
                var hunt = Hunt6500();
                hunt.Until(opens).Send(3, Verb.CastW, aim: new Vec2(-1_000, 0)).Until(116);
                Assert.Equal(new[] { (blocked ? SimEventKind.Blocked : SimEventKind.Damage, 115, 76) }, hunt.Ends);
                Assert.Equal(blocked ? 1_200 : 1_124, hunt.Prey.Hp);
                Assert.Empty(hunt.World.FollowingShots);
                // The reward: 10% for 75 blocked, for 210 ticks.
                Assert.Equal(blocked ? new DamageBuff(1_000, 115 + 210) : (DamageBuff?)null, hunt.Prey.DamageBuff);
                if (blocked) Assert.Null(hunt.Prey.Guard);
            }

            // From the front only: 60 degrees to either side of the guard.
            foreach (var (degrees, blocked) in new[] { (0, true), (59, true), (60, true), (61, false), (-60, true), (-61, false), (180, false) })
            {
                var hunt = Hunt6500();
                Vec2 east = Combat.Duel.AtAngle(degrees, 10_000);
                hunt.Until(112).Send(3, Verb.CastW, aim: -east).Until(116);
                Assert.Equal(blocked ? SimEventKind.Blocked : SimEventKind.Damage, Assert.Single(hunt.Ends).Kind);
            }

            // The way it comes counts, not where the archer is by now.
            foreach (int side in new[] { -1, 1 })
            {
                var hunt = Hunt6500();
                hunt.MoveAt(113, () => hunt.Place(0, 9_000, 0)).Until(112).Send(3, Verb.CastW, aim: new Vec2(side * 1_000, 0)).Until(116);
                Assert.Equal(side < 0 ? SimEventKind.Blocked : SimEventKind.Damage, Assert.Single(hunt.Ends).Kind);
            }

            // Who dashes past the shot on the tick of the hit had it in front of him.
            var dash = Range();
            dash.Place(3, 510, 0);
            Follow(dash, default);
            var hit = Assert.Single(dash.Step(() => dash.Place(3, -130, 0)));
            Assert.Equal(new Vec2(-510, 0), hit.ToSource);

            static Hunt Hunt6500() => new Hunt(18_000).Place(0, 0, 0).Place(3, 6_500, 0).Shoot();
        }

        [Fact]
        public void Outlives_its_owner()
        {
            // Nobody else is near, so only the dead archer still sees the target. His bonus is gone, the shot keeps it.
            foreach (int dies in new[] { 107, 110, 115 })
            {
                var hunt = new Hunt(18_000).Place(0, 0, 0).Place(3, 6_500, 0).Shoot();
                hunt.Archer1.DamageBuff = new DamageBuff(4_000, 107);
                hunt.Until(dies);
                hunt.Archer1.Hp = 0;
                Assert.Equal(14_000, Assert.Single(hunt.World.FollowingShots).AttackerBp);
                hunt.Until(150);
                Assert.Null(hunt.Archer1.DamageBuff);
                Assert.Equal(new[] { (SimEventKind.Damage, 115, 106) }, hunt.Ends); // 76 and 40%, rounded down
                Assert.Equal(1, hunt.Events.Single(e => e.Kind == SimEventKind.Damage).SourceId);
            }

            // A bonus that ended before the release, or came after it, is not in it.
            foreach (bool late in new[] { false, true })
            {
                var hunt = new Hunt(18_000).Place(0, 0, 0).Place(3, 6_500, 0).Shoot();
                if (!late) hunt.Archer1.DamageBuff = new DamageBuff(4_000, 106);
                hunt.Until(107);
                if (late) hunt.Archer1.DamageBuff = new DamageBuff(4_000, 300);
                Assert.Equal(new[] { (SimEventKind.Damage, 115, 76) }, hunt.Until(150).Ends);
            }

            // Two archers can kill each other with shots that were both in the air.
            var both = new Hunt(18_000).Place(0, 0, 0).Place(3, 6_500, 0);
            (both.Archer1.Hp, both.Prey.Hp) = (76, 76);
            both.Send(3, Verb.AttackTarget, 1).Shoot().Until(150);
            Assert.Equal((0, 0), (both.Archer1.Hp, both.Prey.Hp));
            Assert.All(both.Ends, e => Assert.Equal((SimEventKind.Damage, 115), (e.Kind, e.Tick)));
        }

        [Fact]
        public void Mirror_and_state()
        {
            // Every field is in the checksum, and a copy shares nothing with its match.
            var hunt = new Hunt(19_000).Place(0, 0, 0).Place(3, 6_500, 300).Shoot().Until(110);
            var world = hunt.World;
            world.AddStructure(TestField.Crossroads.Structures[0]); // see WorldState.WriteTo
            var tried = new List<string>();
            var missed = StateFields.NotInChecksum(world, () => TestWorlds.Checksum(world), tried, new List<string>());
            Assert.True(missed.Count == 0, "Not in WriteTo: " + string.Join(", ", missed));
            Assert.Equal(new[] { "AttackerBp", "CanBeBlocked", "CastId", "CritBp", "Damage", "DistanceSquared", "Id", "IsSecond", "OwnerId", "OwnerTeam", "Place.X", "Place.Y", "SpeedMmPerSec", "StartTick", "TargetId" },
                tried.Where(t => t.StartsWith("WorldState.FollowingShots[0].")).Select(t => t.Split("].")[1]).Order(StringComparer.Ordinal));
            var copy = world.Clone();
            ulong checksum = TestWorlds.Checksum(world);
            Assert.Equal(checksum, TestWorlds.Checksum(copy));
            new Simulation(copy).Step(Array.Empty<StampedCommand>());
            Assert.NotEqual(copy.FollowingShots[0].Place, world.FollowingShots[0].Place);
            Assert.Equal(checksum, TestWorlds.Checksum(world));

            int hits = 0, misses = 0, blocked = 0;
            for (ulong seed = 1; seed <= 12; seed++)
            {
                const int ticks = 1_200, ahead = 70;
                var script = Script(seed, ticks, 0, 1, 2, 3, 4, 5);
                var swapped = CommandScript.Mirrored(script);
                Simulation match = Archers(seed), mirror = Archers(seed);
                var copies = new List<WorldState>();
                var log = new List<ulong>();
                for (int i = 0; i < ticks; i++)
                {
                    if (i % 97 == 0 || (copies.Count < 30 && match.World.FollowingShots.Length > 1)) copies.Add(match.World.Clone());
                    var a = match.Step(script[i]);
                    var b = mirror.Step(swapped[i]);
                    log.Add(TestWorlds.Checksum(match.World));
                    SimulationTests.AssertMirrored(match.World, mirror.World);
                    Assert.Equal(SimulationTests.Outcomes(a, id => id), SimulationTests.Outcomes(b, CommandScript.MirroredId));
                    Count(a);
                }
                Assert.Contains(copies, w => w.FollowingShots.Length > 1);
                foreach (var old in copies.Where(w => w.Tick + ahead <= ticks))
                {
                    int tick = old.Tick;
                    ChecksumLog.AssertSame(log.GetRange(tick, ahead), ChecksumLog.Run(new Simulation(old), script.GetRange(tick, ahead)), tick);
                }

                // Red does exactly what blue does, swapped, in one match. Neither may get ahead.
                var blue = Script(seed, ticks, 0, 1, 2);
                var red = CommandScript.Mirrored(blue);
                var even = Archers(seed);
                for (int i = 0; i < ticks; i++)
                {
                    Count(even.Step(blue[i].Concat(red[i]).ToList()));
                    SimulationTests.AssertMirrored(even.World, even.World);
                }
            }
            Assert.True(hits > 200 && misses >= 3 && blocked >= 1, $"{hits} hits, {misses} misses, {blocked} blocked: too little to compare.");

            // Close together with casts, or spread out with more basics.
            static List<IReadOnlyList<StampedCommand>> Script(ulong seed, int ticks, params int[] seats) =>
                seed % 2 == 0 ? CommandScript.Random(seed, ticks, seats) : CommandScript.RandomWithCasts(seed, ticks, seats);

            void Count(TickData tick)
            {
                hits += tick.Events.Count(e => e.Kind == SimEventKind.Damage && e.Amount == 76);
                misses += tick.Events.Count(e => e.Kind == SimEventKind.Miss);
                blocked += tick.Events.Count(e => e.Kind == SimEventKind.Blocked && e.Amount == 76);
            }

            // One archer of each speed. In every other match they die soon.
            static Simulation Archers(ulong seed)
            {
                int hp = seed % 2 == 0 ? 300 : 60_000;
                var team = new[] { Archer(18_000, hp), Archer(19_000, 2 * hp), Archer(22_000, 3 * hp) };
                return new Simulation(1, team.Concat(team).ToArray());
            }
        }

        [Fact]
        public void Two_that_land_on_one_tick()
        {
            // Both land on tick 115. The archer in the east has the higher cast id, but his way is 50 mm shorter, so his is first.
            // Each case: where he stands, whether the target guards to the west, its HP, and what happens by cast id.
            foreach (var (x, y, guards, hp, expected) in new[]
            {
                (12_950, 0, false, 1_200, new[] { (SimEventKind.Damage, 2), (SimEventKind.Damage, 1) }),
                (12_950, 0, true, 1_200, new[] { (SimEventKind.Damage, 2), (SimEventKind.Blocked, 1) }), // from behind, then from the front
                (12_950, 0, false, 76, new[] { (SimEventKind.Damage, 2) }), // the second finds him dead
                (6_500 - 3_900, 5_200, false, 76, new[] { (SimEventKind.Damage, 1) }), // the same 6500, so the lower cast id is first
                (6_500 - 5_200, 3_900, true, 1_200, new[] { (SimEventKind.Blocked, 1), (SimEventKind.Damage, 2) }), // a guard stops one
            })
            {
                var hunt = new Hunt(18_000).Place(0, 0, 0).Place(1, x, y).Place(3, 6_500, 0);
                hunt.Prey.Hp = hp;
                hunt.Send(1, Verb.AttackTarget, 4).Shoot().Until(112);
                if (guards) hunt.Send(3, Verb.CastW, aim: new Vec2(-1_000, 0));
                hunt.Until(116);
                Assert.Empty(hunt.World.FollowingShots);
                var ends = hunt.Events.Where(e => e.Kind is SimEventKind.Damage or SimEventKind.Blocked or SimEventKind.Miss).ToList();
                Assert.All(ends, e => Assert.Equal(115, e.Tick));
                Assert.Equal(expected, ends.Select(e => (e.Kind, e.CastId)));
            }
        }

        [Fact]
        public void The_slowest_shot_loses_nothing_on_the_way()
        {
            // 1 mm/s is a thirtieth of a millimetre per tick, so 2 mm in its 2 s. Its place counts to the nearest millimetre
            // (SPEC section 32): after 45 ticks it is at 1.5, which is 2.
            foreach (var (distance, isHit) in new[] { (502, true), (503, false) })
            {
                var range = Range(1);
                range.Place(3, distance, 0);
                Follow(range, default);
                range.Finish();
                Assert.Equal(isHit ? new[] { 144 } : Array.Empty<int>(), range.Hits.Select(h => h.Tick));
                Assert.Equal(isHit ? Array.Empty<int>() : new[] { 159 }, range.Events.Select(e => e.Tick));
            }
        }

        [Fact]
        public void Mirrored_and_replayed_on_the_real_map()
        {
            const int ticks = 1_500;
            var map = new NamedMap("test-map", RealMap.Map);
            int hits = 0, misses = 0;
            // Nobody aims at someone he does not see, so a miss is rare. 7 and 9 have one each.
            foreach (ulong seed in new ulong[] { 1, 7, 9 })
            {
                int hp = seed == 1 ? 60_000 : 900; // in the others some die with a shot on its way to them
                var heroes = Enumerable.Repeat(new[] { Archer(18_000, hp), Archer(19_000, hp), Archer(22_000, hp) }, 2).SelectMany(t => t).ToArray();
                var script = CommandScript.Random(seed, ticks, 0, 1, 2, 3, 4, 5);
                var swapped = CommandScript.Mirrored(script);
                var match = new Simulation(seed, heroes, map.Map);
                var mirror = new Simulation(seed, heroes, map.Map);
                var recorder = new ReplayRecorder(match, TestReplays.Rules, map: map);
                for (int i = 0; i < ticks; i++)
                {
                    var tick = recorder.Step(script[i]);
                    mirror.Step(swapped[i]);
                    SimulationTests.AssertMirrored(match.World, mirror.World);
                    hits += tick.Events.Count(e => e.Kind == SimEventKind.Damage && e.Amount == 76);
                    misses += tick.Events.Count(e => e.Kind == SimEventKind.Miss);
                }
                var verdict = ReplayVerifier.Verify(TestReplays.Read(recorder.ToReplay().ToBytes()), TestReplays.Rules, map);
                Assert.True(verdict.Outcome == ReplayOutcome.Match, verdict.Message);
            }
            Assert.True(hits > 100 && misses > 0, $"{hits} hits, {misses} misses: too little to compare.");
        }

        [Fact]
        public void A_teleporting_target_is_not_swept_across_the_map()
        {
            // The shot is between the two places. It turns round and follows him to the new one.
            var range = Range();
            range.Place(3, 6_000, 0);
            var shot = Follow(range, default);
            range.Step();
            range.Step(() => range.Place(3, -4_000, 0));
            Assert.Empty(range.Hits);
            Assert.Equal(new Vec2(0, 0), shot.Position); // 600 there, 600 back
            range.Finish();
            Assert.Equal(107, Assert.Single(range.Hits).Tick); // 3500 more at 600 per tick
        }
    }
}
