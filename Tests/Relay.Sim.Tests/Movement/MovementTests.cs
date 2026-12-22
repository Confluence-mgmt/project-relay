using Relay.Sim.Tests.World;

namespace Relay.Sim.Tests.Movement
{
    public class MovementTests
    {
        private const int Reach = 1000; // two hero radii

        private static readonly IMovementStage Stage = new MovementStage();

        private static Vec2 At(int x, int y) => new Vec2(x, y);
        private static Command Move(int seat, Vec2 to) => new Command(seat, 1, 0, Verb.Move, EntityIds.None, to.X, to.Y);
        private static Command Order(int seat, Verb verb, int target = EntityIds.None) => new Command(seat, 1, 0, verb, target, 0, 0);

        private static void Tick(WorldState world, params Command[] commands)
        {
            var tick = new TickData();
            foreach (var command in commands) tick.Commands.Add(new StampedCommand(world.Tick, command));
            Stage.ApplyOrders(world, tick);
            Stage.Move(world, tick);
            world.Tick++;
        }

        private static void Ticks(WorldState world, int count)
        {
            for (int i = 0; i < count; i++) Tick(world);
        }

        /// <summary>Puts the first heroes on these spots. The others wait far apart from everyone.</summary>
        private static WorldState Placed(params Vec2[] spots)
        {
            var world = TestWorlds.New();
            for (int s = 0; s < world.Heroes.Length; s++) world.Heroes[s].Position = s < spots.Length ? spots[s] : At(-60_000 + 5_000 * s, 39_000);
            return world;
        }

        private static Vec2 Flip(Vec2 v) => new Vec2(-v.X, v.Y);

        /// <summary>East and west swapped: positions, orders and teams.</summary>
        private static WorldState Mirror(WorldState world)
        {
            var mirror = TestWorlds.New();
            foreach (var from in world.Heroes)
            {
                var to = mirror.Heroes[(from.Seat + 3) % 6];
                to.Hp = from.Hp;
                to.Position = Flip(from.Position);
                to.MoveRemainder = Flip(from.MoveRemainder);
                to.Facing = Direction.From(Flip(from.Facing.Offset(Direction.Scale)));
                to.Order = from.Order;
                to.MoveGoal = from.MoveGoal is Vec2 goal ? Flip(goal) : (Vec2?)null;
            }
            return mirror;
        }

        private static string Describe(WorldState world) => string.Join("\n", world.Heroes.Select(h =>
            $"{h.Seat}: {h.Position} {h.MoveRemainder} {h.Order} {h.MoveGoal} {h.Hp}"));

        private static void AssertMirrored(WorldState world, WorldState mirror)
        {
            foreach (var h in world.Heroes)
            {
                var m = mirror.Heroes[(h.Seat + 3) % 6];
                bool same = h.Position == Flip(m.Position) && h.MoveRemainder == Flip(m.MoveRemainder)
                    && h.Order == m.Order && h.MoveGoal == (m.MoveGoal is Vec2 goal ? Flip(goal) : (Vec2?)null)
                    && (h.Facing.X, h.Facing.Y) == (-m.Facing.X, m.Facing.Y);
                if (!same) Assert.Fail($"seat {h.Seat} is not mirrored\n{Describe(world)}\nagainst\n{Describe(mirror)}");
            }
        }

        private static void AssertLegal(WorldState world, string because)
        {
            var living = world.Heroes.Where(h => h.IsAlive).ToArray();
            foreach (var a in living)
            {
                if (!Crossroads.Contains(a.Position)) Assert.Fail($"{because}: outside\n{Describe(world)}");
                foreach (var b in living)
                {
                    long reach = a.Def.RadiusMm + b.Def.RadiusMm;
                    if (a != b && (a.Position - b.Position).LengthSquared < reach * reach)
                        Assert.Fail($"{because}: {a.Seat} and {b.Seat} overlap\n{Describe(world)}");
                }
            }
        }

