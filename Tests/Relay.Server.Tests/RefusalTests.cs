using Relay.Content;
using Relay.Protocol;
using Relay.Sim;

namespace Relay.Server.Tests
{
    /// <summary>What the server tells a player it says no to. What his game makes of it is in Relay.Client.Tests.</summary>
    public class RefusalTests
    {
        private static MatchSettings Settings(int startPlayers = 1, int? tickLimit = null) =>
            new() { MatchId = 7, StartPlayers = startPlayers, TickLimit = tickLimit ?? MatchReplay.MaxTicks };

        private static IEnumerable<OrderRefusedMessage> Refusals(RawClient client) => client.Received.OfType<OrderRefusedMessage>();

        private static void AssertRefused(HostRig rig, RawClient client, JoinRefusal reason)
        {
            rig.Run(300);
            // The one and only message, and then the door closes.
            Assert.Equal(reason, Assert.IsType<JoinRefusedMessage>(Assert.Single(client.Received)).Reason);
            Assert.True(client.IsClosed);
        }

        [Fact]
        public void Join_reason_reaches_the_client()
        {
            var rig = new HostRig(Settings());
            var good = RawClient.JoinFor(5);
            var player = rig.Seat(0);
            AssertRefused(rig, rig.Connect(RawClient.JoinFor(0)), JoinRefusal.SeatTaken);
            AssertRefused(rig, rig.Connect(new JoinMessage(good.Build + 1, good.RulesHash, 7, good.Token)), JoinRefusal.WrongVersion);
            AssertRefused(rig, rig.Connect(new JoinMessage(good.Build, good.RulesHash ^ 1, 7, good.Token)), JoinRefusal.WrongRules);
            AssertRefused(rig, rig.Connect(RawClient.JoinFor(5, match: 8)), JoinRefusal.WrongMatch);
            AssertRefused(rig, rig.Connect(new JoinMessage(good.Build, good.RulesHash, 7, new byte[] { 5, 5 })), JoinRefusal.BadToken);

            // Another protocol: only the first byte is known to mean the same.
            var stranger = rig.Connect(null);
            stranger.EachUpdate = c => c.Channel.Send(ChannelLane.Reliable, new byte[] { MessageCodec.ProtocolVersion + 1, 77 });
            AssertRefused(rig, stranger, JoinRefusal.WrongVersion);

            for (int seat = 1; seat < WorldState.SeatCount; seat++) rig.Seat(seat);
            AssertRefused(rig, rig.Connect(RawClient.JoinFor(3)), JoinRefusal.MatchFull);
            Assert.False(player.IsClosed);
            Assert.Empty(player.Received.OfType<JoinRefusedMessage>());

            // Lost packets do not swallow the answer.
            for (int i = 0; i < 10; i++)
            {
                var far = rig.Connect(RawClient.JoinFor(3), new DevNet.LinkConditions(delayMs: 70, jitterMs: 10, lossPerThousand: 200, reorderPerThousand: 10));
                rig.Run(5000);
                Assert.Equal(JoinRefusal.MatchFull, Assert.IsType<JoinRefusedMessage>(Assert.Single(far.Received)).Reason);
            }
        }

        [Fact]
        public void Match_over_reaches_whoever_is_still_at_the_door()
        {
            var rig = new HostRig(Settings(tickLimit: 60));
            var early = rig.Connect(null); // Connected, but has not asked for a seat.
            var player = rig.Seat(0);
            for (int i = 0; i < 1000 && rig.Host.State == HostState.Playing; i++) rig.Run(5);
            Assert.Equal(HostState.Ending, rig.Host.State);
            var late = rig.Connect(RawClient.JoinFor(1));
            AssertRefused(rig, late, JoinRefusal.MatchOver);
            AssertRefused(rig, early, JoinRefusal.MatchOver);
            Assert.NotNull(player.Finish);
            Assert.Empty(player.Received.OfType<JoinRefusedMessage>());
            rig.Run(500);
            Assert.Equal(HostState.Done, rig.Host.State);
        }

