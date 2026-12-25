using Relay.Sim.Tests.Match;
using Relay.Sim.Tests.World;
using static Relay.Sim.ItemId;
using static Relay.Sim.ShopRefusal;

namespace Relay.Sim.Tests.Items
{
    /// <summary>The shop in a running match (docs/design/ITEMS.md, "The shop"). What it sells and for how much is in ShopTests.</summary>
    public class BuyingTests
    {
        private static readonly Vec2 Home = TestField.Crossroads.Fountain(Team.Blue);

        private static EconomyMatch Match(HeroDef? hero = null, int gold = 20_000) => new EconomyMatch(hero: hero ?? JinwooKit.Hero).Give(gold, gold, gold, gold, gold, gold);

        private static int Price(ItemId item) => ItemTable.Of(item).Price;

        /// <summary>What it adds. The numbers are those of the table, so that they may move there.</summary>
        private static int Of(ItemId item, StatKind stat) => ItemTable.Of(item).Of(stat);

        private static (int Seat, ShopRefusal Reason)[] Refused(EconomyMatch match) => match.Ticks.SelectMany(t => t.ShopRefusals).Select(r => (r.Seat, r.Reason)).ToArray();

        private static ItemId[] Items(EconomyMatch match, int seat = 0) => match.Hero(seat).Bag.Slots.Where(i => i != ItemId.None).ToArray();

        private static EconomyMatch Buy(EconomyMatch match, ItemId item, int seat = 0) => match.Send(seat, Verb.Buy, (int)item).Step();

        [Fact]
        public void Only_in_the_own_fountain_or_dead()
        {
            // Four metres from its middle, the edge included. The fountain of the others is none, and neither is the middle of the map.
            foreach (var (x, y, isOpen) in new[] { (0, 0, true), (0, 4_000, true), (0, 4_001, false), (-2 * Home.X, 0, false), (-Home.X, 0, false) })
            {
                var match = Match().Place(0, Home.X + x, Home.Y + y);
                Buy(match, IronSpike);
                Assert.Equal(isOpen ? new[] { IronSpike } : Array.Empty<ItemId>(), Items(match));
                Assert.Equal(isOpen ? Array.Empty<(int, ShopRefusal)>() : new[] { (0, NotAtHome) }, Refused(match));
                Assert.Equal(isOpen ? Price(IronSpike) : 0, match.Hero(0).Bag.SpentGold);
            }

            // Whoever is dead buys from where he lies, stays dead, and comes back with it.
            var dead = Match().Place(0, 0, 0).Hit(3, 4, 1).Until(4);
            Assert.False(dead.Hero(0).IsAlive);
            Buy(dead, HeartStone);
            int health = 880 + Of(HeartStone, StatKind.Health);
            Assert.Equal((0, health), (dead.Hero(0).Hp, dead.Hero(0).MaxHp));
            dead.ReturnEarly(0, 10).Until(11);
            Assert.Equal((health, health), (dead.Hero(0).Hp, dead.Hero(0).MaxHp));
        }

