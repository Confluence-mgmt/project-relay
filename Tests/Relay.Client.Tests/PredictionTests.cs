using System.Reflection;
using Relay.Content;
using Relay.Protocol;
using Relay.Sim;

namespace Relay.Client.Tests
{
    public class PredictionTests
    {
        private const int OneTickMs = 40; // and a frame

        private static readonly Vec2 Start = new(0, 0);

        // The player alone in the middle. The others are far away.
        private static SmallServer Alone(int roundTripMs = 140, MatchMap? map = null) =>
            Ready(new SmallServer(roundTripMs, map: map, setUp: w => w.Heroes[0].Position = Start));

        // With an enemy this far to the east.
        private static SmallServer Facing(int distanceMm, int roundTripMs = 140, Action<WorldState>? setUp = null) =>
            Ready(new SmallServer(roundTripMs, setUp: w =>
            {
                w.Heroes[0].Position = Start;
                w.Heroes[3].Position = new Vec2(distanceMm, 0);
                setUp?.Invoke(w);
            }));

        private static SmallServer Ready(SmallServer server)
        {
            server.Run(1_000);
            Assert.Equal(ClientStatus.Playing, server.Client.Status);
            Assert.Empty(server.Corrections);
            return server;
        }

        private static int Largest(SmallServer server) => server.Corrections.Select(c => c.SizeMm).DefaultIfEmpty().Max();

        private static long Apart(Vec2 a, Vec2 b) => (a - b).Length;

        [Fact]
        public void Starts_at_once()
        {
            var walk = Alone();
            Assert.Equal(Start, walk.Own.Position);
            Assert.True(walk.Client.Move(new Vec2(0, 9_000)));
            walk.Run(OneTickMs);
            Assert.InRange(walk.Own.Position.Y, 1, 400);
            Assert.Equal(new Vec2(0, Direction.Scale), walk.Own.Facing);
            Assert.Equal(Start, walk.Me.Position); // the server knows nothing yet
            walk.Run(4_000);
            Assert.Equal(new Vec2(0, 9_000), walk.Own.Position);
            Assert.Equal(walk.Me.Position, walk.Own.Position);

            var attack = Facing(1_900);
            Assert.True(attack.Client.Attack(4));
            attack.Run(OneTickMs);
            Assert.Equal(4, attack.Own.Windup!.Value.TargetId);
            Assert.InRange(attack.Own.Tick, attack.Own.Windup.Value.StartTick, attack.Own.Windup.Value.StartTick + 2);
            Assert.Null(attack.Me.Windup);
            // The server does the same, on the tick the client said, or right next to it.
            int expected = attack.Own.Windup.Value.StartTick;
            Assert.True(attack.RunUntil(() => attack.Me.Windup.HasValue, 200));
            Assert.InRange(attack.Me.Windup!.Value.StartTick, expected - 1, expected + 1);
        }

        /// <summary>He steps after someone who walks out of reach during the windup. The own game does the same, at once and without a jump.</summary>
        [Theory]
        [InlineData(30, false)]
        [InlineData(80, false)]
        [InlineData(30, true)]
        [InlineData(80, true)]
        public void Steps_after_the_target_in_the_windup(int roundTripMs, bool hides)
        {
            var server = Facing(1_000, roundTripMs);
            server.World.Heroes[3].Order = OrderKind.Move;
            server.World.Heroes[3].MoveGoal = new Vec2(20_000, 0);
            server.Run(100); // the snapshots have to show first that he walks
            Assert.True(server.Client.Attack(4));
            Assert.True(server.RunUntil(() => server.Own.Windup.HasValue, 200));
            Vec2 before = server.Own.Position;
            if (hides)
            {
                Assert.True(server.RunUntil(() => server.Me.Windup.HasValue, 200));
                server.Hidden.Add(4);
            }
            Assert.True(server.RunUntil(() => server.Own.Windup == null, 400));
            Assert.InRange(server.Own.Position.X - before.X, 300, 1_300);
            server.Run(hides ? 100 : 400); // the rules of the server still see him, so after the blow the two go different ways
            Assert.Equal(0, server.Own.Snaps);
            // Seen all the time there is nothing to put right at all. The pretended brush is unknown to the rules of the server, so there one step or two are.
            Assert.InRange(Largest(server), 0, hides ? 2 * 184 : 0);
            if (!hides) Assert.Contains(server.Events, e => e.Kind == SimEventKind.Damage && e.TargetId == 4);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(30)]
        [InlineData(80)]
        [InlineData(140)]
        [InlineData(250)]
        public void A_player_who_clicks_all_the_time_is_hardly_corrected(int roundTripMs)
        {
            var server = Alone(roundTripMs);
            var random = new RandomStream(3, "clicks");
            for (int i = 0; i < 60; i++)
            {
                server.Client.Move(new Vec2(random.Next(20_000) - 10_000, random.Next(20_000) - 10_000));
                server.Run(50 + random.Next(500));
            }
            // An order can be read a tick sooner or later than expected. That is all.
            Assert.Equal(0, server.Own.Snaps);
            Assert.InRange(server.Own.Corrections, 0, 40);
            Assert.InRange(Largest(server), 0, 2 * 184);
            server.Run(5_000);
            Assert.Equal(server.Me.Position, server.Own.Position);
        }

        [Fact]
        public void Corrects_smoothly()
        {
            var server = Alone();
            server.Client.Move(new Vec2(0, 20_000));
            server.Run(600);
            server.Corrections.Clear();

            // The server puts it a little to the side. The client learns of it while an order is on its way.
            server.Me.Position += new Vec2(400, 0);
            server.Client.Move(new Vec2(-20_000, server.Own.Position.Y));
            Vec2 last = server.Own.Position;
            long mostPerFrame = 0;
            bool turned = false;
            server.Run(245, () =>
            {
                mostPerFrame = Math.Max(mostPerFrame, Apart(server.Own.Position, last));
                last = server.Own.Position;
                turned |= server.Own.Facing.X < 0;
            });
            Assert.True(turned);
            Assert.True(server.Own.Facing.X < 0, "the order without an answer was repeated");
            var small = Assert.Single(server.Corrections, c => c.SizeMm > 300);
            Assert.False(small.IsSnap);
            Assert.Equal(0, server.Own.Snaps);
            // 400 mm in 100 ms is 20 in a frame of 5 ms, and it walks 28 meanwhile. It never jumps.
            Assert.InRange(mostPerFrame, 27, 27 + 45);

            // Far away: at once, and it is counted.
            server.Run(1_000);
            server.Corrections.Clear();
            server.Me.Position += new Vec2(0, 3_000);
            Assert.True(server.RunUntil(() => server.Own.Snaps == 1, 300));
            Assert.True(Assert.Single(server.Corrections).IsSnap);
            Assert.InRange(server.Corrections[0].SizeMm, 2_700, 3_100);
            // As far ahead of the server as it was before, but on the same line.
            Assert.InRange(server.Own.Position.Y, server.Me.Position.Y - 300, server.Me.Position.Y + 300);
        }

        [Fact]
        public void An_error_is_gone_after_a_tenth_of_a_second()
        {
            var server = Alone(roundTripMs: 0);
            server.Me.Position += new Vec2(300, 0);
            Assert.True(server.RunUntil(() => server.Own.Corrections == 1, 200));
            Assert.InRange(server.Own.Position.X, 0, 20);
            server.Run(50);
            Assert.InRange(server.Own.Position.X, 120, 180);
            server.Run(50);
            Assert.Equal(300, server.Own.Position.X);
            Assert.Equal((1, 0), (server.Own.Corrections, server.Own.Snaps));
        }

        /// <summary>One wrong place, seen in frames of 5 ms. The error is counted whatever is drawn.</summary>
        [Theory]
        [InlineData(300, 100, 0, 0)]
        [InlineData(499, 100, 0, 0)]
        [InlineData(500, 200, 1, 0)]
        [InlineData(643, 200, 1, 0)] // one step of Phantom Step
        [InlineData(1_300, 200, 1, 0)]
        [InlineData(1_301, 0, 1, 1)]
        [InlineData(4_000, 0, 1, 1)]
        public void Glides_up_to(int errorMm, int goneAfterMs, int counted, int hops)
        {
            foreach (int side in new[] { 1, -1 })
            {
                var server = Alone(roundTripMs: 0);
                server.Me.Position += new Vec2(side * errorMm, 0);
                Assert.True(server.RunUntil(() => server.Own.Corrections == 1, 200));
                var correction = Assert.Single(server.Corrections);
                Assert.Equal((errorMm, counted == 1, hops == 1), (correction.SizeMm, correction.IsSnap, correction.IsHop));
                Assert.Equal((counted, hops), (server.Own.Snaps, server.Own.Hops));
                int Left() => errorMm - side * server.Own.Position.X;
                if (goneAfterMs == 0)
                {
                    Assert.Equal(0, Left());
                    continue;
                }
                Assert.InRange(Left(), errorMm - 1, errorMm); // nothing has moved yet
                server.Run(goneAfterMs / 2);
                Assert.InRange(Left(), errorMm * 45 / 100, errorMm * 55 / 100);
                server.Run(goneAfterMs / 2 - 5);
                Assert.InRange(Left(), 1, errorMm / 10);
                server.Run(5);
                Assert.Equal(0, Left());
                Assert.Equal(1, server.Own.Corrections);
            }
        }

