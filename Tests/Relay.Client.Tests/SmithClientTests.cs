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

        [Fact]
        public void Held_early_counts()
        {
            See(Standing);
            Assert.True(_client.Claim());
            See(Standing);
            Assert.Equal(new[] { (Verb.Claim, 0) }, Said);
            See(Kneeling);
            Assert.Equal(new[] { (Verb.Claim, 0), (Verb.Claim, 0) }, Said);
            // Once. What breaks the claim needs a new press.
            See(Smith(2, new SmithClaimSnapshot(1, _tick, null)));
            See(Kneeling);
            Assert.Equal(2, Said.Length);

            // On his next visit the same, for whoever still holds it.
            See(null);
            See(Kneeling);
            Assert.Equal(3, Said.Length);
        }

        [Fact]
        public void Only_who_holds_it_asks_again()
        {
            See(Standing);
            _client.Claim();
            Assert.True(_client.LetGo());
            See(Kneeling);
            Assert.Equal(new[] { (Verb.Claim, 0), (Verb.LetGo, 0) }, Said);
            See(Standing);

            // Pressed in time, and the server had him on his knees before this client knew.
            _client.Claim();
            See(Smith(2, new SmithClaimSnapshot(1, _tick, null)));
            Assert.Equal(3, Said.Length);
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