        [Fact]
        public void One_second_is_exact()
        {
            foreach (var way in new[] { At(1, 0), At(-1, 0), At(0, 1), At(0, -1) })
            {
                var world = Placed(At(0, 0));
                var hero = world.Heroes[0];
                Tick(world, Move(0, At(way.X * 70_000, way.Y * 40_000)));
                Assert.NotEqual(default, hero.MoveRemainder);
                Ticks(world, 29);
                Assert.Equal(At(way.X * 5_500, way.Y * 5_500), hero.Position);
                Assert.Equal(default, hero.MoveRemainder);
            }

            var far = Placed(At(-30_000, 0));
            Tick(far, Move(0, At(70_000, 0)));
            Ticks(far, 299);
            Assert.Equal(At(25_000, 0), far.Heroes[0].Position);

            // Clicking on every tick does not slow the hero down.
            var clicking = Placed(At(-30_000, 0));
            for (int i = 0; i < 300; i++) Tick(clicking, Move(0, At(60_000 + i, 0)));
            Assert.Equal(At(25_000, 0), clicking.Heroes[0].Position);

            var with = Placed(At(0, 0));
            ulong without = TestWorlds.Checksum(with);
            with.Heroes[0].MoveRemainder = At(1, 0);
            Assert.NotEqual(without, TestWorlds.Checksum(with));
        }

        [Fact]
        public void Diagonal_speed()
        {
            foreach (var goal in new[] { At(30_000, 30_000), At(-30_000, 30_000), At(60_000, -7_001), At(3_333, 39_999), At(-50_000, -31_234) })
            {
                var world = Placed(At(0, 0));
                Tick(world, Move(0, goal));
                Ticks(world, 29);
                Assert.InRange(world.Heroes[0].Position.Length, 5_498, 5_502);
            }
        }

        [Fact]
        public void Arrives_exactly()
        {
            foreach (var goal in new[] { At(5_500, 0), At(1, 0), At(0, 183), At(-184, 0), At(3_001, -2_777), At(-9_123, 8_765) })
            {
                var world = Placed(At(0, 0));
                var hero = world.Heroes[0];
                Tick(world, Move(0, goal));
                int ticks = 1;
                for (; hero.MoveGoal != null && ticks < 1000; ticks++) Tick(world);

                Assert.Equal((goal.Length * 30 + 5_499) / 5_500, ticks);
                for (int i = 0; i < 10; i++)
                {
                    Assert.Equal(goal, hero.Position);
                    Assert.Equal(default, hero.MoveRemainder);
                    Assert.Null(hero.MoveGoal);
                    Assert.Equal(OrderKind.None, hero.Order);
                    Tick(world);
                }
            }

            // Clicking the spot under the hero changes nothing, not even the facing.
            var still = Placed(At(0, 0));
            var facing = still.Heroes[0].Facing;
            Tick(still, Move(0, At(0, 0)));
            Assert.Equal(facing, still.Heroes[0].Facing);
            Assert.Null(still.Heroes[0].MoveGoal);

            // Arriving while chasing ends the walk, not the attack.
            var chase = Placed(At(0, 0));
            chase.Heroes[0].Order = OrderKind.Attack;
            chase.Heroes[0].OrderTargetId = 4;
            chase.Heroes[0].MoveGoal = At(100, 0);
            Tick(chase);
            Assert.Null(chase.Heroes[0].MoveGoal);
            Assert.Equal(OrderKind.Attack, chase.Heroes[0].Order);
            Assert.Equal(4, chase.Heroes[0].OrderTargetId);
        }