        [Fact]
        public void Newcomers_cannot_keep_a_finished_match_open()
        {
            var rig = new HostRig(Settings());
            rig.Seat(0);
            rig.Host.Stop();
            for (int i = 0; i < 120 && rig.Host.State != HostState.Done; i++)
            {
                // This one is never polled, so it never answers and never closes.
                rig.Host.Add(DevNet.MemoryChannel.CreatePair(DevNet.LinkConditions.Perfect, 1).Server);
                rig.Run(100);
            }
            Assert.Equal(HostState.Done, rig.Host.State);
        }

        [Fact]
        public void A_crowd_is_told_that_the_server_is_busy()
        {
            var rig = new HostRig(Settings());
            var crowd = Enumerable.Range(0, MatchHost.MaxUnseated + 5).Select(_ => rig.Connect(null)).ToList();
            rig.Run(300);
            var turnedAway = crowd.Where(c => c.IsClosed).ToList();
            Assert.Equal(5, turnedAway.Count);
            Assert.All(turnedAway, c => Assert.Equal(JoinRefusal.ServerBusy, Assert.IsType<JoinRefusedMessage>(Assert.Single(c.Received)).Reason));

            // Far more than that is not worth an answer each.
            var mob = Enumerable.Range(0, 100).Select(_ => rig.Connect(null)).ToList();
            rig.Run(300);
            Assert.All(mob, c => Assert.True(c.IsClosed));
            Assert.InRange(mob.Count(c => c.Received.Count > 0), 1, 50);
        }

        [Fact]
        public void Seat_is_confirmed()
        {
            var rig = new HostRig(Settings(startPlayers: 2));
            foreach (int seat in new[] { 4, 1 })
            {
                // Also while the match still waits.
                var client = rig.Seat(seat);
                Assert.Equal(seat, Assert.Single(client.Received.OfType<SeatMessage>()).Seat);
            }
            rig.Run(1000);
            Assert.All(rig.Clients, c => Assert.Single(c.Received.OfType<SeatMessage>()));

            rig.Clients[0].Channel.Close();
            rig.Run(100);
            Assert.Equal(4, Assert.Single(rig.Seat(4).Received.OfType<SeatMessage>()).Seat);
        }

        [Fact]
        public void Order_reason_is_private()
        {
            var casting = new RefusingCasts();
            var world = new WorldState(1, Enumerable.Repeat(HeroDef.Jinwoo, WorldState.SeatCount).ToArray());
            var rig = new HostRig(Settings(), new Simulation(world, new CommandIntake(), new MovementStage(), new CombatStage(), casting, casting, MatchMaps.Crossroads.Map));
            var others = new[] { 1, 3, 5 }.Select(rig.Seat).ToList();
            others[1].Order(1, Verb.Hold); // Red has someone who plays, so the match goes on when seat 5 dies below.
            var player = rig.Seat(0);

            player.Order(1, Verb.Move, x: Crossroads.HalfWidthMm + 1);
            rig.Run(40);
            player.Order(2, Verb.AttackTarget, target: 2);
            rig.Run(40);
            player.Order(3, Verb.AttackTarget);
            rig.Run(40);
            player.Order(4, Verb.Hold);
            rig.Run(40);
            casting.Next = new CastRefusal(0, 4, CastRefusalReason.NotReady);
            rig.Run(100);
            Assert.Equal(new[] { (1, OrderRefusal.OutsideMap), (2, OrderRefusal.TargetIsAlly), (3, OrderRefusal.NoSuchTarget), (4, OrderRefusal.NotReady) },
                Refusals(player).Select(r => (r.Sequence, r.Reason)));
            Assert.All(others, c => Assert.Empty(Refusals(c)));

            // An attack on an enemy in sight has no answer. For one out of sight it is the same as for nobody, wherever he is,
            // whatever he does and whether he lives.
            int sequence = 4;
            var near = new Vec2(-67_000, 2000);
            foreach (var (place, hp) in new[] { (near, 1200), (near, 0), (new Vec2(70_000, 39_000), 1200), (new Vec2(0, 0), 1), (new Vec2(0, 0), 0) })
            {
                player.Received.Clear();
                foreach (int target in new[] { 5, 6 })
                {
                    rig.Host.World.Heroes[target - 1].Position = place;
                    rig.Host.World.Heroes[target - 1].Hp = hp;
                    player.Order(++sequence, Verb.AttackTarget, target);
                    rig.Run(40);
                }
                rig.Run(70);
                Assert.Equal(sequence, player.Snapshots.Last().LastSequence);
                Assert.Equal(place == near ? Array.Empty<(int, OrderRefusal)>() : new[] { (sequence - 1, OrderRefusal.NoSuchTarget), (sequence, OrderRefusal.NoSuchTarget) },
                    Refusals(player).Select(r => (r.Sequence, r.Reason)));
            }

            // After a rejoin the numbers are those of the new connection. A late answer to the old one is for nobody.
            player.Channel.Close();
            rig.Run(100);
            var back = rig.Seat(0);
            casting.Next = new CastRefusal(0, sequence, CastRefusalReason.Busy);
            rig.Run(100);
            Assert.Empty(Refusals(back));
            back.Order(1, Verb.AttackTarget, target: 1);
            rig.Run(100);
            Assert.Equal((1, OrderRefusal.TargetIsAlly), Refusals(back).Select(r => (r.Sequence, r.Reason)).Single());
            Assert.All(others, c => Assert.Empty(Refusals(c)));
        }

