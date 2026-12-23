using Relay.Content;
using Relay.Protocol;
using Relay.Sim;

namespace Relay.Client.Tests
{
    /// <summary>The shop, from the call to the packet, and what the player's own machine makes of the bag that it is told.</summary>
    public class ShopClientTests
    {
        private readonly FakeChannel _channel = new();
        private readonly MatchClient _client;
        private int _tick, _now;

        public ShopClientTests()
        {
            _client = new MatchClient(_channel, 7, 0, new OwnHeroRules(Enumerable.Repeat(JinwooKit.Hero, WorldState.SeatCount).ToArray(), MatchMaps.FullCrossroads.Map));
            _client.Update(0);
            _channel.FromServer(new SeatMessage(0));
        }

        private void See(params ItemId[] items)
        {
            _tick += 2;
            var world = new WorldState(1, Enumerable.Repeat(JinwooKit.Hero, WorldState.SeatCount).ToArray()) { Tick = _tick };
            var bag = new HeroBag(items.Concat(new ItemId[ItemTable.SlotCount - items.Length]).ToArray(), 0);
            var match = new MatchSnapshot(5_000, default, Array.Empty<CampTimerSnapshot>(), Array.Empty<HeroReturn>(), Array.Empty<UnitSnapshot>(), BagSnapshot.From(bag));
            world.Heroes[0].Trade(_ => ShopRefusal.None);
            world.Heroes[0].Carry(bag);
            _channel.FromServer(new SnapshotMessage(_tick, 0, world.Heroes.Select(h => HeroSnapshot.From(h, 0, 0)).ToArray(), OwnSnapshot.From(world.Heroes[0], 0, 0), match));
            for (int i = 0; i < 4; i++) _client.Update(_now += 17);
        }

        private HeroState Small => ((WorldState)typeof(OwnHero).GetField("_world", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!.GetValue(_client.Own)!).Heroes[0];

        /// <summary>None of them takes the place of a walk or another purchase, and none is guessed.</summary>
        [Fact]
        public void Every_order_is_sent_once()
        {
            See();
            Assert.True(_client.Buy(ItemId.HeartStone));
            Assert.True(_client.BuyNext(false));
            Assert.True(_client.Move(new Vec2(1_000, 0)));
            See();
            Assert.True(_client.BuyNext(true) && _client.UndoTrade() && _client.Sell(5));
            Assert.False(_client.Sell(6) || _client.Sell(-1));
            for (int i = 0; i < 4; i++) See();
            Assert.Equal(new[] { (Verb.Buy, 3), (Verb.BuyNext, 0), (Verb.Move, 0), (Verb.BuyNext, 1), (Verb.UndoTrade, 0), (Verb.Sell, 5) },
                _channel.Commands.SelectMany(c => c.Message.Commands).DistinctBy(c => c.Sequence).Select(c => (c.Verb, c.TargetId)));
            Assert.True(Small.Bag.IsEmpty);
        }

        [Fact]
        public void The_own_numbers_follow_the_bag()
        {
            See();
            Assert.Equal((100, 880), (Small.BasicDamage, Small.MaxHp));
            See(ItemId.None, ItemId.Grudgebearer);
            int damage = ItemTable.Of(ItemId.Grudgebearer).Of(StatKind.AttackDamage), health = ItemTable.Of(ItemId.Grudgebearer).Of(StatKind.Health);
            Assert.Equal((100 + damage, 880 + health), (Small.BasicDamage, Small.MaxHp));
            See();
            Assert.Equal((100, 880), (Small.BasicDamage, Small.MaxHp));
        }
    }
}