        /// <summary>
        /// One mistake after the other, in any direction and of any size, some before the last one has glided away. What is drawn is never further off
        /// than the limit, it never jumps by less than that, and each mistake is counted by its own size.
        /// </summary>
        [Fact]
        public void Never_drawn_further_off_than()
        {
            int glides = 0, hopsOfSmallOnes = 0, late = 0;
            for (ulong seed = 1; seed <= 20; seed++)
            {
                var server = Alone(roundTripMs: 0);
                var random = new RandomStream(seed, "pushes");
                Vec2 drawn = server.Own.Position;
                int most = 0, corrections = 0;
                for (int i = 0; i < 40; i++)
                {
                    int size = random.Next(3) switch { 0 => 50 + random.Next(400), 1 => 500 + random.Next(800), _ => 200 + random.Next(1_500) };
                    server.Me.Position += Direction.From(new Vec2(random.Next(2_001) - 1_000, random.Next(2_001) - 1_000)).Offset(size);
                    server.Run(20 + random.Next(16) * 10, () =>
                    {
                        // The hero stands still, so what is not the place of the server is the glide. A snapshot can be on its way.
                        int off = (int)(server.Own.Position - server.Client.State.Newest!.Find(1)!.Value.Position).Length;
                        int step = (int)(server.Own.Position - drawn).Length;
                        bool isHop = server.Corrections.Count > corrections && server.Corrections[^1].IsHop;
                        if (server.Corrections.Count > corrections && !isHop) glides++;
                        if (isHop && server.Corrections[^1].SizeMm < OwnHero.HopMm) hopsOfSmallOnes++;
                        most = Math.Max(most, off);
                        // 1.3 m in 200 ms are 33 in a frame. Several at once may add up.
                        if (!isHop) Assert.True(step <= 140, $"seed {seed}: {step} mm in one frame without a hop");
                        else Assert.Equal(0, off);
                        (drawn, corrections) = (server.Own.Position, server.Corrections.Count);
                    });
                }
                Assert.InRange(most, 500, OwnHero.HopMm);
                Assert.Equal((server.Corrections.Count(c => c.SizeMm >= 500), server.Corrections.Count(c => c.IsHop)), (server.Own.Snaps, server.Own.Hops));
                Assert.All(server.Corrections, c => Assert.True(!c.IsHop || c.IsSnap || c.SizeMm < 500));
                server.Run(200);
                late += (int)(server.Own.Position - server.Me.Position).Length;
            }
            Assert.True(glides > 300 && hopsOfSmallOnes > 20, $"{glides} glides, {hopsOfSmallOnes} hops because of what was left");
            Assert.Equal(0, late); // nothing is left after the time of the longest
        }

        /// <summary>
        /// After a hole in the line many snapshots come at once. The small mistakes among them, which took something off the large ones, are gone after
        /// 100 ms, and the large ones are not. Alone they would be more than two metres.
        /// </summary>
        [Fact]
        public void Small_mistakes_that_are_gone_first_do_not_push_him_out()
        {
            var (client, channel, world) = ByHand(10);
            var me = world.Heroes[0];
            void Push(int mm)
            {
                me.Position += new Vec2(mm * 3 / 5, mm * 4 / 5);
                world.Tick += 2;
                channel.FromServer(Told(world));
            }
            Push(1_260);
            for (int i = 0; i < 6; i++)
            {
                Push(-495);
                Push(500);
            }
            client.Update(400);
            Assert.Equal((13, 0), (client.Own!.Corrections, client.Own.Hops));
            Assert.Equal(13, Slides(client));
            long most = 0, atTheLimit = 0;
            for (int ms = 400; ms <= 600; ms += 5)
            {
                client.Update(ms);
                long off = Apart(client.Own.Position, me.Position);
                most = Math.Max(most, off);
                if (off >= OwnHero.HopMm - 2) atTheLimit++;
                if (ms == 500) Assert.Equal(7, Slides(client));
            }
            Assert.InRange(most, OwnHero.HopMm - 2, OwnHero.HopMm);
            Assert.True(atTheLimit > 10, "it was longer than that and is cut");
            Assert.Equal(me.Position, client.Own.Position);
            Assert.Equal(0, Slides(client));
        }

        // How many mistakes are still on their way. Finished ones do not stay.
        private static int Slides(MatchClient client) =>
            ((System.Collections.ICollection)typeof(OwnHero).GetField("_slides", BindingFlags.NonPublic | BindingFlags.Instance)!.GetValue(client.Own)!).Count;

        /// <summary>When the guess went wrong, he is where the server says, and that is where skills are aimed from.</summary>
        [Fact]
        public void Aims_from_what_was_said_when_the_guess_went_wrong()
        {
            var (client, channel, world) = ByHand(10);
            world.Heroes[0].Position = new Vec2(4_000, 500);
            world.Tick = MatchReplay.MaxTicks + 2; // no match gets there, so nothing of it is played
            channel.FromServer(Told(world));
            client.Update(77);
            Assert.Equal((1, false, new Vec2(4_000, 500)), (client.Own!.Faults, client.Own.IsPredicting, client.Own.Position));
            Assert.True(client.CastAt(AbilitySlot.Q, new Vec2(4_300, 900)));
            for (int ms = 80; ms < 200; ms += 10) client.Update(ms);
            var sent = channel.Commands.Last().Message.Commands[^1];
            Assert.Equal((Verb.CastQ, 300, 400), (sent.Verb, sent.AimXMm, sent.AimYMm));
        }

        /// <summary>A small mistake does not hold up the end of a big one that is on its way.</summary>
        [Fact]
        public void Each_mistake_glides_in_its_own_time()
        {
            var server = Alone(roundTripMs: 0);
            server.Me.Position += new Vec2(1_000, 0);
            Assert.True(server.RunUntil(() => server.Own.Corrections == 1, 200));
            long first = server.Now;
            for (int i = 0; i < 2; i++)
            {
                server.Me.Position += new Vec2(0, 60);
                Assert.True(server.RunUntil(() => server.Own.Corrections == 2 + i, 200));
            }
            server.Run((int)(first + 200 - server.Now));
            Assert.Equal(1_000, server.Own.Position.X);
            Assert.InRange(server.Own.Position.Y, 60, 119);
            server.Run(100);
            Assert.Equal(new Vec2(1_000, 120), server.Own.Position);
        }

        /// <summary>
        /// Only the picture glides. A skill on the cursor goes the way from where he is, and the same press goes the same way whether he glides or not.
        /// Reach and orders are worked out at the true place too.
        /// </summary>
        [Fact]
        public void Aims_from_the_truth()
        {
            var server = Alone(roundTripMs: 0);
            server.Me.Position += new Vec2(0, 1_200);
            Assert.True(server.RunUntil(() => server.Own.Corrections == 1, 200));
            server.Run(20);
            Assert.InRange(server.Own.Position.Y, 0, 300); // drawn more than 90 cm off
            Assert.Equal(server.Me.Position, server.Small.Heroes[0].Position);

            // Straight to the east of where he is, and not of where he is drawn.
            var cursor = new Vec2(3_000, 1_200);
            Assert.True(server.Client.CastAt(AbilitySlot.Q, cursor));
            server.Run(OneTickMs);
            Assert.Equal(new Vec2(Direction.Scale, 0), server.Own.Cast!.Value.Aim);
            Assert.InRange(server.Own.Position.Y, 0, 700);
            Assert.True(server.RunUntil(() => server.Me.Cast.HasValue, 300));
            Assert.Equal((Direction.Scale, 0), (server.Me.Cast!.Value.Aim.X, server.Me.Cast.Value.Aim.Y));

            // A client without the rules knows only what the server said.
            var channel = new FakeChannel();
            var plain = new MatchClient(channel, 7, 0);
            Assert.False(plain.CastAt(AbilitySlot.Q, cursor));
            plain.Update(0);
            channel.FromServer(new SeatMessage(0));
            channel.FromServer(Snapshots.At(10));
            plain.Update(5);
            Vec2 stands = plain.State.Newest!.Find(1)!.Value.Position;
            Assert.True(plain.CastAt(AbilitySlot.Q, stands + new Vec2(0, -700)));
            plain.Update(50);
            var sent = channel.Commands.Last().Message.Commands[^1];
            Assert.Equal((Verb.CastQ, 0, -700), (sent.Verb, sent.AimXMm, sent.AimYMm));
        }

        /// <summary>He is drawn a metre short of his reach while he glides, and strikes at once, because he is not short of it.</summary>
        [Fact]
        public void Strikes_from_the_truth()
        {
            var server = Facing(3_100, roundTripMs: 0);
            server.Me.Position += new Vec2(1_200, 0);
            Assert.True(server.RunUntil(() => server.Own.Corrections == 1, 200));
            Assert.True(server.Client.Attack(4));
            server.Run(OneTickMs);
            Assert.InRange(server.Own.Position.X, 0, 600);
            Assert.NotNull(server.Own.Windup);
            Assert.Equal(1_200, server.Small.Heroes[0].Position.X);
        }

        [Fact]
        public void A_glide_goes_on_when_the_match_ends_and_starts_nowhere_new()
        {
            foreach (int error in new[] { 900, 2_000 })
            {
                var (client, channel, world) = ByHand(10);
                world.Tick = 12;
                channel.FromServer(Told(world));
                client.Update(77);
                world.Heroes[0].Position += new Vec2(error, 0);
                world.Tick = 14;
                channel.FromServer(Told(world));
                channel.FromServer(new FinishMessage(7, MatchOutcome.Draw, FinishReason.TimeLimit, 14, 1));
                client.Update(143);
                Assert.InRange(client.Own!.Position.X, error > OwnHero.HopMm ? error : 0, error > OwnHero.HopMm ? error : 5);
                client.Update(243);
                Assert.InRange(client.Own.Position.X, error > OwnHero.HopMm ? error : 400, error > OwnHero.HopMm ? error : 500);
                client.Update(343);
                Assert.Equal(error, client.Own.Position.X);
            }
        }

