using Relay.Protocol;
using Relay.Sim;

namespace Relay.Server.Tests
{
    /// <summary>T-123: the own gold and items are exact, a foe's items are those of the last look, and his gold is told to nobody.</summary>
    public class ServerSecrecyTests
    {
        private static ItemId[] Items(ScoresMessage table, int seat) => table.Seats[seat].Items.Where(i => i != ItemId.None).ToArray();

        private static ScoresMessage Table(RawClient client) => client.Received.OfType<ScoresMessage>().Last();

        private static MatchSnapshot Match(RawClient client) => client.Views[^1].Match!;

        /// <summary>
        /// Red buys at home, unseen, comes to blue, goes, buys again, and buys while he lies dead beside blue. Each time blue knows only what it saw on him alive.
        /// </summary>
        [Fact]
        public void A_purchase_out_of_sight_betrays_nothing()
        {
            var units = new ScriptedUnits();
            var rig = ScriptedUnits.Rig(units, players: 2, hero: JinwooKit.Hero, economy: new EconomyStage());
            var blue = rig.Seated(0, acknowledges: true);
            var red = rig.Seated(3, acknowledges: true);
            var world = rig.Host.World;
            Vec2 home = world.Heroes[3].Position;
            int sequence = 0;
            units.EachTick = (w, tick) =>
            {
                if (w.Tick % 10 == 0 && w.Tick <= 200) ScriptedUnits.Hit(w, tick, 4, ScriptedUnits.Spawn(w, Team.Blue, 40_000, 26_000), 5_000); // his gold
                if (w.Tick == 500) ScriptedUnits.Hit(w, tick, 1, 4, 50_000);
            };
            void Until(int tick)
            {
                while (world.Tick < tick) rig.Run(5);
            }

            red.Order(++sequence, Verb.Buy, (int)ItemId.IronSpike);
            Until(60);
            Assert.Equal((1, 0), (Items(Table(red), 3).Length, Items(Table(blue), 3).Length));
            Assert.Equal(ItemId.IronSpike, Match(red).Bag.Slots[1]);
            Assert.Equal((ItemTable.Of(ItemId.IronSpike).Price, 1), (Match(red).Bag.SpentGold, Match(red).Bag.UndoCount));
            Assert.Equal(BagSnapshot.Empty, Match(blue).Bag); // he hears of his own only
            Assert.Equal(0, Match(blue).Gold);
            Assert.True(Match(red).Gold > 0);

            // Seen for a moment: now blue knows.
            world.Heroes[0].Position = new Vec2(0, 26_000);
            world.Heroes[3].Position = new Vec2(5_000, 26_000);
            Until(250);
            Assert.Equal(new[] { ItemId.IronSpike }, Items(Table(blue), 3));

            // Home again: he buys more, and not a byte that blue gets has changed for it.
            world.Heroes[3].Position = home;
            Until(260);
            int packets = blue.Received.OfType<ScoresMessage>().Count();
            red.Order(++sequence, Verb.Buy, (int)ItemId.Sandals);
            Until(300);
            Assert.Equal(new[] { ItemId.Sandals, ItemId.IronSpike }, Items(Table(red), 3));
            Assert.Equal(new[] { ItemId.IronSpike }, Items(Table(blue), 3));
            Assert.Equal(packets, blue.Received.OfType<ScoresMessage>().Count());

            // He comes back with them, falls beside blue, and buys from the ground. That is not seen on him.
            world.Heroes[3].Position = new Vec2(5_000, 26_000);
            Until(505);
            Assert.False(world.Heroes[3].IsAlive);
            red.Order(++sequence, Verb.Sell, 1);
            Until(530);
            Assert.Equal(new[] { ItemId.Sandals }, Items(Table(red), 3));
            Assert.Equal(new[] { ItemId.Sandals, ItemId.IronSpike }, Items(Table(blue), 3));

            // In no message to blue is there a word of red's gold, whatever kind it is.
            Assert.All(blue.Received.OfType<AnnouncementMessage>().Where(a => a.Kind == MatchEventKind.GoldEarned), a => Assert.Equal(1, a.UnitId));
            Assert.All(blue.Views, v => Assert.Equal(0, v.Match!.Bag.SpentGold));
        }

