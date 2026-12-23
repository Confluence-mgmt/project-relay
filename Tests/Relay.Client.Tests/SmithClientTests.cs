using Relay.Content;
using Relay.Protocol;
using Relay.Sim;

namespace Relay.Client.Tests
{
    /// <summary>F at the Smith, from the button to the packet, and what a screen gets to draw him with.</summary>
    public class SmithClientTests
    {
        private static readonly SmithSnapshot Standing = Smith(1), Kneeling = Smith(2);

        private readonly FakeChannel _channel = new();
        private readonly MatchClient _client;
        private int _tick, _now;

        public SmithClientTests()
        {
            _client = new MatchClient(_channel, 7, 0, new OwnHeroRules(Enumerable.Repeat(HeroDef.Jinwoo, WorldState.SeatCount).ToArray(), null));
            _client.Update(0);
            _channel.FromServer(new SeatMessage(0));
            See(null);
        }

        private static SmithSnapshot Smith(int seals, params SmithClaimSnapshot[] claims) => new(true, seals, null, null, claims, null, null);

        /// <summary>The next snapshot, and a packet's time later.</summary>
        private void See(SmithSnapshot? smith)
        {
            _tick += 2;
            var plain = Snapshots.At(_tick);
            _channel.FromServer(new SnapshotMessage(_tick, 0, plain.Heroes, plain.Own!, smith: smith));
            for (int i = 0; i < 4; i++) _client.Update(_now += 17);
        }

        /// <summary>Every order once, as the server reads them.</summary>
        private (Verb, int)[] Said => _channel.Commands.SelectMany(c => c.Message.Commands).DistinctBy(c => c.Sequence).Select(c => (c.Verb, c.TargetId)).ToArray();

        /// <summary>A player at a real Smith whose first seal is broken and whose second strike has left. Everything of him is done by the real rules.</summary>
        private static SmallServer AtTheSmith(int roundTripMs = 0)
        {
            var server = new SmallServer(roundTripMs, field: MatchMaps.FullCrossroads.Map.Field, setUp: world =>
            {
                world.Tick = 4_499;
                world.Heroes[0].Position = new Vec2(0, 2_000);
                world.Heroes[0].ImmuneEndTick = 9_999;
            });
            Until(server, 4_655);
            Block(server);
            Until(server, 4_895);
            server.World.Heroes[0].Position = new Vec2(0, 2_000);
            Until(server, 4_900);
            return server;
        }

        private static void Until(SmallServer server, int tick)
        {
            while (server.World.Tick < tick) server.Run(5);
        }

        /// <summary>At the end of the tick that was just played.</summary>
        private static void Block(SmallServer server) =>
            server.World.SmithMemory = server.World.SmithMemory.Block(server.World.Tick - 1, 2, new Vec2(0, 5_000), Direction.From(new Vec2(0, 1))).Next;

        /// <summary>
        /// F goes down and stays down. The server reads it on a tick, and this many ticks later he kneels: in the last four ticks before he can be claimed it
        /// counts, as every other button (ruling R121). Older than that it does not, and holding it is no press (ruling R27).
        /// </summary>
        [Theory]
        [InlineData(0, true)]
        [InlineData(3, true)]
        [InlineData(4, false)]
        [InlineData(30, false)]
        public void Held_early_counts(int ticksEarly, bool counts)
        {
            var server = AtTheSmith();
            int before = server.World.Seats[0].LastSequence;
            Assert.True(server.Client.Claim());
            while (server.World.Seats[0].LastSequence == before) server.Run(5);
            int read = server.World.Tick - 1;
            Until(server, read + ticksEarly + 1);
            Block(server);
            Assert.True(server.World.SmithMemory.IsKneeling);
            server.Run(1_000);
            Assert.Equal(counts ? new[] { read + ticksEarly + 1 } : Array.Empty<int>(), server.World.SmithMemory.Claims.Select(c => c.StartTick));
        }

        [Fact]
        public void Nobody_asks_again_for_who_holds_it()
        {
            See(Standing);
            _client.Claim();
            foreach (var smith in new[] { Standing, Kneeling, Smith(2, new SmithClaimSnapshot(1, _tick, null)), Kneeling, null, Kneeling }) See(smith);
            Assert.Equal(new[] { (Verb.Claim, 0) }, Said);
        }