        [Fact]
        public void Whoever_is_back_at_the_fountain_brings_no_glide_along()
        {
            var (client, channel, world) = ByHand(10);
            var me = world.Heroes[0];
            void Tell(int tick, int ms)
            {
                world.Tick = tick;
                channel.FromServer(Told(world));
                client.Update(ms);
            }
            Tell(12, 77);
            me.Position += new Vec2(1_200, 0);
            Tell(14, 143);
            me.Hp = 0;
            Tell(16, 210);
            Assert.InRange(client.Own!.Position.X, 100, 900); // still on its way
            me.Hp = me.MaxHp;
            me.Position = new Vec2(-68_000, 2_000);
            Tell(18, 270);
            Assert.Equal((new Vec2(-68_000, 2_000), 1, 0), (client.Own.Position, client.Own.Corrections, client.Own.Hops));
        }

        [Fact]
        public void Never_invents_an_outcome()
        {
            // The client is told of one enemy with almost no HP, and then nothing any more. It hits him with everything it has.
            var server = Facing(1_500, setUp: w => w.Heroes[3].Hp = 1);
            server.IsSilent = true;
            server.Run(140);
            var before = server.Client.State.Newest!;
            Assert.True(server.Client.Attack(4));
            server.Run(260); // a windup takes 200, and Q would not start in it
            Assert.Null(server.Own.Windup);
            Assert.True(server.Client.Cast(AbilitySlot.W, new Vec2(1, 0)));
            server.Run(50);
            Assert.True(server.Client.Cast(AbilitySlot.Q, new Vec2(1, 0)));
            server.Run(100);
            Assert.Equal(AbilitySlot.Q, server.Own.Cast!.Value.Slot);
            server.Run(1_000);
            Assert.Equal(0, server.World.Heroes[3].Hp); // at the server he is dead

            // Here nothing is known of that.
            var state = server.Client.State;
            Assert.Same(before, state.Newest);
            Assert.Equal(1, state.Newest!.Find(4)!.Value.Hp);
            Assert.All(state.Newest.Own!.Abilities, a => Assert.Equal(0, a.NextChargeTick));
            Assert.Null(state.Newest.Own.GuardEndTick);
            Assert.False(state.TryTakeEvent(out _));
            Assert.Null(state.Result);

            // And whoever draws the own hero cannot even ask it.
            var words = typeof(OwnHero).GetProperties().Select(p => p.Name).Order();
            Assert.Equal(new[] { "Cast", "Corrections", "Facing", "Faults", "Hops", "IsKnown", "IsPredicting", "LastFault", "Position", "Snaps", "Tick", "Windup" }, words);
        }

        [Fact]
        public void A_cast_the_server_refuses_is_taken_back()
        {
            // The dash is spent at the server, and the client does not know it yet.
            var server = Alone();
            server.Me.Abilities[(int)AbilitySlot.E] = new AbilityState(0, server.World.Tick + 200, 0);
            server.Client.Cast(AbilitySlot.E, new Vec2(1, 0));
            server.Run(OneTickMs);
            Assert.True(server.Own.Position.X > 100);
            server.Run(500);
            Assert.Equal(Start, server.Own.Position);
            Assert.True(server.Own.Snaps + server.Own.Corrections > 0);
            Assert.Null(server.Own.Cast);
        }

        [Fact]
        public void Dashes_and_walking_fists_are_right_from_the_start()
        {
            var server = Alone();
            server.Client.Move(new Vec2(0, 30_000));
            server.Run(500);
            server.Client.Cast(AbilitySlot.Q, new Vec2(1, 0));
            server.Run(300);
            // Ruling R33: it walks on and looks along its aim. A click turns the walk and not the look.
            Assert.Equal(new Vec2(Direction.Scale, 0), server.Own.Facing);
            Vec2 at = server.Own.Position;
            server.Client.Move(new Vec2(0, -30_000));
            server.Run(300);
            Assert.True(server.Own.Position.Y < at.Y - 1_000);
            Assert.Equal(new Vec2(Direction.Scale, 0), server.Own.Facing);
            server.Run(1_500);
            server.Client.Cast(AbilitySlot.E, new Vec2(-1, 0));
            server.Run(OneTickMs);
            Assert.True(server.Own.Position.X < -100);
            Assert.Equal(0, server.Own.Snaps);
        }

        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public void A_waiting_cast_is_expected_and_a_click_keeps_it(bool stops)
        {
            var server = Alone();
            server.Client.Cast(AbilitySlot.Q, new Vec2(1, 0));
            Assert.True(server.RunUntil(() => server.Me.Cast.HasValue, 300));
            int start = server.Me.Cast!.Value.StartTick;
            // Three ticks too early, by the client's own time.
            Assert.True(server.RunUntil(() => server.Own.Tick > start + 57 - 3.2, 3_000));
            server.Client.Cast(AbilitySlot.E, new Vec2(0, 1));
            server.Run(OneTickMs);
            if (stops) server.Client.Stop();
            else server.Client.Move(new Vec2(-20_000, 0)); // ruling R38
            server.Run(700);
            bool hasDashed = server.Events.Any(e => e.Kind == SimEventKind.CastStarted && e.Amount == (int)AbilitySlot.E);
            Assert.Equal(!stops, hasDashed);
            Assert.Equal(0, server.Own.Snaps);
            Assert.InRange(Largest(server), 0, 2 * 370);
        }

        /// <summary>A press in the windup of a basic comes at once here too, and the server agrees.</summary>
        [Theory]
        [InlineData(AbilitySlot.Q)]
        [InlineData(AbilitySlot.E)]
        [InlineData(AbilitySlot.R)]
        public void A_press_in_the_windup_is_right_from_the_start(AbilitySlot slot)
        {
            foreach (int roundTripMs in new[] { 30, 80, 140 })
            {
                var server = Known(Facing(1_900, roundTripMs));
                server.Client.Attack(4);
                Assert.True(server.RunUntil(() => server.Own.Windup.HasValue, 200));
                server.Run(100);
                Assert.True(server.Own.Windup.HasValue);
                server.Client.Cast(slot, new Vec2(0, 1));
                server.Run(OneTickMs);
                Assert.Null(server.Own.Windup);
                Assert.Equal(slot, server.Own.Cast!.Value.Slot);
                server.Run(1_000);
                Assert.Contains(server.Events, e => e.Kind == SimEventKind.AttackCancelled);
                Assert.Contains(server.Events, e => e.Kind == SimEventKind.CastStarted && e.Amount == (int)slot);
                Assert.False(server.Client.State.TryTakeRefusal(out _));

                Assert.Empty(server.Corrections);
            }
        }

        /// <summary>
        /// T-112: faster fists, haste and boots, and hundredths of a tick in all of them. The own game works with the same sheet, so every basic starts on the
        /// server's tick, winds up as long as there, and nothing is ever taken back.
        /// </summary>
        [Theory]
        [InlineData(30)]
        [InlineData(140)]
        public void Knows_his_own_pace(int roundTripMs)
        {
            var server = Ready(new SmallServer(roundTripMs, hero: Quick(), setUp: w =>
            {
                w.Heroes[0].Position = Start;
                w.Heroes[3].Position = new Vec2(1_900, 0);
                while (w.Heroes[0].Level < 3) w.Heroes[0].Gain(100);
            }));
            var starts = new SortedSet<(int Start, int Release)>();
            var theirs = new SortedSet<(int Start, int Release)>();
            void Look()
            {
                server.World.Heroes[3].Hp = server.World.Heroes[3].MaxHp;
                if (server.Own.Windup is OwnWindup mine) starts.Add((mine.StartTick, mine.ReleaseTick));
                if (server.Me.Windup is AttackWindup w) theirs.Add((w.StartTick, w.ReleaseTick));
            }
            Assert.True(server.Client.Attack(4));
            server.Run(6_000, Look);
            Assert.True(server.Client.Stop());
            server.Run(1_000, Look);

            // The first click may come a tick later than it was drawn. After it both are the same, 21.8 ticks apart.
            Assert.InRange(theirs.Count, 8, 9);
            Assert.All(theirs, w => Assert.Equal(4, w.Release - w.Start));
            Assert.Equal(theirs.Skip(1), starts.Skip(starts.Count - theirs.Count + 1));
            Assert.Equal(new[] { 21, 22 }, theirs.Zip(theirs.Skip(1), (a, b) => b.Start - a.Start).Distinct().Order());
            Assert.Empty(server.Corrections);

            // The same for a button and for his walk.
            Assert.True(server.Client.CastAt(AbilitySlot.Q, new Vec2(0, 5_000)));
            server.Run(1_500);
            Assert.Equal(server.Me.Abilities[0].NextChargeTick, server.Small.Heroes[0].Abilities[0].NextChargeTick);
            Assert.True(server.Client.Move(new Vec2(-9_000, 0)));
            server.Run(3_000);
            Assert.Equal(server.Me.Position, server.Own.Position);
            Assert.Empty(server.Corrections);
        }

