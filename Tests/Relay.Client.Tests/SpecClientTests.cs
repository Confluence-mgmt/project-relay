using Relay.Protocol;
using Relay.Sim;

namespace Relay.Client.Tests
{
    /// <summary>The choice from the button to the packet, whose 1 and 2 are, and what a spec does to the own hero before the server answers.</summary>
    public class SpecClientTests
    {
        private static readonly SmithSnapshot Kneeling = Smith();

        private readonly FakeChannel _channel = new();
        private readonly MatchClient _client;
        private int _tick = 100, _now;

        public SpecClientTests()
        {
            _client = new MatchClient(_channel, 7, 0, new OwnHeroRules(Enumerable.Repeat(HeroDef.Jinwoo, WorldState.SeatCount).ToArray(), null));
            _client.Update(0);
            _channel.FromServer(new SeatMessage(0));
        }

        private static SmithSnapshot Smith(params int[] claims) => new(true, 2, null, null, claims.Select(id => new SmithClaimSnapshot(id, 90, null)).ToArray(), null, null);

        /// <summary>The next snapshot. The server has read this many orders.</summary>
        private void See(SmithSnapshot? smith, int read, int ticks = 2)
        {
            _tick += ticks;
            var plain = Snapshots.At(_tick);
            _channel.FromServer(new SnapshotMessage(_tick, read, plain.Heroes, plain.Own!, smith: smith));
            for (int i = 0; i < 4; i++) _client.Update(_now += 17);
        }

        [Fact]
        public void A_choice_goes_out_and_takes_nothing_away()
        {
            See(null, 0);
            Assert.True(_client.Move(new Vec2(1_000, 0)));
            Assert.True(_client.Choose(ChoiceTier.Branch, ChoiceSide.Right));
            Assert.True(_client.Move(new Vec2(2_000, 0)));
            See(null, 0);
            Assert.True(_client.Choose(ChoiceTier.Upgrade, ChoiceSide.Left));
            See(null, 0);
            Assert.False(_client.Choose(ChoiceTier.Upgrade, (ChoiceSide)3));
            Assert.Equal(new[] { (Verb.Move, 0), (Verb.Choose, 2), (Verb.Move, 0), (Verb.Choose, 3) },
                _channel.Commands.SelectMany(c => c.Message.Commands).DistinctBy(c => c.Sequence).Select(c => (c.Verb, c.TargetId)));
            // The own hero knows nothing of it, so he goes on.
            Assert.Equal(new Vec2(2_000, 0), ((WorldState)typeof(OwnHero).GetField("_world", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!.GetValue(_client.Own)!).Heroes[0].MoveGoal);
        }

        /// <summary>From the press of F until the server says that he does not claim (any more).</summary>
        [Fact]
        public void F_takes_the_keys_at_once()
        {
            See(Kneeling, 0);
            Assert.False(_client.IsClaiming);
            _client.Claim();
            Assert.True(_client.IsClaiming);
            See(Kneeling, 0); // the server has not read it
            Assert.True(_client.IsClaiming);
            See(Smith(1), 1);
            Assert.True(_client.IsClaiming);
            See(Smith(1), 1, ticks: 40);
            Assert.True(_client.IsClaiming);
            See(Kneeling, 1); // somebody hit him
            Assert.False(_client.IsClaiming);
        }

        /// <summary>A press a moment too early waits four ticks for the Smith to kneel. After that it is refused, and the keys are free again.</summary>
        [Fact]
        public void A_refused_F_gives_them_back()
        {
            See(Kneeling, 0);
            _client.Claim();
            _client.Update(_now += 17); // it leaves
            See(Kneeling, 1);
            Assert.True(_client.IsClaiming);
            See(Kneeling, 1, ticks: 4);
            Assert.True(_client.IsClaiming);
            See(Kneeling, 1, ticks: 2);
            Assert.False(_client.IsClaiming);

            // Somebody else claims: that is not him. And without a Smith there is nothing to wait for.
            See(Smith(2), 1);
            Assert.False(_client.IsClaiming);
            _client.Claim();
            Assert.True(_client.IsClaiming);
            _client.Update(_now += 17);
            See(null, 2);
            Assert.False(_client.IsClaiming);
        }

        /// <summary>Four orders wait already, so F leaves later. It is pressed all the same.</summary>
        [Fact]
        public void An_F_that_waits_counts()
        {
            See(Kneeling, 0);
            foreach (var slot in new[] { AbilitySlot.Q, AbilitySlot.W, AbilitySlot.E }) _client.Cast(slot, new Vec2(1, 0));
            _client.Claim();
            Assert.True(_client.IsClaiming);
        }

        /// <summary>Longbow leaps 3.0 m and not 3.8. The own hero does it before the server has answered, and nothing has to be put right.</summary>
        [Theory]
        [InlineData(SpecId.None, 3_800)]
        [InlineData(SpecId.Longbow, 3_000)]
        public void He_moves_as_his_spec_does(SpecId spec, int leap)
        {
            var server = new SmallServer(100, KiteKit.Practice, setUp: world => { if (spec != SpecId.None) world.Heroes[0].Take(new HeroSpec(spec), 0); });
            server.Run(600);
            var before = server.Own.Position;
            Assert.Equal(spec == SpecId.Longbow ? 13_000 : 10_000, server.Client.KitOf(1)!.Q!.Shot!.Value.RangeMm);
            server.Client.Cast(AbilitySlot.E, new Vec2(1, 0));
            server.Run(60);
            Assert.NotEqual(before, server.Own.Position);
            Assert.Equal(before, server.Me.Position); // he is ahead of the server
            server.Run(1_500);
            Assert.InRange((server.Me.Position - before).Length, leap - 50, leap + 50);
            Assert.Equal(server.Me.Position, server.Own.Position);
            Assert.Empty(server.Corrections);
        }

        /// <summary>The server may say it any time. Until then nobody has one.</summary>
        [Fact]
        public void Everybodys_kit_follows_his_spec()
        {
            var server = new SmallServer(0, BraumKit.Practice);
            server.Run(300);
            Assert.All(Enumerable.Range(1, 6), id => Assert.Same(BraumKit.Practice, server.Client.KitOf(id)));
            server.World.Heroes[3].Take(new HeroSpec(SpecId.Vanguard, UpgradeId.WarCry), server.World.Tick);
            server.Run(300);
            Assert.Equal(360, server.Client.KitOf(4)!.W!.CooldownTicks);
            Assert.Equal(new ChoiceNode(ChoiceSide.Right, SpecTable.Of(SpecId.Vanguard).LeftUpgrade == UpgradeId.WarCry ? ChoiceSide.Left : ChoiceSide.Right), server.Client.State.Newest!.Find(4)!.Value.Node);
            Assert.Equal(HeroKind.Braum, HeroKinds.Of(server.Client.KitOf(4)!));
            Assert.Null(server.Client.KitOf(0));
        }
    }
}