        /// <summary>
        /// His second dash waits a few ticks for its turn at the server, and F takes it away. So the client's own guess that it still comes goes too, and he stands
        /// still on the screen. All three have to be true: F was the later press, he claims, and the server has read F.
        /// </summary>
        [Theory]
        [InlineData(true, true, true)]
        [InlineData(true, true, false)]
        [InlineData(true, false, true)]
        [InlineData(false, true, true)]
        public void F_takes_away_the_skill_that_waits(bool isLast, bool claims, bool isRead)
        {
            var world = new WorldState(1, Enumerable.Repeat(JinwooKit.Practice, WorldState.SeatCount).ToArray());
            for (int i = 1; i < 6; i++) world.Heroes[i].Position = new Vec2(60_000, 3_000 * i);
            var me = world.Heroes[0];
            me.Position = new Vec2(0, 2_000);
            var channel = new FakeChannel();
            var client = new MatchClient(channel, 7, 0, new OwnHeroRules(world.Heroes.Select(h => h.Def).ToArray(), null));
            void Hear(int tick, int read, SmithSnapshot smith)
            {
                world.Tick = tick;
                channel.FromServer(new SnapshotMessage(tick, read, world.Heroes.Select(h => HeroSnapshot.From(h, 1, 0)).ToArray(), OwnSnapshot.From(me, 1, 0), smith: smith));
            }
            client.Update(0);
            channel.FromServer(new SeatMessage(0));
            Hear(98, 0, Kneeling);
            client.Update(10);
            if (!isLast) client.Claim();
            client.Cast(AbilitySlot.E, new Vec2(1, 0));
            if (isLast) client.Claim();
            client.Update(50);
            // One count for all buttons.
            Assert.Equal(new[] { (1, isLast ? Verb.CastE : Verb.Claim), (2, isLast ? Verb.Claim : Verb.CastE) }, channel.Commands.Last().Message.Commands.Select(c => (c.Sequence, c.Verb)));

            me.Abilities[(int)AbilitySlot.E] = new AbilityState(1, 0, 103);
            Hear(100, isRead ? 2 : 1, claims ? Smith(2, new SmithClaimSnapshot(1, 99, null)) : Kneeling);
            client.Update(60);
            for (int ms = 70; ms < 400; ms += 10) client.Update(ms);
            bool isTaken = isLast && claims && isRead;
            Assert.Equal(isTaken, client.Own!.Position == new Vec2(0, 2_000));
        }

        /// <summary>He walks past the Smith and presses F. Once the server has read it he stands here too, where it says.</summary>
        [Fact]
        public void He_stops_when_the_server_says_so()
        {
            var server = AtTheSmith(100);
            Block(server);
            server.World.Heroes[0].Position = new Vec2(-2_500, 0);
            server.Run(300);
            server.Client.Move(new Vec2(20_000, 0));
            server.Run(250);
            server.Client.Claim();
            Assert.True(server.RunUntil(() => server.Client.State.Newest!.Smith!.Claims.Count == 1, 500));
            server.Run(700);
            Assert.Single(server.World.SmithMemory.Claims);
            Assert.Equal((server.Me.Position, (Vec2?)null), (server.Own.Position, server.Small.Heroes[0].MoveGoal));
        }

        /// <summary>Four orders between two packets are one too many. Letting go may still not get lost, or he would claim for ever.</summary>
        [Fact]
        public void Nothing_of_F_gets_lost()
        {
            _client.Claim();
            _client.Cast(AbilitySlot.Q, default);
            Assert.True(_client.PingLane(SmithLane.Lower));
            Assert.False(_client.PingLane(SmithLane.Upper));
            Assert.True(_client.LetGo());
            See(null);
            See(null);
            Assert.Equal(new[] { (Verb.Claim, 0), (Verb.CastQ, 0), (Verb.PingLane, 2), (Verb.LetGo, 0) }, Said);
        }

        [Fact]
        public void F_takes_no_order_away()
        {
            _client.Move(new Vec2(1_000, 0));
            _client.Claim();
            _client.Move(new Vec2(2_000, 0));
            _client.Move(new Vec2(3_000, 0));
            See(null);
            See(null);
            Assert.Equal(new[] { Verb.Move, Verb.Claim, Verb.Move }, Said.Select(s => s.Item1));
            Assert.False(_client.PingLane((SmithLane)3));
            Assert.False(_client.PingLane(0));
        }

        /// <summary>The own hero is not told of it, so he goes on as he was until the server says otherwise.</summary>
        [Fact]
        public void The_client_predicts_nothing_of_him()
        {
            List<Vec2> Walk(bool presses)
            {
                var server = new SmallServer(100);
                server.Run(500);
                server.Client.Move(new Vec2(9_000, 0));
                server.Run(300);
                if (presses)
                {
                    server.Client.Claim();
                    server.Client.PingLane(SmithLane.Upper);
                }
                var way = new List<Vec2>();
                server.Run(600, () => way.Add(server.Own.Position));
                Assert.False(server.Small.SmithMemory.IsHere);
                return way;
            }
            var plain = Walk(false);
            Assert.NotEqual(plain[0], plain[^1]);
            Assert.Equal(plain, Walk(true));
        }

        [Fact]
        public void What_he_did_comes_out_once()
        {
            var state = new ClientState(7);
            static SmithEventMessage Bell(int number) => new(number, number, SmithEventKind.Warned);
            Assert.True(state.Apply(Bell(1)));
            Assert.False(state.Apply(Bell(1)));
            // The others count on their own.
            Assert.True(state.Apply(Snapshots.Hit(1)));
            Assert.True(state.TryTakeSmithEvent(out var first));
            Assert.Equal(1, first!.Number);
            Assert.False(state.TryTakeSmithEvent(out _));
            for (int i = 2; i <= ClientState.MaxWaitingSmithEvents + 11; i++) state.Apply(Bell(i));
            Assert.True(state.TryTakeSmithEvent(out var oldest));
            Assert.Equal(12, oldest!.Number);

            _channel.FromServer(Bell(1));
            See(Kneeling);
            Assert.True(_client.State.TryTakeSmithEvent(out _));
            Assert.True(_client.State.Newest!.Smith!.IsKneeling);
        }
    }
}