        /// <summary>T-131: stacks that hits bring make his basics faster, and Nightstep his walk. The snapshots say both.</summary>
        [Fact]
        public void Knows_what_his_items_do_to_him()
        {
            var bag = new[] { ItemId.None, ItemId.Stormstring, ItemId.None, ItemId.None, ItemId.None, ItemId.None };
            var server = Ready(new SmallServer(100, setUp: w =>
            {
                w.Heroes[0].Position = Start;
                w.Heroes[3].Position = new Vec2(1_900, 0);
                w.Heroes[0].Carry(new HeroBag(bag, 0));
            }));
            server.Small.Heroes[0].Carry(new HeroBag(bag, 0)); // the snapshot of a match has it
            var starts = new SortedSet<(int Start, int Release)>();
            var theirs = new SortedSet<(int Start, int Release)>();
            void Look()
            {
                server.World.Heroes[3].Hp = server.World.Heroes[3].MaxHp;
                if (server.Own.Windup is OwnWindup mine) starts.Add((mine.StartTick, mine.ReleaseTick));
                if (server.Me.Windup is AttackWindup w) theirs.Add((w.StartTick, w.ReleaseTick));
            }
            Assert.True(server.Client.Attack(4));
            server.Run(6_000, Look);
            Assert.Equal(5, server.Me.Passives.StormStacks(server.World.Tick));
            Assert.Equal(server.Me.Sheet![StatKind.AttackSpeed], server.Small.Heroes[0].Sheet![StatKind.AttackSpeed]);
            Assert.True(server.Client.Stop());
            server.Run(1_000, Look);
            Assert.Equal(theirs.Skip(1), starts.Skip(starts.Count - theirs.Count + 1));

            server.Me.SpeedBuff = new SpeedBuff(2_500, server.World.Tick + 60);
            server.Run(300);
            Assert.True(server.Client.Move(new Vec2(-9_000, 0)));
            server.Run(3_500);
            Assert.Equal(server.Me.Position, server.Own.Position);
            Assert.Empty(server.Corrections);
        }

        /// <summary>He comes back into a match in which his hero is in the middle of a fight. The server says when his next basic may start.
        /// What the last one had left over it does not say, and even on a very bad line nobody can tell.</summary>
        [Theory]
        [InlineData(80)]
        [InlineData(700)]
        public void Knows_his_pace_when_he_comes_back(int roundTripMs)
        {
            var server = new SmallServer(roundTripMs, hero: Quick(), joinMs: 3_000, setUp: w =>
            {
                w.Heroes[0].Position = Start;
                w.Heroes[3].Position = new Vec2(1_900, 0);
                while (w.Heroes[0].Level < 3) w.Heroes[0].Gain(100);
                w.Heroes[0].Order = OrderKind.Attack;
                w.Heroes[0].OrderTargetId = 4;
            });
            Assert.True(server.RunUntil(() => server.Client.Status == ClientStatus.Playing, 5_000));
            var mine = new SortedSet<int>();
            var theirs = new SortedSet<int>();
            server.Run(6_000, () =>
            {
                server.World.Heroes[3].Hp = server.World.Heroes[3].MaxHp;
                if (server.Own.Windup is OwnWindup drawn) mine.Add(drawn.StartTick);
                if (server.Me.Windup is AttackWindup w) theirs.Add(w.StartTick);
            });
            Assert.InRange(mine.Intersect(theirs).Count(), 7, 9);
            Assert.Empty(mine.Where(start => start <= theirs.Max).Except(theirs));
        }

        // Jinwoo with 35% attack speed, 25 haste and boots at every level but the first. No item is worn in a match yet, so they stand on his sheets.
        private static HeroDef Quick()
        {
            const BindingFlags inside = BindingFlags.NonPublic | BindingFlags.Instance;
            var kit = JinwooKit.Hero;
            var stats = (HeroStats)typeof(object).GetMethod("MemberwiseClone", inside)!.Invoke(kit.Stats, null)!;
            var more = new[] { new StatStack(new StatSource(true, new StatBonus(StatKind.AttackSpeed, 3_450), new StatBonus(StatKind.Haste, 25), new StatBonus(StatKind.MoveSpeed, 400))) };
            typeof(HeroStats).GetField("_sheets", inside)!.SetValue(stats, Enumerable.Range(1, StatTable.MostLevel).Select(level => level == 1 ? null : new StatSheet(stats, level, more)).ToArray());
            return new HeroDef(kit.MaxHp, kit.SpeedMmPerSec, kit.RadiusMm, kit.Basic, kit.Q, kit.W, kit.E, kit.R, stats);
        }

        // As people click: never twice at the same moment of a tick or of a picture.
        private static int Pause(int click) => 150 + 5 * (click * 7 % 13);

        // The server has answered a few orders, as in any match after its first seconds.
        private static SmallServer Known(SmallServer server)
        {
            for (int i = 0; i < 10; i++)
            {
                server.Client.Stop();
                server.Run(Pause(i));
            }
            Assert.Empty(server.Corrections);
            return server;
        }

        /// <summary>
        /// E and R begin on the tick on which the server begins them (T-116), on every line from 20 to 140 ms and at every moment of a tick, with 200, 60 and 40
        /// pictures a second. One tick beside it is a whole step of the dash.
        /// </summary>
        [Theory]
        [InlineData(AbilitySlot.E, 5)]
        [InlineData(AbilitySlot.R, 5)]
        [InlineData(AbilitySlot.E, 15)]
        [InlineData(AbilitySlot.R, 15)]
        [InlineData(AbilitySlot.E, 25)]
        public void A_dash_starts_on_time(AbilitySlot slot, int frameMs)
        {
            foreach (string how in new[] { "standing", "walking", "windup" })
            {
                int presses = 0, onTime = 0;
                for (int roundTripMs = 20; roundTripMs <= 140; roundTripMs += 10)
                    for (int later = 0; later < 35; later += 5)
                    {
                        var server = Known(Beside(roundTripMs, frameMs, later));
                        if (how == "walking") server.Client.Move(new Vec2(0, -30_000));
                        if (how == "windup") server.Client.Attack(4);
                        if (how != "standing") Assert.True(server.RunUntil(() => how == "windup" ? server.Own.Windup.HasValue : server.Own.Position.Y < -300, 400));
                        presses++;
                        if (!IsOnTime(server, slot)) continue;
                        onTime++;
                        if (how == "standing") Assert.Empty(server.Corrections);
                    }
                Assert.True(onTime >= 0.9 * presses, $"{how}: {onTime} of {presses}");
            }
        }

        /// <summary>The very first order of a match. All that the client knows of the line is how long its join took, and that waited there for a tick.</summary>
        [Theory]
        [InlineData(5)]
        [InlineData(15)]
        public void The_first_order_is_mostly_on_time(int frameMs)
        {
            int presses = 0, onTime = 0;
            for (int roundTripMs = 20; roundTripMs <= 140; roundTripMs += 5)
                for (int later = 0; later < 35; later += 5)
                {
                    presses++;
                    if (IsOnTime(Beside(roundTripMs, frameMs, later), AbilitySlot.E)) onTime++;
                }
            Assert.True(onTime >= 0.8 * presses, $"{onTime} of {presses}");
        }

        /// <summary>The line gets longer or shorter in the middle of the match. A few seconds of clicking later the dash is on time again.</summary>
        [Theory]
        [InlineData(40, 120)]
        [InlineData(120, 40)]
        public void On_time_again_when_the_line_has_changed(int fromMs, int toMs)
        {
            int presses = 0, onTime = 0;
            for (int later = 0; later < 35; later += 5)
                for (int more = 0; more < 40; more += 10)
                {
                    var server = Beside(fromMs + more, 5, later);
                    for (int i = 0; i < 25; i++)
                    {
                        server.Client.Stop();
                        server.Run(Pause(i));
                        if (i == 8) server.RoundTripMs = toMs + more;
                    }
                    presses++;
                    if (IsOnTime(server, AbilitySlot.E)) onTime++;
                }
            Assert.True(onTime >= 0.9 * presses, $"{onTime} of {presses}");
        }

        /// <summary>
        /// A window that hangs for a moment does not make him believe that every picture takes that long: a tenth of a second later the dash is on time.
        /// </summary>
        [Fact]
        public void On_time_soon_after_the_window_hung()
        {
            int presses = 0, onTime = 0;
            for (int roundTripMs = 30; roundTripMs <= 140; roundTripMs += 10)
                for (int later = 0; later < 35; later += 5)
                {
                    var server = Known(Beside(roundTripMs, 5, later));
                    server.Hang(1_000);
                    server.Run(100);
                    presses++;
                    if (IsOnTime(server, AbilitySlot.E)) onTime++;
                }
            Assert.True(onTime >= 0.85 * presses, $"{onTime} of {presses}");
        }

        /// <summary>Every other packet takes 25 ms longer each way. He aims between the two, so that a press is on time whichever way it goes.</summary>
        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public void On_time_on_an_uneven_line(bool isSlowPress)
        {
            const int unevenMs = 50;
            int presses = 0, onTime = 0;
            for (int roundTripMs = 30; roundTripMs <= 140; roundTripMs += 10)
                for (int later = 0; later < 35; later += 5)
                {
                    var server = Beside(roundTripMs, 5, later);
                    for (int i = 0; i < 24; i++)
                    {
                        server.RoundTripMs = roundTripMs + (i % 2 == 1 == isSlowPress ? 0 : unevenMs);
                        server.Client.Stop();
                        server.Run(Pause(i));
                    }
                    server.RoundTripMs = roundTripMs + (isSlowPress ? unevenMs : 0);
                    presses++;
                    if (IsOnTime(server, AbilitySlot.E)) onTime++;
                }
            Assert.True(onTime >= 0.9 * presses, $"{onTime} of {presses}");
        }