        /// <summary>
        /// Red falls beside blue and buys or sells health from the ground. Blue goes on seeing the max health that he last saw on him alive, and red's own
        /// side sees the true one. Not even a player who comes later is told more.
        /// </summary>
        [Fact]
        public void The_max_health_of_the_dead_betrays_no_purchase()
        {
            foreach (bool sells in new[] { false, true })
            {
                var units = new ScriptedUnits();
                var rig = ScriptedUnits.Rig(units, players: 2, hero: JinwooKit.Hero, economy: new EconomyStage());
                var blue = rig.Seated(0, acknowledges: true);
                var red = rig.Seated(3, acknowledges: true);
                var world = rig.Host.World;
                units.EachTick = (w, tick) =>
                {
                    if (w.Tick % 10 == 0 && w.Tick <= 400) ScriptedUnits.Hit(w, tick, 4, ScriptedUnits.Spawn(w, Team.Blue, 40_000, 26_000), 5_000); // his gold
                    if (w.Tick == 500) ScriptedUnits.Hit(w, tick, 1, 4, 50_000);
                };
                void Until(int tick)
                {
                    while (world.Tick < tick) rig.Run(5);
                }
                HeroSnapshot Red(RawClient who) => who.Views[^1].Find(4)!.Value;

                Until(450);
                int bare = world.Heroes[3].MaxHp;
                if (sells) red.Order(1, Verb.Buy, (int)ItemId.HeartStone);
                Until(470);
                world.Heroes[0].Position = new Vec2(0, 26_000);
                world.Heroes[3].Position = new Vec2(5_000, 26_000);
                Until(505);
                int fell = world.Heroes[3].MaxHp;
                Assert.Equal((false, sells), (world.Heroes[3].IsAlive, fell > bare));
                Assert.Equal((0, fell), (Red(blue).Hp, Red(blue).MaxHp));

                if (sells) red.Order(2, Verb.Sell, 1);
                else red.Order(2, Verb.Buy, (int)ItemId.HeartStone);
                Until(515);
                int now = world.Heroes[3].MaxHp;
                Assert.NotEqual(fell, now);
                var later = rig.Seated(1, acknowledges: true);
                Until(530);
                Assert.Equal((fell, fell, now), (Red(blue).MaxHp, Red(later).MaxHp, Red(red).MaxHp));

                // Alive again, he shows what he has now.
                world.Heroes[3].Hp = now;
                Until(540);
                Assert.Equal(now, Red(blue).MaxHp);
            }
        }

        /// <summary>He comes upon somebody who already lies there. All he may know is what the level gives.</summary>
        [Fact]
        public void The_dead_that_were_never_seen_alive_show_no_items()
        {
            var units = new ScriptedUnits();
            var rig = ScriptedUnits.Rig(units, players: 2, hero: JinwooKit.Hero, economy: new EconomyStage());
            var blue = rig.Seated(0, acknowledges: true);
            var red = rig.Seated(3, acknowledges: true);
            var world = rig.Host.World;
            units.EachTick = (w, tick) =>
            {
                if (w.Tick % 10 == 0 && w.Tick <= 200) ScriptedUnits.Hit(w, tick, 4, ScriptedUnits.Spawn(w, Team.Blue, 40_000, 26_000), 5_000);
                if (w.Tick == 300) ScriptedUnits.Hit(w, tick, EntityIds.None, 4, 50_000);
            };
            while (world.Tick < 250) rig.Run(5);
            int bare = world.Heroes[3].MaxHp;
            red.Order(1, Verb.Buy, (int)ItemId.HeartStone);
            while (world.Tick < 310) rig.Run(5);
            Assert.True(!world.Heroes[3].IsAlive && world.Heroes[3].MaxHp > bare && blue.Views[^1].Find(4) == null);
            world.Heroes[0].Position = new Vec2(0, 26_000);
            world.Heroes[3].Position = new Vec2(5_000, 26_000);
            while (world.Tick < 320) rig.Run(5);
            Assert.Equal(bare, blue.Views[^1].Find(4)!.Value.MaxHp);
        }

        /// <summary>The numbers of items are those of heroes and minions too, and the server must not read them as such.</summary>
        [Fact]
        public void Orders_reach_the_shop_and_refusals_come_back()
        {
            var rig = ScriptedUnits.Rig(new ScriptedUnits(), players: 1, hero: JinwooKit.Hero, economy: new EconomyStage());
            var client = rig.Seated(0, acknowledges: true);
            int sequence = 0;
            foreach (var (verb, number) in new[] { (Verb.Buy, 3), (Verb.Buy, 6), (Verb.Buy, 0), (Verb.Buy, 200), (Verb.Sell, 0), (Verb.Sell, 1), (Verb.UndoTrade, 0), (Verb.UndoTrade, 0), (Verb.UndoTrade, 0), (Verb.BuyNext, 0) })
            {
                client.Order(++sequence, verb, number);
                rig.Run(100);
            }
            Assert.Equal(new[]
            {
                (2, OrderRefusal.TooLittleGold), (3, OrderRefusal.NothingThere), (4, OrderRefusal.NothingThere), (5, OrderRefusal.NothingThere), (9, OrderRefusal.NothingToUndo),
            }, client.Received.OfType<OrderRefusedMessage>().Select(r => (r.Sequence, r.Reason)));
            Assert.Equal(ItemId.Sandals, Match(client).Bag.Slots[ItemTable.BootsSlot]); // from the one key

            // Far from any number of an item the message itself is refused, like every other one that no game sends.
            foreach (int number in new[] { -1, 256 })
                Assert.Equal(MessageRefusal.OutOfRange, MessageCodec.Encode(new CommandMessage(7, new[] { new CommandIntent(1, 0, Verb.Buy, number, 0, 0) }), new byte[200], out _));
        }
    }
}