        /// <summary>What a hostile client sends gets a reason and changes nothing, and neither does the same command twice.</summary>
        [Fact]
        public void Every_refusal_has_a_reason_and_costs_nothing()
        {
            foreach (var (verb, number, why) in new[]
            {
                (Verb.Buy, 0, NothingThere), (Verb.Buy, 25, NothingThere), (Verb.Buy, 9_999, NothingThere), (Verb.Buy, -1, NothingThere), (Verb.Buy, int.MinValue, NothingThere),
                (Verb.Buy, (int)Slowheart, AlreadyOwned), (Verb.Buy, (int)Sandals, HasBoots), (Verb.Buy, (int)QuickSoles, HasBoots), (Verb.Buy, (int)IronSoles, AlreadyOwned),
                (Verb.Buy, (int)NettleMail, TooLittleGold), (Verb.Sell, 5, NothingThere), (Verb.Sell, 6, NothingThere), (Verb.Sell, -1, NothingThere), (Verb.Sell, int.MaxValue, NothingThere),
                (Verb.UndoTrade, 0, NothingToUndo),
            })
            {
                var match = Match(gold: Price(Slowheart) + Price(IronSoles) - ItemTable.StartGold + 100);
                Buy(match, Slowheart);
                Buy(match, IronSoles);
                match.Hero(0).Bag.EndUndo();
                ulong before = Bag(match);
                match.Send(0, verb, number).Step();
                Assert.Equal(new[] { (0, why) }, Refused(match));
                Assert.Equal(before, Bag(match));
            }

            var full = Match();
            for (int i = 0; i < 6; i++) Buy(full, HeartStone);
            Assert.Equal(5, Items(full).Length);
            Assert.Equal(new[] { (0, SlotsFull) }, Refused(full));

            // The same number again is the same command: it came twice over the line.
            var twice = Match();
            var command = new StampedCommand(0, new Command(0, 1, 0, Verb.Buy, (int)IronSpike, 0, 0));
            var simulation = new Simulation(twice.World, new StageSet(), field: TestField.Crossroads);
            simulation.Step(new[] { command, command });
            simulation.Step(new[] { command });
            Assert.Equal(new[] { IronSpike }, Items(twice));

            // A duel has no shop.
            var duel = new Simulation(1, Enumerable.Repeat(JinwooKit.Hero, 6).ToArray());
            var tick = duel.Step(new[] { command });
            Assert.Equal(RejectReason.UnknownVerb, Assert.Single(tick.Rejections).Reason);

            static ulong Bag(EconomyMatch match)
            {
                var hasher = new StateHasher();
                match.Hero(0).Bag.WriteTo(hasher);
                return hasher.Checksum;
            }
        }

        [Fact]
        public void Nobody_can_buy_with_the_gold_of_another()
        {
            var match = Match(gold: 0).Give(0, 20_000);
            Buy(match, Slowheart, seat: 0);
            Buy(match, Slowheart, seat: 1);
            Assert.Equal(new[] { (0, TooLittleGold) }, Refused(match));
            Assert.Equal((0, Price(Slowheart)), (match.Hero(0).Bag.SpentGold, match.Hero(1).Bag.SpentGold));
            Assert.Equal((0, 20_000), (match.Gold(0), match.Gold(1))); // what was earned is not touched, so the bounty does not notice
        }

        /// <summary>Attack damage, health, armor, magic resist and ability power of items count from the tick on.</summary>
        [Fact]
        public void The_numbers_grow()
        {
            var match = Match();
            var bought = new[] { Grudgebearer, NettleMail, Hushcloak, IronSoles, GlowShard };
            foreach (var item in bought) Buy(match, item);
            int All(StatKind stat) => bought.Sum(i => Of(i, stat));
            var hero = match.Hero(0);
            int attack = All(StatKind.AttackDamage), armor = 25 + All(StatKind.Armor);
            Assert.True(attack > 0 && armor > 25 && All(StatKind.MagicResist) > 0 && All(StatKind.AbilityPower) > 0);
            Assert.Equal((880 + All(StatKind.Health), 100 + attack, armor, 30 + All(StatKind.MagicResist), All(StatKind.AbilityPower)),
                (hero.MaxHp, hero.BasicDamage, hero.ResistTo(HitKind.Physical), hero.ResistTo(HitKind.Magic), hero.Sheet![StatKind.AbilityPower]));
            Assert.Equal(hero.MaxHp, hero.Hp); // he was full before
            // Of his attack damage from items a jab gains 25%, the last punch 90%, the dragon 120%.
            Assert.Equal((55 + Share(attack, 25), 200 + Share(attack, 90), 200 + Share(attack, 120)), (hero.DamageOf(AmountId.Jab, 0).Damage, hero.DamageOf(AmountId.Cross, 0).Damage, hero.DamageOf(AmountId.Dragon, 0).Damage));

            // A hit of 100 does 100 * 100 / (100 + armor), to the nearest. The cloak takes 40% off this one.
            match.Hit(20, 4, 1, 100).Until(21);
            Assert.Equal(hero.MaxHp - (int)Math.Round(6_000.0 / (100 + armor)), hero.Hp);

            // Braum's charge and wall gain 8% of the health from items.
            var braum = Buy(Match(BraumKit.Hero), Slowheart).Hero(0);
            int more = Share(Of(Slowheart, StatKind.Health), 8);
            Assert.Equal((100 + more, 170 + more), (braum.DamageOf(AmountId.Shoulder, 0).Damage, braum.DamageOf(AmountId.Rampart, 0).Damage));

            static int Share(int amount, int percent) => amount * percent / 100;
        }