        [Fact]
        public void Stop_and_replace()
        {
            foreach (var (verb, order) in new[] { (Verb.Stop, OrderKind.None), (Verb.Hold, OrderKind.Hold) })
            {
                var world = Placed(At(0, 0));
                var hero = world.Heroes[0];
                Tick(world, Move(0, At(10_000, 0)));
                Assert.Equal(OrderKind.Move, hero.Order);
                var before = hero.Position;
                Tick(world, Order(0, verb));
                Assert.Equal(before, hero.Position);
                Assert.Null(hero.MoveGoal);
                Assert.Equal(order, hero.Order);
            }

            var turned = Placed(At(0, 0));
            var walker = turned.Heroes[0];
            Tick(turned, Move(0, At(10_000, 0)));
            Tick(turned, Move(0, At(walker.Position.X, 10_000)));
            Assert.Equal(At(walker.Position.X, 10_000), walker.MoveGoal);
            Assert.Equal(183, walker.Position.Y);
            Assert.True(walker.Facing.Y > 999_000);

            // An attack drops the goal and names the target. The next order clears the target.
            Tick(turned, Order(0, Verb.AttackTarget, 5));
            Assert.Equal((OrderKind.Attack, 5, null), (walker.Order, walker.OrderTargetId, walker.MoveGoal));
            Tick(turned, Move(0, At(0, 0)));
            Assert.Equal((OrderKind.Move, EntityIds.None), (walker.Order, walker.OrderTargetId));

            // Two on one tick: the last one wins. Other seats are not touched.
            Tick(turned, Order(0, Verb.Stop), Move(0, At(7_000, 7)), Order(1, Verb.Hold));
            Assert.Equal(OrderKind.Hold, turned.Heroes[1].Order);
            Assert.Equal(OrderKind.Move, walker.Order);
            Assert.Equal(At(7_000, 7), walker.MoveGoal);
        }

        [Theory]
        [InlineData(Verb.CastQ)]
        [InlineData(Verb.CastW)]
        [InlineData(Verb.CastE)]
        [InlineData(Verb.CastR)]
        public void A_cast_leaves_the_order_alone(Verb verb)
        {
            var world = Placed(At(0, 0), At(0, 5_000));
            Tick(world, Move(0, At(10_000, 0)), Order(1, Verb.Hold));
            Tick(world, new Command(0, 2, 0, verb, 4, -500, 500), Order(1, verb));
            Assert.Equal((OrderKind.Move, EntityIds.None, At(10_000, 0)), (world.Heroes[0].Order, world.Heroes[0].OrderTargetId, world.Heroes[0].MoveGoal!.Value));
            Assert.Equal(At(367, 0), world.Heroes[0].Position); // two ticks at 5.5 m/s
            Assert.Equal(OrderKind.Hold, world.Heroes[1].Order);

            world.Heroes[0].OrderTargetId = 4;
            world.Heroes[0].Order = OrderKind.Attack;
            Tick(world, Order(0, verb));
            Assert.Equal((OrderKind.Attack, 4), (world.Heroes[0].Order, world.Heroes[0].OrderTargetId));
        }

        [Fact]
        public void A_slow_hero_walks_slowly()
        {
            var world = Placed(At(0, 0));
            var hero = world.Heroes[0];
            hero.Statuses = new[] { new Status(StatusKind.Slow, 4, 2_000, 999), new Status(StatusKind.Slow, 5, 4_000, 999) };
            Tick(world, Move(0, At(0, 9_000)));
            Ticks(world, 29);
            Assert.Equal(At(0, 3_300), hero.Position); // one second at 60% of 5.5 m/s
            hero.Statuses = new[] { new Status(StatusKind.Slow, 4, 9_000, 999) };
            Ticks(world, 30);
            Assert.Equal(At(0, 3_300 + 2_750), hero.Position); // never below half
            hero.Statuses = Array.Empty<Status>();
            Ticks(world, 15);
            Assert.Equal(At(0, 3_300 + 2_750 + 2_750), hero.Position);
        }

        [Fact]
        public void A_held_hero_stays_and_keeps_its_goal()
        {
            var facing = Direction.From(At(0, -1));
            foreach (var hold in new Action<HeroState>[]
            {
                h => h.Cast = new ActiveCast(1, AbilitySlot.Q, 0, facing),
                h => h.Statuses = new[] { new Status(StatusKind.Root, 4, 0, 999) },
                h => h.Statuses = new[] { new Status(StatusKind.Stun, 4, 0, 999) },
            })
            {
                var world = Placed(At(0, 0));
                var hero = world.Heroes[0];
                hero.Facing = facing;
                hold(hero);
                Tick(world, Move(0, At(1_000, 0)));
                Ticks(world, 5);
                Assert.Equal((At(0, 0), facing, OrderKind.Move, At(1_000, 0)), (hero.Position, hero.Facing, hero.Order, hero.MoveGoal!.Value));

                // Others still push it. Also when it stands on its goal, the order is kept until it is free.
                world.Heroes[1].Position = At(-600, 0);
                Tick(world);
                Assert.Equal(At(200, 0), hero.Position);
                hero.Position = At(1_000, 0);
                Tick(world);
                Assert.Equal(OrderKind.Move, hero.Order);

                hero.Cast = null;
                hero.Statuses = Array.Empty<Status>();
                Tick(world);
                Assert.Equal((OrderKind.None, null), (hero.Order, hero.MoveGoal));
            }
        }