        /// <summary>It goes out when its tick begins here, like every later one, and not a moment earlier.</summary>
        [Fact]
        public void The_first_order_goes_out_with_its_tick()
        {
            for (int later = 0; later < 35; later += 5)
            {
                var server = Beside(80, 5, later);
                server.Client.Cast(AbilitySlot.E, new Vec2(0, 1));
                for (int i = 0; server.Own.Cast == null; i++)
                {
                    Assert.Equal(0, server.OrdersSent);
                    Assert.True(i < 8);
                    server.Run(5);
                }
                Assert.Equal(1, server.OrdersSent);
            }
        }

        private static SmallServer Beside(int roundTripMs, int frameMs, int laterMs)
        {
            var server = new SmallServer(roundTripMs, frameMs: frameMs, setUp: w =>
            {
                w.Heroes[0].Position = Start;
                w.Heroes[3].Position = new Vec2(1_900, 0);
            });
            server.Run(1_000 + laterMs);
            return server;
        }

        /// <summary>Presses it, and says whether both began it on the same tick.</summary>
        private static bool IsOnTime(SmallServer server, AbilitySlot slot)
        {
            server.Client.Cast(slot, new Vec2(0, 1));
            int? here = null;
            server.Run(600, () => here ??= server.Small.Heroes[0].Cast?.StartTick);
            int there = server.Events.Single(e => e.Kind == SimEventKind.CastStarted).Tick;
            return here == there;
        }

        /// <summary>
        /// Pressed anywhere in his Q, the dash begins here on the tick on which Q ends, and the server agrees. A press in between that the server refuses
        /// changes nothing.
        /// </summary>
        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public void A_press_in_his_own_cast_waits_here_too(bool pressesAnotherInVain)
        {
            foreach (int roundTripMs in new[] { 30, 80, 140 })
            foreach (int after in new[] { 1, 10, 30, 50 })
            {
                var server = Alone(roundTripMs);
                server.Client.Cast(AbilitySlot.Q, new Vec2(1, 0));
                Assert.True(server.RunUntil(() => server.Me.Cast.HasValue, 300));
                int start = server.Me.Cast!.Value.StartTick;
                Assert.True(server.RunUntil(() => server.Own.Tick > start + after, 3_000));
                server.Client.Cast(AbilitySlot.E, new Vec2(0, 1));
                if (pressesAnotherInVain)
                {
                    server.Run(OneTickMs);
                    server.Client.Cast(AbilitySlot.Q, new Vec2(1, 0)); // not back for a long time
                }
                int? dashedAt = null;
                Assert.True(server.RunUntil(() =>
                {
                    if (server.Own.Cast is OwnCast { Slot: AbilitySlot.E } dash) dashedAt ??= dash.StartTick;
                    return dashedAt.HasValue;
                }, 3_000));
                server.Run(1_000);
                Assert.Equal(start + 57, dashedAt);
                Assert.Equal(new[] { (start, (int)AbilitySlot.Q), (start + 57, (int)AbilitySlot.E) },
                    server.Events.Where(e => e.Kind == SimEventKind.CastStarted).Select(e => (e.Tick, e.Amount)));
                Assert.Empty(server.Corrections);
                Assert.Equal(0, server.Own.Snaps);
            }
        }

        [Fact]
        public void Someone_who_hides_is_walked_to_and_nothing_is_said_of_him()
        {
            var server = Facing(12_000);
            server.Client.Attack(4);
            server.Run(500);
            // He goes away without being seen. The rules here do not know that, so the snapshots do not follow him for a while.
            server.Hidden.Add(4);
            server.Me.Order = OrderKind.Move;
            server.Me.OrderTargetId = EntityIds.None;
            server.Me.MoveGoal = new Vec2(12_000, 0);
            server.World.Heroes[3].Position = new Vec2(12_000, 9_000);
            server.Run(3_000);
            Assert.Equal(new Vec2(12_000, 0), server.Own.Position);
            Assert.Null(server.Own.Windup);
            Assert.Equal(0, server.Own.Snaps);
        }

        [Fact]
        public void An_attack_whose_target_is_out_of_sight_goes_to_where_he_was()
        {
            // The one snapshot between losing him and the new order of the server.
            var world = new WorldState(1, Enumerable.Repeat(JinwooKit.Practice, WorldState.SeatCount).ToArray()) { Tick = 10 };
            var me = world.Heroes[0];
            me.Position = Start;
            world.Heroes[3].Position = new Vec2(0, 8_000);
            me.Order = OrderKind.Attack;
            me.OrderTargetId = 4;
            SnapshotMessage Shot(int targetId, params int[] seen) => new(world.Tick, 0,
                world.Heroes.Where(h => seen.Contains(h.EntityId)).Select(h => HeroSnapshot.From(h, 0, 0)).ToArray(), OwnSnapshot.From(me, 0, targetId));

            var channel = new FakeChannel();
            var client = new MatchClient(channel, 7, 0, new OwnHeroRules(world.Heroes.Select(h => h.Def).ToArray(), null));
            client.Update(0);
            channel.FromServer(new SeatMessage(0));
            channel.FromServer(Shot(4, 1, 2, 3, 4));
            client.Update(10);
            world.Tick = 12;
            channel.FromServer(Shot(EntityIds.None, 1, 2, 3));
            for (int ms = 77; ms < 700; ms += 10) client.Update(ms);
            var own = client.Own!;
            Assert.Equal(0, own.Position.X);
            Assert.InRange(own.Position.Y, 2_000, 8_000);
            Assert.Null(own.Windup);
        }

        [Fact]
        public void Nobody_unseen_is_in_the_way()
        {
            var server = Facing(3_000);
            server.Hidden.Add(4);
            server.Run(200);
            server.IsSilent = true;
            server.Client.Move(new Vec2(6_000, 0));
            server.Run(550);
            // Straight through him. The player may not learn from his own client that somebody stands there.
            Assert.Equal(0, server.Own.Position.Y);
            Assert.InRange(server.Own.Position.X, 2_600, 3_400);
            Assert.True(server.World.Heroes[3].Position.X > 3_000, "at the server they met");
        }

        [Fact]
        public void It_waits_when_the_server_is_silent()
        {
            var server = Alone(roundTripMs: 0);
            server.IsSilent = true;
            server.Client.Move(new Vec2(0, 30_000));
            server.Run(3_000);
            Assert.InRange(server.Own.Position.Y, 2_000, OwnHero.MaxAheadTicks * 184);
            Vec2 at = server.Own.Position;
            server.Run(500);
            Assert.Equal(at, server.Own.Position);
            server.IsSilent = false;
            server.Run(500);
            Assert.InRange(Apart(server.Own.Position, server.Me.Position), 0, 400);
        }

        [Fact]
        public void Dying_ends_the_walk_and_coming_back_is_no_error()
        {
            var server = Alone();
            server.Client.Move(new Vec2(0, 30_000));
            server.Run(600);
            server.Me.Hp = 0;
            server.Run(400);
            Assert.Equal(server.Me.Position, server.Own.Position);
            Assert.True(server.Client.Move(new Vec2(9_000, 0)));
            server.Run(OneTickMs);
            Assert.Equal(server.Me.Position, server.Own.Position);

            int before = server.Own.Corrections;
            server.Run(300);
            server.Me.Position = new Vec2(-68_000, 0);
            server.Me.Hp = server.Me.MaxHp;
            server.Run(200);
            Assert.Equal(server.Me.Position, server.Own.Position);
            Assert.Equal(before, server.Own.Corrections);
        }

        /// <summary>Below level 3 a press of R does nothing here either, and as soon as the snapshot tells of the level the dragon starts at once.</summary>
        [Fact]
        public void The_ultimate_starts_here_too_when_the_level_is_there()
        {
            var server = new SmallServer(100, JinwooKit.Hero, setUp: world => world.Heroes[0].Position = Start);
            server.Run(400);
            Assert.True(server.Client.Cast(AbilitySlot.R, new Vec2(9_000, 0)));
            server.Run(300);
            Assert.Null(server.Own.Cast);
            Assert.Equal(Start, server.Own.Position);

            server.Me.RaiseTo(3);
            server.Run(200);
            Assert.Equal((3, server.Me.MaxHp), (server.Small.Heroes[0].Level, server.Small.Heroes[0].MaxHp));
            Assert.True(server.Client.Cast(AbilitySlot.R, new Vec2(9_000, 0)));
            server.Run(OneTickMs);
            Assert.Equal(AbilitySlot.R, server.Own.Cast!.Value.Slot);
            Assert.Null(server.Me.Cast); // the server knows nothing yet
            server.Run(1_500);
            // At most one step of the leap: the server may start a cast a tick earlier or later than the client.
            Assert.InRange(Largest(server), 0, 223);
            Assert.Equal(0, server.Own.Snaps);
            Assert.Equal(Start + new Vec2(2_000, 0), server.Own.Position);
            Assert.Equal(server.Me.Position, server.Own.Position);
        }

        [Fact]
        public void Before_the_first_tick_it_stands_still()
        {
            var channel = new FakeChannel();
            var client = new MatchClient(channel, 7, 0, new OwnHeroRules(Enumerable.Repeat(HeroDef.Jinwoo, WorldState.SeatCount).ToArray(), null));
            Assert.False(client.Own!.IsKnown);
            client.Update(0);
            channel.FromServer(new SeatMessage(0));
            channel.FromServer(Snapshots.At(0));
            client.Update(10);
            Vec2 at = client.Own.Position;
            Assert.True(client.Move(default));
            for (int ms = 20; ms < 900; ms += 10) client.Update(ms);
            Assert.Equal(at, client.Own.Position);

            // Then the match runs, and the order that is still sent counts.
            channel.FromServer(Snapshots.At(2));
            for (int ms = 900; ms < 1_100; ms += 10) client.Update(ms);
            Assert.True(client.Own.Position.X > at.X + 300);
            Assert.Equal(0, client.Own.Corrections);
        }