        /// <summary>The sheet is kept between two changes. It must be the one of now, whatever changed and in which copy.</summary>
        [Fact]
        public void The_sheet_always_follows()
        {
            var match = Match();
            var hero = match.Hero(0);
            int spike = Of(IronSpike, StatKind.AttackDamage), stone = Of(HeartStone, StatKind.Health);
            Check(100, 880);
            Buy(match, IronSpike);
            Check(100 + spike, 880);
            hero.RaiseTo(2);
            Check(103 + spike, 918);
            Buy(match, HeartStone);
            Check(103 + spike, 918 + stone);
            var copy = match.World.Clone().Heroes[0];
            match.Send(0, Verb.UndoTrade).Step();
            Check(103 + spike, 918);
            Assert.Equal(918 + stone, copy.MaxHp);
            copy.Trade(bag => bag.Sell(1, true));
            Assert.Equal((103, 103 + spike), (copy.BasicDamage, hero.BasicDamage));
            match.Send(0, Verb.Sell, 1).Step();
            Check(103, 918);

            void Check(int damage, int health) => Assert.Equal((damage, health), (hero.BasicDamage, hero.MaxHp));
        }

        /// <summary>More health heals by what is new in this life. Buying, selling and taking back in a circle gives nothing.</summary>
        [Fact]
        public void Health_never_comes_back_twice()
        {
            var match = Match(gold: 50_000);
            var hero = match.Hero(0);
            int one = ItemTable.Of(HeartStone).Of(StatKind.Health), two = ItemTable.Of(Slowheart).Of(StatKind.Health);
            foreach (var (item, more) in new[] { (HeartStone, one), (HeartStone, 0), (HeartStone, 0), (Slowheart, two - one) })
            {
                Assert.Equal(400 + more, Traded(400, m => Buy(m, item)));
                Assert.Equal(400, Traded(400, m => m.Send(0, Verb.UndoTrade).Step()));
            }

            // The fountain heals on some ticks. This is what the trade alone does.
            int Traded(int hp, Action<EconomyMatch> how)
            {
                while (FountainRules.ActsOn(match.World.Tick) || match.World.Tick % Simulation.TicksPerSecond == 0) match.Step();
                hero.Hp = hp;
                how(match);
                return hero.Hp;
            }
        }

        /// <summary>Everything can be taken back at full price until he leaves, is hurt, casts, attacks or returns to life.</summary>
        [Fact]
        public void Undo_until_he_had_something_of_it()
        {
            EconomyMatch Bought() => Buy(Buy(Match(), IronSpike), Grudgebearer);
            var back = Bought().Until(20).Send(0, Verb.UndoTrade).Step();
            Assert.Equal(new[] { IronSpike }, Items(back));
            Assert.Equal(Price(IronSpike), back.Hero(0).Bag.SpentGold);
            Assert.Empty(Items(back.Send(0, Verb.UndoTrade).Step()));
            Assert.Equal(0, back.Hero(0).Bag.SpentGold);

            var sold = Bought().Send(0, Verb.Sell, 1).Step();
            Assert.Equal(Price(Grudgebearer) - HeroBag.SalePrice(Grudgebearer), sold.Hero(0).Bag.SpentGold);
            Assert.Equal(new[] { Grudgebearer }, Items(sold.Send(0, Verb.UndoTrade).Step()));
            Assert.Equal(Price(Grudgebearer), sold.Hero(0).Bag.SpentGold);

            foreach (var (name, how) in new (string, Action<EconomyMatch>)[]
            {
                ("leaves", m => m.Place(0, Home.X, Home.Y + 4_001).Step().Place(0, Home.X, Home.Y).Step()),
                ("hurt", m => m.Hit(m.World.Tick, 4, 1, 10).Step()),
                ("attacks", m => m.Place(4, Home.X + 1_000, Home.Y).Send(0, Verb.AttackTarget, 5).Step().Step().Step().Step().Step()),
                ("casts", m => m.Send(0, Verb.CastW, x: 1).Step()),
                ("returns", m => m.Hit(m.World.Tick, 4, 1).Step().ReturnEarly(0, m.World.Tick + 1).Step().Step()),
            })
            {
                var match = Bought();
                how(match);
                match.Send(0, Verb.UndoTrade).Step();
                Assert.True(Refused(match).SequenceEqual(new[] { (0, NothingToUndo) }), name);
                Assert.Equal(new[] { Grudgebearer }, Items(match));
            }

            // The dead may take back what they bought before and after.
            var dead = Match().Place(0, 0, 0).Hit(3, 4, 1).Until(4);
            Buy(dead, IronSpike).Until(10).Send(0, Verb.UndoTrade).Step();
            Assert.Empty(Items(dead));
        }

