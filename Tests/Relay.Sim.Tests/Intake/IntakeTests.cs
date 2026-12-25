using Relay.Sim.Tests.Combat;
using Relay.Sim.Tests.Movement;
using Relay.Sim.Tests.World;

namespace Relay.Sim.Tests.Intake
{
    public class IntakeTests
    {
        private static StampedCommand Cmd(int seat, int sequence, int tick = 0, Verb verb = Verb.Stop, int target = 0, int x = 0, int y = 0, int clientTick = 0) =>
            new StampedCommand(tick, new Command(seat, sequence, clientTick, verb, target, x, y));

        private static TickData Accept(WorldState world, params StampedCommand[] arrived)
        {
            var tick = new TickData();
            new CommandIntake().Accept(world, arrived, tick);
            return tick;
        }

        private static StampedCommand[] Burst(int seat, int first, int count) =>
            Enumerable.Range(first, count).Select(sequence => Cmd(seat, sequence)).ToArray();

        private static (int Tick, int Seat, int Sequence)[] Keys(TickData tick) =>
            tick.Commands.Select(c => (c.AcceptedTick, c.Command.Seat, c.Command.Sequence)).ToArray();

        [Fact]
        public void Order_is_tick_seat_sequence()
        {
            var expected = new[] { Cmd(0, 1, 3), Cmd(0, 2, 3), Cmd(5, 1, 3), Cmd(0, 3, 4), Cmd(1, 7, 4), Cmd(1, 10, 4), Cmd(5, 2, 4) };
            var random = new Random(5);
            for (var round = 0; round < 200; round++)
            {
                var world = TestWorlds.New();
                world.Tick = 4;
                var arrived = expected.ToArray();
                random.Shuffle(arrived);
                var before = arrived.ToArray();

                var tick = Accept(world, arrived);

                Assert.Equal(expected, tick.Commands);
                Assert.Empty(tick.Rejections);
                Assert.Equal(before, arrived); // the caller's list is left alone
            }
        }

        /// <summary>F and the buttons have one count for each player. The Smith's stage compares them to know which was pressed last (ruling R121).</summary>
        [Fact]
        public void F_counts_with_the_buttons()
        {
            var world = TestWorlds.New();
            TickData With(params StampedCommand[] arrived)
            {
                var tick = new TickData(world, OpenTerrain.Instance, field: TestField.Crossroads);
                new CommandIntake().Accept(world, arrived, tick);
                return tick;
            }
            var tick = With(Cmd(0, 3, verb: Verb.CastE), Cmd(0, 2, verb: Verb.Claim), Cmd(1, 1, verb: Verb.Claim), Cmd(0, 1, verb: Verb.CastQ), Cmd(0, 4, verb: Verb.LetGo));
            Assert.Equal(new[] { (0, 0, 1), (0, 0, 3) }, Keys(tick));
            Assert.Equal(new[] { (0, 2, SmithOrderKind.Claim), (0, 4, SmithOrderKind.LetGo), (1, 1, SmithOrderKind.Claim) }, tick.SmithOrders.Select(o => (o.Seat, o.Sequence, o.Kind)));
            Assert.Equal((4, 1), (world.Seats[0].LastSequence, world.Seats[1].LastSequence));
            // A number is used once, whoever used it.
            tick = With(Cmd(0, 4, verb: Verb.CastE), Cmd(0, 3, verb: Verb.Claim));
            Assert.Empty(tick.Commands);
            Assert.Empty(tick.SmithOrders);
        }