        [Fact]
        public void Separation_is_even_and_mirrored()
        {
            // Even: both are moved the same way, so the middle stays where it was.
            foreach (var offset in new[] { At(400, 0), At(0, 999), At(-311, 503), At(1, 1), At(1, 0), At(700, -700) })
            {
                var world = Placed(At(100, 200), At(100, 200) + offset);
                var mirror = Mirror(world);
                Tick(world);
                Tick(mirror);
                AssertLegal(world, "pair " + offset);
                AssertMirrored(world, mirror);
                Vec2 a = world.Heroes[0].Position, b = world.Heroes[1].Position;
                Assert.Equal(At(200, 400) + offset, a + b);
                Assert.InRange((a - b).Length, Reach, Reach + 3);
            }

            // Exactly touching is not overlapping.
            var touching = Placed(At(0, 0), At(1000, 0));
            Tick(touching);
            Assert.Equal((At(0, 0), At(1000, 0)), (touching.Heroes[0].Position, touching.Heroes[1].Position));

            // Every pair of seats on the exact same point: still even, still mirrored.
            for (int i = 0; i < 6; i++)
            {
                for (int j = i + 1; j < 6; j++)
                {
                    var world = Placed();
                    world.Heroes[i].Position = world.Heroes[j].Position = At(0, 0);
                    var mirror = Mirror(world);
                    Tick(world);
                    Tick(mirror);
                    AssertLegal(world, $"seats {i} and {j} on one point");
                    AssertMirrored(world, mirror);
                    Assert.Equal(At(0, 0), world.Heroes[i].Position + world.Heroes[j].Position);
                }
            }

            // Walking into each other pushes neither back.
            var meeting = Placed(At(-600, 0), default, default, At(600, 0));
            meeting.Heroes[1].Position = At(0, 9_000);
            meeting.Heroes[2].Position = At(0, -9_000);
            Tick(meeting, Move(0, At(9_000, 0)), Move(3, At(-9_000, 0)));
            Vec2? stuck = null;
            for (int i = 0; i < 100; i++)
            {
                Tick(meeting);
                AssertLegal(meeting, "head on");
                stuck ??= meeting.Heroes[0].Position;
                Assert.Equal(stuck, meeting.Heroes[0].Position); // no shaking either
                Assert.Equal(-stuck, meeting.Heroes[3].Position);
            }
        }

        // Crowds at every tightness, in the open, on each edge and in the corners, standing and walking.
        [Fact]
        public void Crowds_never_overlap_and_stay_mirrored()
        {
            var random = new Random(6);
            var centers = new[] { At(0, 0), At(72_000, 0), At(-72_000, 40_000), At(72_000, -40_000), At(-12_345, 40_000), At(33_333, -7_777) };
            for (int round = 0; round < 1_500; round++)
            {
                var center = centers[round % centers.Length];
                int spread = new[] { 0, 1, 5, 200, 1_000, 2_500 }[random.Next(6)];
                bool line = random.Next(4) == 0;
                var world = Placed(Enumerable.Range(0, 6).Select(_ => Clamp(center +
                    At(random.Next(-spread, spread + 1), line ? 0 : random.Next(-spread, spread + 1)))).ToArray());
                foreach (var hero in world.Heroes)
                {
                    if (random.Next(8) == 0) hero.Hp = 0;
                    if (random.Next(2) == 0) continue;
                    hero.Order = OrderKind.Move;
                    hero.MoveGoal = Clamp(center + At(random.Next(-3_000, 3_001), random.Next(-3_000, 3_001)));
                }
                var mirror = Mirror(world);
                for (int t = 0; t < 8; t++)
                {
                    Tick(world);
                    Tick(mirror);
                    AssertLegal(world, $"round {round} tick {t}");
                    AssertMirrored(world, mirror);
                }
            }
        }