        /// <summary>
        /// What he buys while a blow or a cast of his runs counts for it, so it is bought for good, also on the tick on which the blow lands. When it is
        /// over, all is as before.
        /// </summary>
        [Fact]
        public void No_undo_of_what_a_running_blow_or_cast_may_have_used()
        {
            EconomyMatch Attacks()
            {
                var match = Match().Place(4, Home.X + 1_000, Home.Y).Send(0, Verb.AttackTarget, 5).Step();
                while (match.World.Tick < 10 && match.Hero(0).Windup == null) match.Step();
                Assert.NotNull(match.Hero(0).Windup);
                return match;
            }
            EconomyMatch CastsQ()
            {
                var match = Match().Send(0, Verb.CastQ, x: 1).Step();
                Assert.NotNull(match.Hero(0).Cast);
                return match;
            }

            int release = Attacks().Hero(0).Windup!.Value.StartTick + JinwooKit.Hero.Basic.WindupTicks;
            foreach (int buyTick in new[] { release - 3, release }) StaysBought(Attacks().Until(buyTick), $"blow, {buyTick}");
            var q = JinwooKit.Hero.Ability(AbilitySlot.Q)!;
            foreach (int buyTick in new[] { 5, q.ControlTick - 1 }) StaysBought(CastsQ().Until(buyTick), $"Q, {buyTick}");

            // The blow did more with it, although it had begun without.
            int with = BlowOn(release, buys: true), without = BlowOn(release, buys: false);
            Assert.True(with > without, $"{with} with it, {without} without");

            var after = Buy(CastsQ().Until(q.ControlTick + 1), IronSpike).Send(0, Verb.UndoTrade).Step();
            Assert.Empty(Items(after));
            Assert.Empty(Refused(after));

            void StaysBought(EconomyMatch match, string when)
            {
                Buy(match, IronSpike).Send(0, Verb.UndoTrade).Step();
                Assert.True(Refused(match).SequenceEqual(new[] { (0, NothingToUndo) }), when);
                Assert.Equal(new[] { IronSpike }, Items(match));
            }

            int BlowOn(int tick, bool buys)
            {
                var match = Attacks().Until(tick);
                if (buys) match.Send(0, Verb.Buy, (int)IronSpike);
                return match.Step().Last.Events.Single(e => e.Kind == SimEventKind.Damage && e.SourceId == 1).Amount;
            }
        }

        /// <summary>What he bought while he lay dead is his for good when he stands again. Until then he may take it back.</summary>
        [Fact]
        public void No_undo_after_the_return_to_life()
        {
            var match = Match().Place(0, 0, 0).Hit(3, 4, 1).Until(4);
            Buy(match, IronSpike);
            Assert.Equal((false, 1), (match.Hero(0).IsAlive, match.Hero(0).Bag.UndoCount));
            match.ReturnEarly(0, 10).Until(11);
            Assert.True(match.Hero(0).IsAlive);
            match.Send(0, Verb.UndoTrade).Step();
            Assert.Equal(new[] { (0, NothingToUndo) }, Refused(match));
            Assert.Equal(new[] { IronSpike }, Items(match));
        }