        [Fact]
        public void The_end_of_the_match_shows_what_the_server_said_last()
        {
            var channel = new FakeChannel();
            var client = new MatchClient(channel, 7, 3, new OwnHeroRules(Enumerable.Repeat(HeroDef.Jinwoo, WorldState.SeatCount).ToArray(), null));
            client.Update(0);
            channel.FromServer(new SeatMessage(3));
            channel.FromServer(Snapshots.At(10, x: 500));
            client.Update(10);
            client.Move(new Vec2(9_000, 0));
            for (int ms = 20; ms < 300; ms += 10) client.Update(ms);
            Assert.True(client.Own!.Position.X > 700);
            channel.FromServer(new FinishMessage(7, MatchOutcome.Draw, FinishReason.TimeLimit, 11, 1));
            for (int ms = 300; ms < 500; ms += 10) client.Update(ms);
            Assert.Equal(new Vec2(500, 0), client.Own.Position);
        }

        /// <summary>Everything that does damage, from the moment the client does it until long after the server did.</summary>
        [Theory]
        [InlineData(null)]
        [InlineData(AbilitySlot.Q)]
        [InlineData(AbilitySlot.R)]
        public void A_blow_that_would_kill_does_nothing_before_the_server_says_so(AbilitySlot? slot)
        {
            var server = Facing(1_500, setUp: w => w.Heroes[3].Hp = 1);
            Assert.True(slot is AbilitySlot button ? server.Client.Cast(button, new Vec2(1, 0)) : server.Client.Attack(4));
            int framesAfterBlow = 0;
            server.Run(1_400, () =>
            {
                var newest = server.Client.State.Newest!;
                var enemy = server.Small.Heroes[3];
                Assert.Equal(newest.Find(4)!.Value.Hp, enemy.Hp);
                Assert.Empty(server.Small.Projectiles);
                Assert.Empty(server.Small.FollowingShots);
                Assert.Null(server.Small.Heroes[0].DamageBuff);
                if (server.World.Heroes[3].Hp != 0 || newest.Find(4)!.Value.Hp != 1) return;
                framesAfterBlow++; // dead at the server, and nobody here knows
                Assert.True(enemy.IsAlive);
            });
            Assert.True(framesAfterBlow > 5);
            Assert.Equal(0, server.World.Heroes[3].Hp);
            Assert.Equal(0, server.Own.Faults);
        }

        /// <summary>With gates, camps, gold and an end, and so late that all of them have something to do.</summary>
        [Theory]
        [InlineData(60)]
        [InlineData(14 * 60)]
        [InlineData(25 * 60)]
        public void On_the_full_map_only_the_own_hero_is_played(int second)
        {
            var map = MatchMaps.FullCrossroads.Map;
            Assert.NotNull(map.Field);
            var server = new SmallServer(80, map: map, setUp: w =>
            {
                w.Tick = second * Simulation.TicksPerSecond;
                foreach (var hero in w.Heroes) hero.Position = CrossroadsMap.Spawns[hero.Seat];
                w.Heroes[5].Hp = 0; // the economy would bring him back
            });
            server.Run(600);
            Vec2 from = server.Own.Position;
            Assert.True(server.Client.Move(from + new Vec2(9_000, 0)));
            server.Run(3_000, () =>
            {
                Assert.Empty(server.Small.Minions);
                Assert.Empty(server.Small.Camps);
                Assert.Empty(server.Small.Structures);
                Assert.Equal(MatchStatus.Playing, server.Small.Status);
                Assert.False(server.Small.Heroes[5].IsAlive);
                Assert.Equal(server.Client.State.Newest!.Find(1)!.Value.Hp, server.Small.Heroes[0].Hp);
            });
            Assert.True(Apart(server.Own.Position, from) > 8_000);
            Assert.Equal(server.Me.Position, server.Own.Position);
            Assert.Equal((0, 0), (server.Own.Snaps, server.Own.Faults));

            // Some stages do nothing yet. When they do, they must not do it here.
            object simulation = typeof(OwnHero).GetField("_simulation", BindingFlags.NonPublic | BindingFlags.Instance)!.GetValue(server.Own)!;
            foreach (string stage in new[] { "_lanes", "_camps", "_economy", "_ending", "_combat", "_casting", "_projectiles" })
                Assert.Same(typeof(OwnHero).Assembly, typeof(Simulation).GetField(stage, BindingFlags.NonPublic | BindingFlags.Instance)!.GetValue(simulation)!.GetType().Assembly);
        }

        private static (MatchClient Client, FakeChannel Channel, WorldState World) ByHand(int tick, HeroDef? hero = null)
        {
            var heroes = Enumerable.Repeat(hero ?? JinwooKit.Practice, WorldState.SeatCount).ToArray();
            var world = new WorldState(1, heroes) { Tick = tick };
            world.Heroes[0].Position = Start;
            var channel = new FakeChannel();
            var client = new MatchClient(channel, 7, 0, new OwnHeroRules(heroes, null));
            client.Update(0);
            channel.FromServer(new SeatMessage(0));
            channel.FromServer(Told(world));
            client.Update(10);
            return (client, channel, world);
        }

        private static SnapshotMessage Told(WorldState world) =>
            new(world.Tick, 0, world.Heroes.Select(h => HeroSnapshot.From(h, 1, 0)).ToArray(), OwnSnapshot.From(world.Heroes[0], 1, 0));

        [Fact]
        public void What_goes_wrong_in_a_guess_never_ends_the_match()
        {
            // The server says he casts something that he does not have: client and server do not have the same kit.
            var (client, channel, world) = ByHand(10, HeroDef.Jinwoo);
            Assert.True(client.Own!.IsPredicting);
            var me = world.Heroes[0];
            me.Position = new Vec2(4_000, 500);
            me.Cast = new ActiveCast(1, AbilitySlot.Q, 11, me.Facing);
            world.Tick = 12;
            channel.FromServer(Told(world));
            for (int ms = 77; ms < 300; ms += 10) client.Update(ms);
            Assert.Equal(ClientStatus.Playing, client.Status);
            Assert.False(client.Own.IsPredicting);
            Assert.Equal(1, client.Own.Faults);
            Assert.NotNull(client.Own.LastFault);
            Assert.Equal(me.Position, client.Own.Position);
            Assert.Equal(new Vec2(me.Facing.X, me.Facing.Y), client.Own.Facing);
            Assert.Null(client.Own.Cast);
            Assert.Null(client.Own.Windup);

            // Orders still go out, and with the next good snapshot it answers again.
            channel.Sent.Clear();
            Assert.True(client.Move(new Vec2(4_000, 9_000)));
            client.Update(340);
            Assert.NotEmpty(channel.Commands);
            me.Cast = null;
            world.Tick = 20;
            channel.FromServer(Told(world));
            for (int ms = 350; ms < 700; ms += 10) client.Update(ms);
            Assert.True(client.Own.IsPredicting);
            Assert.True(client.Own.Position.Y > 1_000);
            Assert.Equal((1, 0), (client.Own.Faults, client.Own.Snaps));
        }

        [Theory]
        [InlineData(int.MaxValue)]
        [InlineData(int.MaxValue - 3)]
        public void A_tick_no_match_can_have_is_no_end_either(int tick)
        {
            var (client, channel, world) = ByHand(10);
            world.Tick = tick;
            world.Heroes[0].Position = new Vec2(700, 0);
            channel.FromServer(Told(world));
            for (int ms = 77; ms < 900; ms += 10) client.Update(ms);
            Assert.Equal(ClientStatus.Playing, client.Status);
            Assert.False(client.Own!.IsPredicting);
            Assert.Equal(new Vec2(700, 0), client.Own.Position);
            channel.FromServer(new FinishMessage(7, MatchOutcome.Draw, FinishReason.TimeLimit, 11, 1));
            client.Update(1_000);
            Assert.Equal(ClientStatus.Finished, client.Status);
            Assert.Equal(new Vec2(700, 0), client.Own.Position);
        }

        [Fact]
        public void The_small_world_ends_an_enemy_dash_where_the_server_does()
        {
            var server = Facing(9_000, roundTripMs: 0);
            server.Order(3, Verb.CastE, EntityIds.None, new Vec2(0, 1_000));
            Assert.True(server.RunUntil(() => server.Small.Heroes[3].Cast.HasValue, 300));
            int start = server.Small.Heroes[3].Cast!.Value.StartTick;
            Assert.Equal(server.World.Heroes[3].Cast!.Value.StartTick, start);
            server.IsSilent = true;
            server.Run(500);
            Assert.Equal(new Vec2(9_000, 4_500), server.World.Heroes[3].Position);
            Assert.Equal(new Vec2(9_000, 4_500), server.Small.Heroes[3].Position);
        }

        // Kite's numbers (T-064): one tick of the vault is 475 mm, and with the bonus of Turn two ticks of walking are 450.
        private static readonly HeroDef Fast = new(980, 5_400, 500, new BasicAttackDef(76, 7_000, 26, 6, 22_000),
            e: new AbilityDef(cooldownTicks: 300, controlTick: 13, dash: new DashDef(firstTick: 0, ticks: 8, distanceMm: 3_800)));