        [Fact]
        public void An_occupied_goal_does_not_shake_forever()
        {
            // An idle hero is pushed off the spot, and the walker still stops exactly on it.
            var pushed = Placed(At(-3_000, 0), At(0, 0));
            Tick(pushed, Move(0, At(0, 0)));
            Ticks(pushed, 60);
            Assert.Equal(At(0, 0), pushed.Heroes[0].Position);
            Assert.Null(pushed.Heroes[0].MoveGoal);

            // Everyone wants the same spot. All of them give up, and from then on nothing moves.
            var random = new Random(60);
            for (int round = 0; round < 200; round++)
            {
                var goal = round % 3 == 0 ? At(72_000, 40_000) : round % 3 == 1 ? At(-72_000, 100) : At(50, -70);
                int count = 2 + random.Next(5);
                var world = Placed(Enumerable.Range(0, count).Select(_ => Clamp(goal + At(random.Next(-6_000, 6_001), random.Next(-6_000, 6_001)))).ToArray());
                Tick(world, Enumerable.Range(0, count).Select(s => Move(s, goal)).ToArray());
                Ticks(world, 300);
                Assert.True(world.Heroes.All(h => h.MoveGoal == null && h.Order == OrderKind.None), $"round {round}\n{Describe(world)}");
                Assert.True(world.Heroes.Take(count).All(h => (h.Position - goal).Length <= 5_500), $"round {round}\n{Describe(world)}");
                string settled = Describe(world);
                Ticks(world, 10);
                Assert.Equal(settled, Describe(world));
            }
        }

        [Fact]
        public void Stays_in_bounds()
        {
            foreach (var corner in new[] { At(72_000, 40_000), At(-72_000, 40_000), At(72_000, -40_000), At(-72_000, -40_000) })
            {
                var world = Placed(At(corner.X / 72 * 70, corner.Y / 40 * 39));
                Tick(world, Move(0, corner));
                for (int i = 0; i < 100; i++)
                {
                    Tick(world);
                    AssertLegal(world, "corner " + corner);
                }
                Assert.Equal(corner, world.Heroes[0].Position);
                Assert.Null(world.Heroes[0].MoveGoal);

                // Pushed against the corner by a walker: neither leaves the map.
                world.Heroes[1].Position = At(corner.X / 72 * 70, corner.Y);
                Tick(world, Move(1, corner));
                for (int i = 0; i < 100; i++)
                {
                    Tick(world);
                    AssertLegal(world, "pushed at " + corner);
                }
                Assert.Null(world.Heroes[1].MoveGoal);
            }

            // Stage 1 refuses such a point. If one gets here anyway, the hero walks to the edge and stops.
            var outside = Placed(At(71_000, 0));
            Tick(outside, Move(0, At(int.MaxValue, 0)));
            Ticks(outside, 20);
            Assert.Equal(At(72_000, 0), outside.Heroes[0].Position);
            Assert.Null(outside.Heroes[0].MoveGoal);
        }

        [Fact]
        public void Dead_heroes_stay()
        {
            var world = Placed(At(0, 0), At(1_500, 0));
            var dead = world.Heroes[0];
            dead.MoveGoal = At(5_000, 0);
            dead.Order = OrderKind.Move;
            dead.Hp = 0;
            Tick(world, Move(1, At(-5_000, 0)));
            Tick(world, Move(0, At(0, 9_000)));
            Assert.Equal(At(5_000, 0), dead.MoveGoal); // the command was ignored
            Ticks(world, 28);

            Assert.Equal(At(0, 0), dead.Position);
            // The living one walked straight through at full speed.
            Assert.Equal(At(-4_000, 0), world.Heroes[1].Position);
        }

        private static Vec2 Clamp(Vec2 p) => At(Math.Clamp(p.X, -72_000, 72_000), Math.Clamp(p.Y, -40_000, 40_000));
    }
}