        [Fact]
        public void Replies_are_bounded()
        {
            var rig = new HostRig(Settings());
            var good = rig.Seat(3);
            var flooder = rig.Seat(0);

            // The same refused order again and again is answered once.
            flooder.EachUpdate = c => c.Order(1, Verb.AttackTarget, target: 1);
            rig.Run(500);
            Assert.Single(Refusals(flooder));

            // New ones as fast as the host takes them.
            int sequence = 1;
            flooder.EachUpdate = c =>
            {
                for (int i = 0; i < 2; i++, sequence += 3)
                    c.Send(new CommandMessage(7, Enumerable.Range(1, 3).Select(n => new CommandIntent(sequence + n, 0, Verb.AttackTarget, 1, 0, 0)).ToArray()));
            };
            rig.Run(400);
            flooder.EachUpdate = null;
            rig.Run(100);
            Assert.False(flooder.IsClosed);
            Assert.True(sequence > 400, $"{sequence}");
            // The burst and one a tick. Every order counts as answered in the snapshots all the same.
            Assert.InRange(Refusals(flooder).Count(), MatchHost.ReplyBurst, 1 + MatchHost.ReplyBurst + 15);
            Assert.Equal(sequence, flooder.Snapshots.Last().LastSequence);

            // One a tick, as an honest client sends at most, is always answered once the burst is back.
            rig.Run(1000);
            int before = Refusals(flooder).Count();
            for (int i = 0; i < 60; i++)
            {
                flooder.Order(++sequence, Verb.AttackTarget, target: 1);
                rig.Run(35);
            }
            rig.Run(100);
            Assert.Equal(60, Refusals(flooder).Count() - before);
            Assert.False(good.IsClosed);
            Assert.Empty(Refusals(good));
        }

        /// <summary>Says no exactly when the test wants it, whatever the hero could really do.</summary>
        private sealed class RefusingCasts : ICastingStage, IProjectileStage
        {
            public CastRefusal? Next { get; set; }

            public void StartCasts(WorldState world, TickData tick)
            {
                if (Next.HasValue) tick.CastRefusals.Add(Next.Value);
                Next = null;
            }

            public void MoveDashes(WorldState world, TickData tick) { }
            public void ReleaseCasts(WorldState world, TickData tick) { }
            public void FlyShots(WorldState world, TickData tick) { }
        }
    }
}