        [Fact]
        public void Equal_keys_do_not_depend_on_arrival_order()
        {
            // The same tick, seat and sequence with every other field different in turn. More than 16, so the
            // sort leaves its insertion phase, which would hide an unstable tie.
            var same = new List<StampedCommand>();
            foreach (var verb in new[] { Verb.Move, Verb.AttackTarget, (Verb)77 })
                foreach (var target in new[] { 0, 4 })
                    foreach (var x in new[] { -5, 5 })
                        foreach (var y in new[] { int.MinValue, 6 })
                            foreach (var clientTick in new[] { 1, 2 })
                                same.Add(Cmd(2, 1, 0, verb, target, x, y, clientTick));

            var random = new Random(5);
            string? first = null;
            for (var round = 0; round < 200; round++)
            {
                var world = TestWorlds.New();
                var arrived = same.ToArray();
                random.Shuffle(arrived);

                var tick = Accept(world, arrived);

                Assert.Equal(1, tick.Commands.Count + tick.Rejections.Count);
                var result = string.Join(";", tick.Commands.Select(c =>
                        $"{c.Command.Verb} {c.Command.TargetId} {c.Command.AimXMm} {c.Command.AimYMm} {c.Command.ClientTick}"))
                    + "/" + string.Join(";", tick.Rejections.Select(r => r.Reason)) + "/" + TestWorlds.Checksum(world);
                Assert.Equal(first ??= result, result);
            }
        }

        [Fact]
        public void Repeats_do_nothing()
        {
            var world = TestWorlds.New();
            // A repeat inside one batch.
            Assert.Equal(new[] { (0, 1, 5) }, Keys(Accept(world, Cmd(1, 5), Cmd(1, 5))));
            Assert.Equal(5, world.Seats[1].LastSequence);
            Assert.Equal(1, world.Seats[1].CommandLoad);

            // Repeated, older and never valid numbers. Two of them would be refused if they were read.
            world.Tick = 1;
            Accept(world);
            var before = TestWorlds.Checksum(world);
            var tick = Accept(world, Cmd(1, 5, 1, (Verb)99), Cmd(1, 4, 1), Cmd(1, 0, 1), Cmd(1, -1, 1), Cmd(1, int.MinValue, 1, Verb.AttackTarget));
            Assert.Empty(tick.Commands);
            Assert.Empty(tick.Rejections);
            Assert.Equal(before, TestWorlds.Checksum(world));

            // A lower number on a later tick is old as well.
            world.Tick = 3;
            Assert.Equal(new[] { (2, 1, 9) }, Keys(Accept(world, Cmd(1, 8, 3), Cmd(1, 9, 2))));
        }

        [Fact]
        public void A_refused_command_is_answered_once()
        {
            var world = TestWorlds.New();
            Assert.Single(Accept(world, Cmd(0, 1, verb: (Verb)99), Cmd(0, 1, verb: (Verb)99)).Rejections);
            Assert.Equal(1, world.Seats[0].LastSequence);
            Assert.Empty(Accept(world, Cmd(0, 1, verb: (Verb)99)).Rejections);
        }

        [Fact]
        public void Seats_are_independent()
        {
            var world = TestWorlds.New();
            var flood = Burst(0, 1000, 200);

            var tick = Accept(world, flood.Append(Cmd(1, 1)).Append(Cmd(5, 3)).ToArray());

            Assert.Equal(new[] { (0, 1, 1), (0, 5, 3) }, Keys(tick).Where(k => k.Seat != 0));
            Assert.All(tick.Rejections, r => Assert.Equal(0, r.Seat));
            Assert.Equal(new[] { 1199, 1, 0, 0, 0, 3 }, world.Seats.Select(s => s.LastSequence));
            Assert.Equal(new[] { 90, 1, 0, 0, 0, 1 }, world.Seats.Select(s => s.CommandLoad));
        }

        [Fact]
        public void Rate_limit()
        {
            var world = TestWorlds.New();

            // The burst: 90 pass, in sequence order. The rest is dropped and counted.
            var burst = Accept(world, Burst(2, 1, 100));
            Assert.Equal(Enumerable.Range(1, 90), burst.Commands.Select(c => c.Command.Sequence));
            Assert.Equal(Enumerable.Range(91, 10), burst.Rejections.Select(r => r.Sequence));
            Assert.All(burst.Rejections, r => Assert.Equal((2, RejectReason.RateLimited), (r.Seat, r.Reason)));

            // Kept up, 60 per second pass, although 150 per second arrive.
            var sequence = 101;
            var accepted = 0;
            var dropped = 0;
            for (var i = 0; i < 30; i++, sequence += 5)
            {
                world.Tick++;
                var tick = Accept(world, Burst(2, sequence, 5));
                accepted += tick.Commands.Count;
                dropped += tick.Rejections.Count;
            }
            Assert.Equal(60, accepted);
            Assert.Equal(90, dropped);

            // 45 quiet ticks give the whole burst back, and never more than that.
            for (var i = 0; i < 44; i++)
            {
                world.Tick++;
                Accept(world);
            }
            Assert.Equal(2, world.Seats[2].CommandLoad);
            world.Tick += 1;
            Accept(world);
            Assert.Equal(0, world.Seats[2].CommandLoad);
            world.Tick += 1;
            Assert.Equal(90, Accept(world, Burst(2, sequence, 200)).Commands.Count);
        }