        /// <param name="ticks">Between two snapshots. One of them can be lost.</param>
        [Theory]
        [InlineData(100, 2)]
        [InlineData(125, 2)]
        [InlineData(125, 4)]
        public void Whoever_walks_with_a_speed_bonus_does_not_dash(int percent, int ticks)
        {
            foreach (var hero in new[] { Fast, JinwooKit.Practice })
            {
                var (client, channel, world) = ByHand(10, hero);
                var enemy = world.Heroes[3];
                enemy.Position = new Vec2(4_000, 9_000);
                enemy.Facing = Direction.From(new Vec2(0, -1));
                world.Tick = 20;
                channel.FromServer(Told(world));
                client.Update(400);
                for (int i = 1; i <= 4; i++)
                {
                    world.Tick += ticks;
                    enemy.Position -= new Vec2(0, hero.SpeedMmPerSec * percent / 100 * ticks / 30);
                    channel.FromServer(Told(world));
                    client.Update(400 + i * ticks * 1_000 / 30);
                    var small = SmallOf(client).Heroes[3];
                    Assert.Null(small.Cast);
                    Assert.Equal(OrderKind.Move, small.Order); // he is expected to walk on
                }
                Assert.Equal(0, client.Own!.Faults);
            }
        }

        /// <summary>Also when the snapshot shows only its first step, and he stood still before.</summary>
        [Theory]
        [InlineData(1)]
        [InlineData(2)]
        public void A_real_dash_is_still_seen_as_one(int steps)
        {
            var (client, channel, world) = ByHand(10, Fast);
            var enemy = world.Heroes[3];
            enemy.Position = new Vec2(4_000, 9_000);
            enemy.Facing = Direction.From(new Vec2(0, -1));
            world.Tick = 20;
            channel.FromServer(Told(world));
            client.Update(400);
            world.Tick = 22;
            enemy.Position -= new Vec2(0, 475 * steps);
            channel.FromServer(Told(world));
            client.Update(467);
            Assert.Equal(22 - steps, SmallOf(client).Heroes[3].Cast!.Value.StartTick);
        }

        private static WorldState SmallOf(MatchClient client) =>
            (WorldState)typeof(OwnHero).GetField("_world", BindingFlags.NonPublic | BindingFlags.Instance)!.GetValue(client.Own)!;

        [Fact]
        public void A_stun_in_a_dash_ends_it_here_too()
        {
            var server = Alone(80);
            server.Client.Cast(AbilitySlot.E, new Vec2(1, 0));
            Assert.True(server.RunUntil(() => server.Me.Cast.HasValue, 300));
            server.Me.Statuses = new[] { new Status(StatusKind.Stun, 4, 0, server.World.Tick + 20) };
            Assert.NotNull(server.Own.Cast);
            server.Run(150);
            Assert.Null(server.Me.Cast);
            Assert.Null(server.Own.Cast);
            Assert.True(server.Client.Move(new Vec2(0, 9_000)));
            server.Run(200);
            Assert.Equal(server.Me.Position, server.Own.Position); // it cannot walk, and it does not try
            server.Run(3_000);
            Assert.Equal(new Vec2(0, 9_000), server.Own.Position);
            Assert.Equal(server.Me.Position, server.Own.Position);
        }

        [Theory]
        [InlineData(StatusKind.Slow)]
        [InlineData(StatusKind.Root)]
        public void A_slow_and_a_root_count_for_the_next_steps(StatusKind kind)
        {
            var server = Alone(80);
            server.Me.Statuses = new[] { new Status(kind, 4, kind == StatusKind.Slow ? 4_000 : 0, server.World.Tick + 30) };
            server.Run(200);
            server.Client.Move(new Vec2(0, 20_000));
            server.Run(300);
            // 5.5 m a second, and 40% less.
            if (kind == StatusKind.Slow) Assert.InRange(server.Own.Position.Y, 800, 1_100);
            else Assert.Equal(Start, server.Own.Position);
            server.Run(2_000);
            Assert.True(server.Own.Position.Y > 6_000);
            Assert.Equal(0, server.Own.Snaps);
            Assert.InRange(Largest(server), 0, 200);
        }

        [Fact]
        public void A_dash_the_server_stopped_goes_no_further()
        {
            var (client, channel, world) = ByHand(10);
            var me = world.Heroes[0];
            me.Cast = new ActiveCast(1, AbilitySlot.E, 11, Direction.From(new Vec2(1, 0)), dashStopped: true);
            me.Position = new Vec2(300, 0);
            world.Tick = 12;
            channel.FromServer(Told(world));
            for (int ms = 77; ms < 500; ms += 10) client.Update(ms);
            Assert.Equal(new Vec2(300, 0), client.Own!.Position);
        }

        [Fact]
        public void A_kept_cast_is_forgotten_with_its_refusal_and_with_a_stun()
        {
            foreach (bool byStun in new[] { false, true })
            {
                var (client, channel, world) = ByHand(10);
                var me = world.Heroes[0];
                Assert.True(client.Cast(AbilitySlot.E, new Vec2(0, 1)));
                client.Update(50);
                // The server has read it, and Q still runs for three ticks.
                me.Cast = new ActiveCast(1, AbilitySlot.Q, 100 + 3 - 57, Direction.From(new Vec2(1, 0)));
                world.Tick = 100;
                SnapshotMessage Read() => new(world.Tick, 1, world.Heroes.Select(h => HeroSnapshot.From(h, 1, 0)).ToArray(), OwnSnapshot.From(me, 1, 0));
                channel.FromServer(Read());
                client.Update(60);
                var small = (WorldState)typeof(OwnHero).GetField("_world", BindingFlags.NonPublic | BindingFlags.Instance)!.GetValue(client.Own)!;
                Assert.True(small.Heroes[0].BufferedCast.HasValue);

                if (byStun) me.Statuses = new[] { new Status(StatusKind.Stun, 4, 0, 130) };
                else channel.FromServer(new OrderRefusedMessage(1, OrderRefusal.Busy));
                world.Tick = 102;
                channel.FromServer(Read());
                for (int ms = 70; ms < 600; ms += 10) client.Update(ms);
                Assert.Null(small.Heroes[0].BufferedCast);
                Assert.Equal(Start, client.Own!.Position);
            }
        }

        /// <summary>In the middle of Q the server refuses a recall, and what waited before it still comes. Here too.</summary>
        [Theory]
        [InlineData(30)]
        [InlineData(80)]
        [InlineData(140)]
        public void A_recall_that_is_refused_takes_nothing_away(int roundTripMs)
        {
            var server = Known(new SmallServer(roundTripMs, map: MatchMaps.FullCrossroads.Map, setUp: w => w.Heroes[0].Position = new Vec2(-50_000, 0)));
            server.Client.Cast(AbilitySlot.Q, new Vec2(1, 0));
            Assert.True(server.RunUntil(() => server.Me.Cast.HasValue, 400));
            server.Run(300);
            server.Client.Cast(AbilitySlot.E, new Vec2(0, 1));
            server.Run(200);
            server.Client.Recall();
            server.Run(2_500);
            Assert.Equal(new[] { (int)AbilitySlot.Q, (int)AbilitySlot.E }, server.Events.Where(e => e.Kind == SimEventKind.CastStarted).Select(e => e.Amount));
            Assert.Null(server.Me.RecallStartTick);
            Assert.Empty(server.Corrections);
        }

        /// <summary>One that begins takes away what waited, and one that was running already does not.</summary>
        [Theory]
        [InlineData(null, true)]
        [InlineData(60, true)]
        [InlineData(100, false)]
        public void A_recall_takes_away_what_waited_only_when_it_begins(int? startTick, bool stillWaits)
        {
            var (client, channel, world) = ByHand(98);
            var me = world.Heroes[0];
            Assert.True(client.Cast(AbilitySlot.Q, new Vec2(1, 0)));
            Assert.True(client.Recall());
            client.Update(50);
            void Hear(int tick, int sequence)
            {
                world.Tick = tick;
                channel.FromServer(new SnapshotMessage(tick, sequence, world.Heroes.Select(h => HeroSnapshot.From(h, 1, 0)).ToArray(), OwnSnapshot.From(me, 1, 0)));
                client.Update(60 + (tick - 100) * 1_000 / Simulation.TicksPerSecond);
            }
            me.Abilities[(int)AbilitySlot.Q] = new AbilityState(1, 0, 103); // back in a moment, so the press waits
            Hear(100, 1);
            Assert.True(SmallOf(client).Heroes[0].BufferedCast.HasValue);
            me.RecallStartTick = startTick;
            Hear(102, 2);
            Assert.Equal(stillWaits, SmallOf(client).Heroes[0].BufferedCast.HasValue);
        }

        /// <summary>
        /// He may leave a held block at any time (ruling R101), so a button pressed in it waits as outside of any cast: only through the last four ticks.
        /// The server's message about a refused one comes late. Until then nothing here may wait, or he would begin a cast that never comes.
        /// </summary>
        [Theory]
        [InlineData(103, true)]
        [InlineData(104, false)]
        [InlineData(112, false)]
        public void In_a_held_block_a_button_waits_four_ticks_at_most(int backTick, bool comes)
        {
            var (client, channel, world) = ByHand(94, BraumKit.Hero);
            var me = world.Heroes[0];
            Assert.True(client.Cast(AbilitySlot.Q, new Vec2(1, 0)));
            client.Update(50);
            me.Abilities[(int)AbilitySlot.Q] = new AbilityState(1, 0, backTick);
            me.Cast = new ActiveCast(1, AbilitySlot.W, 80, Direction.From(new Vec2(1, 0)));
            bool began = false;
            // It is read on 99 at the latest. When it comes, the server would say so after its tick.
            for (int tick = 100; tick <= (comes ? backTick : 120); tick += 2)
            {
                world.Tick = tick;
                channel.FromServer(new SnapshotMessage(tick, 1, world.Heroes.Select(h => HeroSnapshot.From(h, 1, 0)).ToArray(), OwnSnapshot.From(me, 1, 0)));
                for (int ms = 0; ms < 60; ms += 10)
                {
                    client.Update(60 + (tick - 100) * 1_000 / Simulation.TicksPerSecond + ms);
                    began |= client.Own!.Cast is OwnCast { Slot: AbilitySlot.Q };
                }
            }
            Assert.Equal(comes, began);
        }