        /// <summary>One key: the first gold goes into Sandals, which both specs need, and then the build comes, the largest step that he can pay at a time.</summary>
        [Fact]
        public void The_one_key_buys_the_build()
        {
            foreach (var hero in new[] { JinwooKit.Hero, BraumKit.Hero, KiteKit.Hero, VexKit.Hero })
            {
                var match = new EconomyMatch(hero: hero).Send(0, Verb.BuyNext).Send(0, Verb.BuyNext).Step();
                Assert.Contains(Sandals, ShopAdvice.BeforeTheSpec(hero.Stats!)); // right for both of his specs
                Assert.Equal(new[] { Sandals }, Items(match)); // his first gold, so the second press does nothing
                Assert.Equal(new[] { (0, TooLittleGold) }, Refused(match));

                match.Give(30_000);
                for (int i = 0; i < 6; i++) match.Send(0, Verb.BuyNext).Step();
                Assert.Equal(ShopAdvice.BuildOf(hero.Stats!).Items.Order(), Items(match).Order());
                match.Send(0, Verb.BuyNext).Step();
                Assert.Equal(NothingThere, Refused(match)[^1].Reason);
            }

            // Two presses with gold for two parts buy two different ones, also on the same tick. With the swap the list is another one.
            var parts = Match(gold: Price(Sandals) + Price(PlateScrap) - ItemTable.StartGold).Send(0, Verb.BuyNext).Send(0, Verb.BuyNext).Step();
            Assert.Equal(new[] { Sandals, PlateScrap }, Items(parts));
            var swapped = Match(BraumKit.Hero, gold: 20_000);
            for (int i = 0; i < 3; i++) swapped.Send(0, Verb.BuyNext, 1).Step();
            Assert.Contains(Rustfang, Items(swapped));
        }

        /// <summary>From the bytes of the file, every tick. Whoever was refused is refused again.</summary>
        [Fact]
        public void Plays_back_the_same()
        {
            var map = new NamedMap("test-full", TestField.Map);
            var kits = new[] { JinwooKit.Hero, BraumKit.Hero, KiteKit.Hero, JinwooKit.Hero, BraumKit.Hero, KiteKit.Hero };
            var simulation = new Simulation(3, kits, map.Map);
            var recorder = new ReplayRecorder(simulation, RulesVersion.Current, map: map);
            var random = new Random(5);
            var original = new List<ulong>();
            int refused = 0, bought = 0;
            var sequence = new int[6];
            for (int tick = 0; tick < 2_000; tick++)
            {
                var orders = new List<StampedCommand>();
                for (int seat = 0; seat < 6; seat++)
                    if (random.Next(20) == 0)
                    {
                        var verb = (Verb)random.Next((int)Verb.Buy, (int)Verb.BuyNext + 1);
                        orders.Add(new StampedCommand(tick, new Command(seat, ++sequence[seat], 0, verb, verb == Verb.Buy ? random.Next(0, 52) : random.Next(-1, 7), 0, 0)));
                    }
                var spent = simulation.World.Heroes.Select(h => h.Bag.SpentGold).ToArray();
                refused += recorder.Step(orders).ShopRefusals.Count;
                bought += simulation.World.Heroes.Count(h => h.Bag.SpentGold != spent[h.Seat]);
                original.Add(TestWorlds.Checksum(simulation.World));
                Assert.All(simulation.World.Heroes, h => Assert.InRange(h.Bag.PocketGold(simulation.World.EconomyMemory.GoldOf(h.Seat)), 0, 20_000));
            }
            Assert.True(refused > 50 && bought > 20, $"{refused} refused, {bought} done");

            Assert.Equal(ReplayReadStatus.Ok, MatchReplay.TryRead(recorder.ToReplay().ToBytes(), out var replay, out _));
            var player = new ReplayPlayer(replay!, map);
            var played = new List<ulong>();
            while (!player.IsAtEnd)
            {
                player.Step();
                played.Add(TestWorlds.Checksum(player.World));
            }
            Assert.Equal(original, played);
        }
    }
}