        [Fact]
        public void Sixty_per_second_is_never_limited()
        {
            var world = TestWorlds.New();
            for (var i = 0; i < 300; i++, world.Tick++)
            {
                var pair = Burst(3, 1 + 2 * i, 2);
                // Honest clients send everything twice.
                Assert.Empty(Accept(world, pair.Concat(pair).ToArray()).Rejections);
            }
        }

        [Fact]
        public void Rate_is_checked_before_the_content()
        {
            var world = TestWorlds.New();
            var bad = Enumerable.Range(1, 91).Select(s => Cmd(0, s, verb: (Verb)99)).ToArray();
            var reasons = Accept(world, bad).Rejections.Select(r => r.Reason).ToArray();
            Assert.Equal(Enumerable.Repeat(RejectReason.UnknownVerb, 90).Append(RejectReason.RateLimited), reasons);
        }

        [Theory]
        [InlineData(0, 0, 0, 0, RejectReason.UnknownVerb)]
        [InlineData(9, 0, 0, 0, RejectReason.UnknownVerb)]
        [InlineData(-1, 0, 0, 0, RejectReason.UnknownVerb)]
        [InlineData((int)Verb.AttackTarget, 0, 0, 0, RejectReason.MissingTarget)]
        [InlineData((int)Verb.AttackTarget, 7, 0, 0, RejectReason.MissingTarget)]
        [InlineData((int)Verb.AttackTarget, int.MinValue, 0, 0, RejectReason.MissingTarget)]
        [InlineData((int)Verb.AttackTarget, 1, 0, 0, RejectReason.TargetIsAlly)]
        [InlineData((int)Verb.AttackTarget, 3, 0, 0, RejectReason.TargetIsAlly)]
        [InlineData((int)Verb.Move, 0, 72_001, 0, RejectReason.AimOutsideMap)]
        [InlineData((int)Verb.Move, 0, 0, -40_001, RejectReason.AimOutsideMap)]
        [InlineData((int)Verb.Move, 0, int.MinValue, int.MaxValue, RejectReason.AimOutsideMap)]
        public void Rejections_name_a_reason(int verb, int target, int x, int y, RejectReason reason)
        {
            var world = TestWorlds.New();
            var tick = Accept(world, Cmd(0, 1, 0, (Verb)verb, target, x, y), Cmd(0, 2));

            var rejection = Assert.Single(tick.Rejections);
            Assert.Equal((0, 1, reason), (rejection.Seat, rejection.Sequence, rejection.Reason));
            // The next command is still obeyed.
            Assert.Equal(new[] { (0, 0, 2) }, Keys(tick));
        }