        /// <summary>The snapshot between two casts pressed on one tick shows only the first. The second still comes, but not for ever.</summary>
        [Fact]
        public void The_second_of_two_on_one_tick_is_expected_on_the_next()
        {
            var (client, channel, world) = ByHand(10);
            var me = world.Heroes[0];
            Assert.True(client.Cast(AbilitySlot.W, new Vec2(1, 0)));
            Assert.True(client.Cast(AbilitySlot.E, new Vec2(0, 1)));
            client.Update(50);
            void Hear(int tick)
            {
                world.Tick = tick;
                channel.FromServer(new SnapshotMessage(tick, 2, world.Heroes.Select(h => HeroSnapshot.From(h, 1, 0)).ToArray(), OwnSnapshot.From(me, 1, 0)));
            }
            var guard = me.Def.W!;
            me.Cast = new ActiveCast(1, AbilitySlot.W, 99, Direction.From(new Vec2(1, 0)));
            me.Abilities[(int)AbilitySlot.W] = new AbilityState(0, 99 + guard.CooldownTicks, 99 + guard.TicksBetweenCasts);
            Hear(100);
            client.Update(60);
            Assert.True(Kept(client));

            // It did not come, for a reason nobody told: nothing waits any more.
            Hear(102);
            client.Update(70);
            Assert.False(Kept(client));

            static bool Kept(MatchClient of) => typeof(OwnHero).GetField("_kept", BindingFlags.NonPublic | BindingFlags.Instance)!.GetValue(of.Own) != null;
        }

        /// <summary>The second dash waits for its turn, and Q comes first and takes its place. No dash is expected after that Q.</summary>
        [Fact]
        public void A_newer_cast_that_starts_takes_away_what_waited()
        {
            foreach (int roundTripMs in new[] { 30, 80, 140 })
            {
                var server = Alone(roundTripMs);
                server.Client.Cast(AbilitySlot.E, new Vec2(0, 1));
                Assert.True(server.RunUntil(() => server.Own.Cast.HasValue, 200));
                server.Run(130);
                server.Client.Cast(AbilitySlot.E, new Vec2(0, 1));
                server.Run(35);
                server.Client.Cast(AbilitySlot.Q, new Vec2(1, 0));
                bool hasPunched = false, dashedAgain = false;
                server.Run(3_000, () =>
                {
                    hasPunched |= server.Own.Cast?.Slot == AbilitySlot.Q;
                    dashedAgain |= hasPunched && server.Own.Cast?.Slot == AbilitySlot.E;
                });
                Assert.Equal(new[] { (int)AbilitySlot.E, (int)AbilitySlot.Q }, server.Events.Where(e => e.Kind == SimEventKind.CastStarted).Select(e => e.Amount));
                Assert.True(hasPunched && !dashedAgain);
            }
        }

        /// <summary>A rampart that stands is walked around here as at the server, and one that rises in front of him stops him in both games.</summary>
        [Theory]
        [InlineData(30)]
        [InlineData(140)]
        public void A_rampart_is_walked_around_without_a_correction(int roundTripMs)
        {
            var server = Alone(roundTripMs);
            var wall = new Rampart(Team.Red, 0, 0, new Vec2(4_000, 300), Direction.From(new Vec2(-1, 0)), 5_000, 500, server.World.Tick + 20, server.World.Tick + 95);
            server.World.SetRamparts(new[] { wall });
            server.Run(300);
            server.Client.Move(new Vec2(12_000, 0));
            int furthest = 0;
            server.Run(3_000, () => furthest = Math.Min(furthest, server.Own.Position.Y));
            Assert.InRange(furthest, -2_800, -2_600);
            Assert.InRange(server.Own.Position.X, 11_900, 12_000);
            Assert.Equal(0, server.Own.Snaps);
            Assert.InRange(Largest(server), 0, 200); // the server told of the seam before it rose
            Assert.Empty(server.World.Ramparts);
        }

        /// <summary>The own rampart: the press shows the seam at once, and it stands and falls here as there.</summary>
        [Fact]
        public void The_own_rampart_is_there_from_the_press_on()
        {
            var server = Ready(new SmallServer(140, BraumKit.Practice, setUp: w => w.Heroes[0].Position = Start));
            server.Client.Cast(AbilitySlot.R, new Vec2(4_000, 0));
            server.Run(OneTickMs);
            var seam = Assert.Single(server.Small.Ramparts);
            Assert.Empty(server.World.Ramparts);
            Assert.Equal(new Vec2(4_000, 0), seam.Place);
            server.Run(800);
            server.Client.Move(new Vec2(9_000, 0));
            server.Run(400);
            Assert.NotEqual(0, server.Own.Position.Y); // around it
            server.Run(2_500);
            Assert.Empty(server.Small.Ramparts);
            Assert.Equal(new Vec2(9_000, 0), server.Own.Position);
            // The order itself may arrive a tick sooner or later than worked out, as on open ground. The wall adds nothing to that.
            Assert.InRange(Largest(server), 0, 200);
            Assert.InRange(server.Corrections.Count, 0, 1);
        }

        [Fact]
        public void After_a_long_pause_the_clock_jumps_and_all_is_right_again()
        {
            var server = Alone(80);
            server.Client.Move(new Vec2(0, 30_000));
            server.Run(500);
            double lead = server.Own.Tick - server.World.Tick;
            server.Hang(2_000);
            server.Run(300);
            Assert.InRange(server.Own.Tick - server.World.Tick, lead - 1.5, lead + 1.5);
            Assert.InRange(Apart(server.Own.Position, server.Me.Position), 0, 700);
            int before = server.Own.Corrections;
            server.Run(500);
            Assert.Equal(before, server.Own.Corrections);
        }

        [Fact]
        public void A_join_that_was_sent_again_does_not_spoil_the_first_order()
        {
            // The answer took 200 ms longer than the line does.
            var server = Ready(new SmallServer(140, setUp: w => w.Heroes[0].Position = Start, joinMs: 200));
            server.Client.Move(new Vec2(0, 20_000));
            server.Run(1_000);
            Assert.Equal(0, server.Own.Snaps);
        }

        [Fact]
        public void A_cast_does_not_begin_twice_on_the_screen()
        {
            foreach (int roundTripMs in new[] { 0, 30, 80, 140 })
            {
                var server = Alone(roundTripMs);
                for (int i = 0; i < 6; i++)
                {
                    server.Client.Cast(AbilitySlot.Q, new Vec2(1, 0));
                    var starts = new List<int>();
                    server.Run(1_800 + 7 * i, () =>
                    {
                        if (server.Own.Cast is OwnCast cast && (starts.Count == 0 || starts[^1] != cast.StartTick)) starts.Add(cast.StartTick);
                    });
                    Assert.Single(starts);
                    server.Me.Abilities[(int)AbilitySlot.Q] = new AbilityState(1, 0, 0);
                    server.Run(500);
                }
            }
        }

        /// <summary>Whoever the snapshot shows is seen, also one who stands in brush and gave himself away. The own hero attacks him there as he does in the open.</summary>
        [Theory]
        [InlineData(30, 5_500)]
        [InlineData(80, 5_500)]
        [InlineData(30, 2_500)]
        [InlineData(80, 2_500)]
        public void Attacks_a_shown_hero_in_brush_as_in_the_open(int roundTripMs, int gapMm)
        {
            var (inBrush, brushSnaps, brushWindup) = Attack(new Vec2(-21_000, 13_750));
            var (inTheOpen, openSnaps, openWindup) = Attack(new Vec2(-23_500, 13_750));
            Assert.Equal((0, 0), (brushSnaps, openSnaps));
            Assert.True(inBrush <= inTheOpen, $"{inBrush} corrections in brush, {inTheOpen} in the open");
            Assert.True(openWindup > 10 && brushWindup >= openWindup - 3, $"a windup in {brushWindup}% of the pictures in brush, {openWindup}% in the open");

            (int Corrections, int Snaps, int WindupPercent) Attack(Vec2 foe)
            {
                var kit = gapMm > 5_000 ? KiteKit.Practice : JinwooKit.Practice;
                var tough = new HeroDef(1_000_000, kit.SpeedMmPerSec, kit.RadiusMm, kit.Basic, kit.Q, kit.W, kit.E, kit.R);
                var server = new SmallServer(roundTripMs, tough, MatchMaps.Crossroads.Map, w =>
                {
                    w.Heroes[0].Position = foe - new Vec2(gapMm, 0);
                    w.Heroes[3].Position = foe;
                });
                server.Run(1_500);
                server.Order(3, Verb.CastW, 0, new Vec2(-1, 0)); // shows himself, and stays
                server.Run(300);
                Assert.True(server.Client.Attack(4));
                int before = server.Corrections.Count, frames = 0, windups = 0;
                server.Run(4_000, () =>
                {
                    frames++;
                    if (server.Own.Windup.HasValue) windups++;
                });
                return (server.Corrections.Count - before, server.Own.Snaps, windups * 100 / frames);
            }
        }
    }
}