        [Fact]
        public void Unseen_looks_like_missing()
        {
            // The camps are there from tick 300. Whoever is asked for stands at the place, and the hero 12 m west of it.
            foreach (var (place, revealed, isSeen) in new[]
            {
                (new Vec2(12_000, 0), false, true), (new Vec2(12_001, 0), false, false),
                (new Vec2(0, 19_000), false, false), // in brush, 3 m away
                (new Vec2(0, 19_000), true, true), // and lately he hit someone from there
            })
            {
                var battle = new UnitBattle().Until(301);
                var world = battle.World;
                Vec2 near = place.Y == 0 ? new Vec2(0, 0) : new Vec2(0, 15_900);
                world.Heroes[0].Position = near;
                world.Heroes[4].Position = place;
                if (revealed) world.Heroes[4].BrushRevealEndTick = 302;
                int minion = battle.Minion(Team.Red, place.X, place.Y);
                world.Camps[1].Place = place;
                var sight = new SightMap(Array.Empty<MapRect>(), new[] { new MapRect(new Vec2(-3_000, 17_500), new Vec2(3_000, 20_500)) });
                foreach (int target in new[] { 5, minion, TestField.WestShell })
                {
                    if (revealed && target != 5) continue; // only heroes are revealed
                    var asked = AcceptOn(world.Clone(), sight, Cmd(0, 1, 301, Verb.AttackTarget, target));
                    if (isSeen)
                    {
                        Assert.Equal(target, Assert.Single(asked.Commands).Command.TargetId);
                        Assert.Empty(asked.Rejections);
                        continue;
                    }
                    // Not the answer, and not one bit of what is remembered about the player.
                    WorldState mine = world.Clone(), madeUp = world.Clone();
                    asked = AcceptOn(mine, sight, Cmd(0, 1, 301, Verb.AttackTarget, target));
                    var missing = AcceptOn(madeUp, sight, Cmd(0, 1, 301, Verb.AttackTarget, 98_765));
                    Assert.Empty(asked.Commands);
                    Assert.Equal(missing.Rejections, asked.Rejections);
                    Assert.Equal(RejectReason.MissingTarget, Assert.Single(asked.Rejections).Reason);
                    Assert.Equal(TestWorlds.Checksum(madeUp), TestWorlds.Checksum(mine));
                }
                // An ally sees for him. Structures never move, so everyone knows them.
                world.Heroes[2].Position = place;
                Assert.Empty(AcceptOn(world, sight, Cmd(0, 1, 301, Verb.AttackTarget, 5), Cmd(0, 2, 301, Verb.AttackTarget, TestField.RedCore)).Rejections);
            }

            static TickData AcceptOn(WorldState world, SightMap sight, params StampedCommand[] arrived)
            {
                var tick = new TickData(world, OpenTerrain.Instance, sight);
                new CommandIntake().Accept(world, arrived, tick);
                return tick;
            }
        }

        [Fact]
        public void Good_commands_pass_unchanged()
        {
            var world = TestWorlds.New();
            for (int seat = 0; seat < 6; seat++) world.Heroes[seat].Position = new Vec2(1_000 * seat, 0); // in sight of each other
            world.Heroes[0].Hp = 0; // a dead hero's commands pass, later stages ignore them
            world.Heroes[4].Hp = 0; // a dead target exists, combat clears the order
            var good = new[]
            {
                Cmd(0, 1, 0, Verb.Move, 0, 72_000, -40_000, 9),
                Cmd(0, 2, 0, Verb.AttackTarget, 4, int.MaxValue, int.MaxValue),
                Cmd(0, 3, 0, Verb.AttackTarget, 5),
                Cmd(0, 4, 0, Verb.Stop, 99, int.MaxValue, 0),
                Cmd(0, 5, 0, Verb.Hold, 99, int.MaxValue, 0),
                // A cast passes with any aim. Whether the hero can do it is not up to the intake.
                Cmd(1, 1, 0, Verb.CastQ),
                Cmd(1, 2, 0, Verb.CastW, 99, int.MinValue, int.MaxValue),
                Cmd(1, 3, 0, Verb.CastE, 0, -72_001, 0),
                Cmd(1, 4, 0, Verb.CastR, 0, 0, 40_001),
                Cmd(3, 1, 0, Verb.AttackTarget, 1),
            };

            var tick = Accept(world, good);

            Assert.Equal(good, tick.Commands);
            Assert.Empty(tick.Rejections);
        }

        [Fact]
        public void Caller_bugs_throw_and_change_nothing()
        {
            var world = TestWorlds.New();
            world.Tick = 10;
            world.Seats[0].CommandLoad = 8;
            var before = TestWorlds.Checksum(world);
            foreach (var bad in new[] { Cmd(-1, 1, 10), Cmd(6, 1, 10), Cmd(0, 1, 11) })
            {
                var tick = new TickData();
                Assert.Throws<ArgumentException>(() => new CommandIntake().Accept(world, new[] { Cmd(0, 1, 10), bad }, tick));
                Assert.Empty(tick.Commands);
                Assert.Equal(before, TestWorlds.Checksum(world));
            }
        }
    }
}
