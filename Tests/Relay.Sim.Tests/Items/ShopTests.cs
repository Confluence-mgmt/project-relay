using Relay.Sim;
using Relay.Sim.Tests.World;
using static Relay.Sim.ItemId;

namespace Relay.Sim.Tests.Items
{
    public class ShopTests
    {
        private const int Rich = 100_000;

        private static HeroBag With(params ItemId[] items)
        {
            var bag = new HeroBag();
            foreach (var item in items) Assert.Equal(ShopRefusal.None, bag.Buy(item, Rich, isOpen: true));
            return bag;
        }

        private static ulong Hash(HeroBag bag)
        {
            var hasher = new StateHasher();
            bag.WriteTo(hasher);
            return hasher.Checksum;
        }

        // ---- buying ----

        [Fact]
        public void Everybody_starts_with_the_gold_for_one_part()
        {
            var bag = new HeroBag();
            Assert.Equal(500, bag.PocketGold(0));
            Assert.Equal(ShopRefusal.TooLittleGold, bag.Buy(Grudgebearer, 0, true));
            Assert.Equal(ShopRefusal.None, bag.Buy(IronSpike, 0, true));
            Assert.Equal((150, 350, 200), (bag.PocketGold(0), bag.SpentGold, bag.PocketGold(50)));
            Assert.Equal(new[] { None, IronSpike, None, None, None, None }, bag.Slots);
        }

        [Theory]
        [InlineData(2_499, ShopRefusal.TooLittleGold)]
        [InlineData(2_500, ShopRefusal.None)]
        public void The_last_gold_counts(int earned, ShopRefusal expected)
        {
            var bag = new HeroBag();
            Assert.Equal(expected, bag.Buy(Grudgebearer, earned, true));
            Assert.Equal(expected == ShopRefusal.None ? 0 : 2_999, bag.PocketGold(earned));
        }

        /// <summary>Its price all together, whichever part comes first, and with none at all.</summary>
        [Fact]
        public void Building_in_any_order_costs_the_same()
        {
            foreach (var item in ItemTable.All.Where(i => i.Kind != ItemKind.Part))
            {
                var parts = item.Parts;
                foreach (var order in new[] { parts.ToArray(), parts.Reverse().ToArray(), new[] { parts[0] }, new[] { parts[^1] }, Array.Empty<ItemId>(), parts.SelectMany(PartsOf).Take(5).ToArray() })
                {
                    var bag = With(order);
                    Assert.Equal(item.Price - bag.SpentGold, bag.PriceNow(item.Id)); // an axe that comes last takes its spike with it
                    if (order.SequenceEqual(parts)) Assert.Equal(item.CombinePrice, bag.PriceNow(item.Id));
                    Assert.Equal(ShopRefusal.None, bag.Buy(item.Id, Rich, true));
                    Assert.Equal(item.Price, bag.SpentGold);
                    Assert.Equal(item.Id, Assert.Single(bag.Slots, s => s != None));
                }
            }
        }

        private static int PriceOf(ItemId item) => ItemTable.Of(item).Price;
        private static IEnumerable<ItemId> PartsOf(ItemId item) => ItemTable.Of(item).Parts;

        /// <summary>
        /// Two Great Hearts and a Heart Stone are in one Slowheart, and a Heart Stone in each Great Heart: three stones all together. None is counted twice,
        /// and a fourth stays.
        /// </summary>
        [Fact]
        public void The_same_part_twice_and_parts_of_parts()
        {
            int whole = PriceOf(Slowheart), stone = PriceOf(HeartStone), great = PriceOf(GreatHeart);
            Assert.Equal(whole - stone, With(HeartStone).PriceNow(Slowheart));
            Assert.Equal(whole - 3 * stone, With(HeartStone, HeartStone, HeartStone).PriceNow(Slowheart));
            Assert.Equal(whole - great - 2 * stone, With(HeartStone, GreatHeart, HeartStone, HeartStone).PriceNow(Slowheart));
            // The stone inside the Great Heart that he has is paid. Of three more beside it only two are for the item: its own, and that of the second Great Heart.
            var three = With(GreatHeart, HeartStone, HeartStone, HeartStone);
            Assert.Equal(whole - great - 2 * stone, three.PriceNow(Slowheart));
            three.Buy(Slowheart, Rich, true);
            Assert.Equal(new[] { None, Slowheart, None, None, HeartStone, None }, three.Slots);
            var bag = With(HeartStone, HeartStone, HeartStone, HeartStone);
            Assert.Equal(whole - 3 * stone, bag.PriceNow(Slowheart));
            bag.Buy(Slowheart, Rich, true);
            Assert.Equal(new[] { None, Slowheart, None, None, HeartStone, None }, bag.Slots);
            // It is a part of others too, and only one of them gets it.
            Assert.Equal(PriceOf(Grudgebearer) - stone, bag.PriceNow(Grudgebearer));
            // A part of something else that he has is not free: the axe keeps its spike.
            Assert.Equal(PriceOf(AmbushersKnife), With(RedAxe).PriceNow(AmbushersKnife));
        }

        [Fact]
        public void It_stands_where_its_first_part_stood()
        {
            var bag = With(SandGlass, PlateScrap, HeartStone, IronSpike);
            bag.Buy(NettleMail, Rich, true); // the scrap is in its coat, or in it
            Assert.Equal(new[] { None, SandGlass, NettleMail, None, IronSpike, None }, bag.Slots);
            // The lower slot also when it is the second part of the item.
            bag.Buy(Counterweight, Rich, true);
            Assert.Equal(new[] { None, Counterweight, NettleMail, None, None, None }, bag.Slots);
        }

        // ---- slots ----

        [Fact]
        public void Five_items_and_one_pair_of_boots()
        {
            var bag = With(IronSpike, IronSpike, IronSpike, IronSpike, IronSpike);
            Assert.Equal(ShopRefusal.SlotsFull, bag.Buy(IronSpike, Rich, true));
            Assert.Equal(ShopRefusal.SlotsFull, bag.Buy(Cinderbook, Rich, true));
            // Its own parts make the room: the spike of its axe and two more.
            Assert.Equal(ShopRefusal.None, bag.Buy(Grudgebearer, Rich, true));
            Assert.Equal(ShopRefusal.None, bag.Buy(IronSoles, Rich, true));
            Assert.Equal(new[] { IronSoles, Grudgebearer, None, None, IronSpike, IronSpike }, bag.Slots);
        }

        [Fact]
        public void Nobody_wears_two_boots()
        {
            var bag = With(Sandals);
            Assert.Equal(Sandals, bag.Slots[0]);
            Assert.Equal(ShopRefusal.AlreadyOwned, bag.Buy(Sandals, Rich, true));
            Assert.Equal(PriceOf(StillSoles) - PriceOf(Sandals), bag.PriceNow(StillSoles));
            Assert.Equal(ShopRefusal.None, bag.Buy(StillSoles, Rich, true));
            Assert.Equal(PriceOf(StillSoles), bag.SpentGold);
            Assert.Equal(ShopRefusal.AlreadyOwned, bag.Buy(StillSoles, Rich, true));
            Assert.Equal(ShopRefusal.HasBoots, bag.Buy(IronSoles, Rich, true));
            Assert.Equal(ShopRefusal.HasBoots, bag.Buy(Sandals, Rich, true));
            Assert.Equal(ShopRefusal.None, bag.Sell(0, true));
            Assert.Equal(ShopRefusal.None, bag.Buy(IronSoles, Rich, true));
        }

        [Fact]
        public void The_same_full_item_only_once()
        {
            var bag = With(NettleMail);
            Assert.Equal(ShopRefusal.AlreadyOwned, bag.Buy(NettleMail, Rich, true));
            Assert.Equal(ShopRefusal.None, bag.Buy(PlateScrap, Rich, true));
            Assert.Equal(ShopRefusal.AlreadyOwned, bag.Buy(NettleMail, Rich, true));
        }

        // ---- where ----

        [Fact]
        public void Only_at_home_or_dead()
        {
            Vec2 fountain = new(-60_000, 0);
            Assert.True(HeroBag.IsOpen(true, fountain + new Vec2(4_000, 0), fountain));
            Assert.False(HeroBag.IsOpen(true, fountain + new Vec2(4_001, 0), fountain));
            Assert.True(HeroBag.IsOpen(false, default, fountain));

            var bag = With(IronSpike);
            ulong before = Hash(bag);
            Assert.Equal(ShopRefusal.NotAtHome, bag.Buy(HeartStone, Rich, false));
            Assert.Equal(ShopRefusal.NotAtHome, bag.Sell(1, false));
            Assert.Equal(ShopRefusal.NotAtHome, bag.Undo(false));
            Assert.Equal(before, Hash(bag));
        }

        /// <summary>A refusal changes nothing at all, and of several reasons it names the one that more gold would not cure.</summary>
        [Fact]
        public void A_refusal_says_why()
        {
            var bag = With(IronSpike, IronSpike, IronSpike, IronSpike, NettleMail, IronSoles);
            ulong before = Hash(bag);
            int broke = bag.SpentGold - ItemTable.StartGold;
            Assert.Equal(0, bag.PocketGold(broke));
            Assert.Equal(ShopRefusal.NothingThere, bag.Buy(None, broke, false));
            Assert.Equal(ShopRefusal.NothingThere, bag.Buy((ItemId)99, broke, false));
            Assert.Equal(ShopRefusal.NotAtHome, bag.Buy(NettleMail, broke, false));
            Assert.Equal(ShopRefusal.AlreadyOwned, bag.Buy(NettleMail, broke, true));
            Assert.Equal(ShopRefusal.HasBoots, bag.Buy(QuickSoles, broke, true));
            Assert.Equal(ShopRefusal.SlotsFull, bag.Buy(HeartStone, broke, true));
            Assert.Equal(ShopRefusal.TooLittleGold, bag.Buy(Grudgebearer, broke, true));
            foreach (int slot in new[] { -1, 6, int.MinValue }) Assert.Equal(ShopRefusal.NothingThere, bag.Sell(slot, true));
            Assert.Equal(before, Hash(bag));
            Assert.Throws<ArgumentOutOfRangeException>(() => bag.PocketGold(-1));
        }

        // ---- selling and taking back ----

        [Theory]
        [InlineData(IronSpike, 245)]
        [InlineData(Sandals, 210)]
        [InlineData(StoneMaul, 612)] // 612.5
        [InlineData(ClearSoles, 630)]
        [InlineData(Cinderbook, 2_100)]
        public void A_sale_pays_70_percent(ItemId item, int gold)
        {
            var bag = With(item);
            int before = bag.PocketGold(0);
            Assert.Equal(ShopRefusal.None, bag.Sell(ItemTable.Of(item).IsForFeet ? 0 : 1, true));
            Assert.Equal((before + gold, gold), (bag.PocketGold(0), HeroBag.SalePrice(item)));
            Assert.All(bag.Slots, s => Assert.Equal(None, s));
        }

        /// <summary>A second click on the same slot sells nothing else.</summary>
        [Fact]
        public void A_sale_leaves_a_hole()
        {
            var bag = With(IronSpike, HeartStone);
            bag.Sell(1, true);
            Assert.Equal(ShopRefusal.NothingThere, bag.Sell(1, true));
            Assert.Equal(HeartStone, bag.Slots[2]);
            bag.Buy(GlowShard, Rich, true);
            Assert.Equal(GlowShard, bag.Slots[1]);
        }

        /// <summary>In reverse order, at the full price, and the parts are back where they were.</summary>
        [Fact]
        public void Undo_goes_back_step_by_step()
        {
            var bag = new HeroBag();
            var steps = new List<(ItemId[] Slots, int Spent)>();
            void Note() => steps.Add((bag.Slots.ToArray(), bag.SpentGold));
            Note(); bag.Buy(HeartStone, Rich, true);
            Note(); bag.Buy(PlateScrap, Rich, true);
            Note(); bag.Buy(NettleMail, Rich, true);
            Note(); bag.Sell(1, true);
            Note(); bag.Buy(Slowheart, Rich, true);
            Assert.Equal(5, bag.UndoCount);
            foreach (var (slots, spent) in steps.AsEnumerable().Reverse())
            {
                Assert.Equal(ShopRefusal.None, bag.Undo(true));
                Assert.Equal(slots, bag.Slots);
                Assert.Equal(spent, bag.SpentGold);
            }
            Assert.Equal(ShopRefusal.NothingToUndo, bag.Undo(true));
        }

        [Fact]
        public void Undo_ends()
        {
            var bag = With(HeartStone, PlateScrap);
            bag.EndUndo();
            Assert.Equal(ShopRefusal.NothingToUndo, bag.Undo(true));
            bag.Buy(NettleMail, Rich, true);
            Assert.Equal(ShopRefusal.None, bag.Undo(true));
            Assert.Equal(ShopRefusal.NothingToUndo, bag.Undo(true));
            Assert.Equal((700, true, true), (bag.SpentGold, bag.Has(HeartStone), bag.Has(PlateScrap)));
        }

        /// <summary>
        /// Any order of purchases, sales, undos, pay and leaving home, against books kept a second time by the plainest rule: what he has and what he
        /// lost in sales is worth exactly what he spent.
        /// </summary>
        [Fact]
        public void No_gold_from_nothing()
        {
            var random = new Random(109);
            var ids = ItemTable.All.Select(i => i.Id).ToArray();
            int bought = 0, sold = 0, undone = 0, refused = 0;
            for (int match = 0; match < 200; match++)
            {
                var bag = new HeroBag();
                int earned = 0, lost = 0;
                var losses = new Stack<int>(); // what the sales of each step that can be undone cost him
                for (int i = 0; i < 500; i++)
                {
                    int kind = random.Next(100), before = bag.PocketGold(earned), worth = Worth(bag);
                    bool isOpen = random.Next(20) != 0;
                    ShopRefusal answer;
                    if (kind < 55)
                    {
                        var item = ids[random.Next(ids.Length)];
                        answer = bag.Buy(item, earned, isOpen);
                        if (answer == ShopRefusal.None)
                        {
                            bought++;
                            losses.Push(0);
                            Assert.True(bag.Has(item));
                        }
                        Assert.Equal(before - bag.PocketGold(earned), Worth(bag) - worth);
                    }
                    else if (kind < 70)
                    {
                        int slot = random.Next(-1, 7);
                        answer = bag.Sell(slot, isOpen);
                        if (answer == ShopRefusal.None)
                        {
                            sold++;
                            int loss = worth - Worth(bag) - (bag.PocketGold(earned) - before);
                            Assert.Equal((3 * (worth - Worth(bag)) + 9) / 10, loss); // what is sold pays 70%, rounded down
                            losses.Push(loss);
                            lost += loss;
                        }
                    }
                    else if (kind < 85)
                    {
                        answer = bag.Undo(isOpen);
                        if (answer == ShopRefusal.None)
                        {
                            undone++;
                            lost -= losses.Pop();
                        }
                    }
                    else
                    {
                        answer = ShopRefusal.None;
                        if (kind < 97) earned += random.Next(450);
                        else
                        {
                            bag.EndUndo();
                            losses.Clear();
                        }
                    }
                    if (answer != ShopRefusal.None)
                    {
                        refused++;
                        Assert.Equal((before, worth), (bag.PocketGold(earned), Worth(bag)));
                    }

                    Assert.Equal(losses.Count, bag.UndoCount);
                    Assert.InRange(bag.PocketGold(earned), 0, 500 + earned);
                    Assert.Equal(500 + earned, bag.PocketGold(earned) + Worth(bag) + lost);
                    // The slots hold what they may.
                    Assert.True(bag.Slots[0] == None || ItemTable.Of(bag.Slots[0]).IsForFeet);
                    Assert.DoesNotContain(bag.Slots.Skip(1), s => s != None && ItemTable.Of(s).IsForFeet);
                    var full = bag.Slots.Where(s => s != None && ItemTable.Of(s).Kind == ItemKind.Full).ToArray();
                    Assert.Equal(full.Length, full.Distinct().Count());
                }
            }
            Assert.True(bought > 5_000 && sold > 2_000 && undone > 2_000 && refused > 10_000, $"{bought} {sold} {undone} {refused}");

            static int Worth(HeroBag bag) => bag.Slots.Where(s => s != None).Sum(s => ItemTable.Of(s).Price);
        }

        /// <summary>A copy goes its own way, and everything that can make a difference later is in the checksum.</summary>
        [Fact]
        public void A_copy_and_its_checksum()
        {
            var bag = With(HeartStone, PlateScrap);
            var copy = bag.Clone();
            Assert.Equal(Hash(bag), Hash(copy));
            ulong before = Hash(bag);
            copy.Undo(true);
            copy.Undo(true);
            copy.Buy(Cinderbook, Rich, true);
            Assert.Equal(before, Hash(bag));
            Assert.Equal((2, 700), (bag.UndoCount, bag.SpentGold));

            var seen = new HashSet<ulong> { before, Hash(copy) };
            bag.EndUndo();
            Assert.True(seen.Add(Hash(bag)));
            Assert.True(seen.Add(Hash(With(PlateScrap, HeartStone))));

            // Both have nothing, spent 120 and can go back twice, but to different things.
            HeroBag one = With(HeartStone), other = With(GlowShard);
            one.Sell(1, true);
            other.Sell(1, true);
            Assert.Equal((one.SpentGold, one.UndoCount), (other.SpentGold, other.UndoCount));
            Assert.NotEqual(Hash(one), Hash(other));
        }

        /// <summary>The gold and the slots of every step that can be taken back too.</summary>
        [Fact]
        public void Every_field_is_in_the_checksum()
        {
            var bag = With(HeartStone, PlateScrap, NettleMail);
            var tried = new List<string>();
            Assert.Empty(StateFields.NotInChecksum(bag, () => Hash(bag), tried));
            Assert.Equal(4 * (6 + 1), tried.Count);
        }

        // ---- the one key ----

        /// <summary>
        /// The gold comes in bit by bit and he presses at once: parts first, never a detour, never something that he then does not need, and at the end he has the
        /// whole build for exactly its price.
        /// </summary>
        [Fact]
        public void Next_in_the_build()
        {
            foreach (var (build, goals) in ItemTable.Builds.SelectMany(b => new[] { (b, b.Items), (b, b.Swapped()) }))
            {
                // Before he has a spec he buys what fits both. None of it may be left over in the end.
                var early = new HeroBag();
                foreach (var part in ShopAdvice.BeforeTheSpec(build.Hero)) Assert.Equal(ShopRefusal.None, early.Buy(part, Rich, true));
                while (ShopAdvice.Next(early, Rich, goals) is NextPurchase step) Assert.Equal(ShopRefusal.None, early.Buy(step.Item, Rich, true));
                Assert.Equal((build.Items.Sum(PriceOf), string.Join(' ', goals.Order())), (early.SpentGold, string.Join(' ', early.Slots.Order())));

                var bag = new HeroBag();
                var bought = new List<ItemId>();
                for (int earned = 0; ShopAdvice.Next(bag, earned, goals) is NextPurchase next; earned += 50)
                {
                    Assert.True(earned < 30_000);
                    bool canPay = next.Price <= bag.PocketGold(earned);
                    Assert.Equal(canPay ? ShopRefusal.None : ShopRefusal.TooLittleGold, bag.Buy(next.Item, earned, true));
                    if (canPay) bought.Add(next.Item);
                    Assert.Equal(goals.First(i => i == next.Goal || !bag.Has(i)), next.Goal);
                }
                Assert.Equal(build.Items.Sum(PriceOf), bag.SpentGold);
                // Each item comes last of its own tree, and everything between two of them belongs to the second.
                int from = 0;
                foreach (var item in goals)
                {
                    int at = bought.IndexOf(item, from);
                    Assert.InRange(at - from, 1, 12);
                    var tree = Tree(item).ToList();
                    for (int i = from; i < at; i++) Assert.True(tree.Remove(bought[i]), $"{bought[i]} on the way to {item}");
                    from = at + 1;
                }
                Assert.Equal(bought.Count, from);
                Assert.Equal(goals.Order(), bag.Slots.Order());
            }
        }

        private static IEnumerable<ItemId> Tree(ItemId item) => PartsOf(item).SelectMany(p => Tree(p).Append(p));

        /// <summary>The largest step that he can pay: the whole item, a part of it that has parts, or the first plain part, for which he saves.</summary>
        [Fact]
        public void Next_is_the_largest_step_he_can_pay()
        {
            // Stormstring, 3,000: Twin String 700 (two Quick Strings, 250 each), Stone Maul 875 (an Iron Spike, 350) and a Quick String.
            var hunter = ItemTable.Builds.Single(b => b.Spec == "Hunter").Items.Skip(1).ToArray(); // without the boots
            var bag = new HeroBag();
            Assert.Equal((Stormstring, 3_000, Stormstring), Next(2_500));
            Assert.Equal((TwinString, 700, Stormstring), Next(2_499));
            Assert.Equal((TwinString, 700, Stormstring), Next(200));
            Assert.Equal((QuickString, 250, Stormstring), Next(199));
            bag.Buy(QuickString, 0, true); // 250 left
            Assert.Equal((QuickString, 250, Stormstring), Next(199));
            Assert.Equal((TwinString, 450, Stormstring), Next(200));
            bag.Buy(TwinString, 200, true); // nothing left
            Assert.Equal((IronSpike, 350, Stormstring), Next(200));
            Assert.Equal((StoneMaul, 875, Stormstring), Next(1_075));
            Assert.Equal((QuickString, 250, Stormstring), Next(500)); // he cannot pay the spike, but the last string
            bag.Buy(StoneMaul, 1_075, true);
            bag.Buy(QuickString, 1_325, true);
            Assert.Equal((Stormstring, 1_175, Stormstring), Next(1_325)); // only the putting together

            // Other boots than recommended: the key does not insist.
            bag = With(Stormstring, IronSoles);
            Assert.Equal((DeadEye, 3_500, DeadEye), Next(Rich));

            // Full of other things: it saves for what still fits, and otherwise it is silent.
            bag = With(Slowheart, Cinderbook, HollowStar, Rustfang, StoneMaul, QuickSoles);
            Assert.Equal((Stormstring, 2_125, Stormstring), Next(bag.SpentGold - 500));
            bag = With(Slowheart, Cinderbook, HollowStar, Rustfang, NettleMail, QuickSoles);
            Assert.Null(ShopAdvice.Next(bag, Rich, hunter));

            (ItemId, int, ItemId) Next(int earned) => ShopAdvice.Next(bag, earned, hunter) is NextPurchase n ? (n.Item, n.Price, n.Goal) : default;
        }

        /// <summary>Until 2:15 only what the first item of either spec is made of, whichever he will choose.</summary>
        [Fact]
        public void Next_before_the_spec()
        {
            var first = new[] { IronSpike, HeartStone, IronSpike, GlowShard, IronSpike, GlowShard };
            for (int i = 0; i < 6; i++)
            {
                var goals = ShopAdvice.BeforeTheSpec(StatTable.Heroes[i]);
                var bag = new HeroBag();
                foreach (var expected in new[] { first[i], Sandals })
                {
                    Assert.Equal(expected, ShopAdvice.Next(bag, Rich, goals)!.Value.Item);
                    bag.Buy(expected, Rich, true);
                }
                Assert.Null(ShopAdvice.Next(bag, Rich, goals));
                foreach (var build in ItemTable.Builds.Where(b => b.Hero == StatTable.Heroes[i]))
                {
                    Assert.Contains(Sandals, Tree(build.Items[0]));
                    Assert.Contains(first[i], Tree(build.Items[1]));
                    Assert.Contains(first[i], Tree(build.Swapped()[1]));
                }
            }
        }

        /// <summary>The table of ITEMS.md, line by line and in order.</summary>
        [Fact]
        public void The_builds()
        {
            Assert.Equal(new[]
            {
                "Jinwoo, Iron Body: Iron Soles, Unfallen Sash, Nettle Mail, Grudgebearer, Hushcloak, Slowheart",
                "Jinwoo, Killing Blow: Clear Soles, Ambusher's Knife, Unfallen Sash, Nightstep Cloak, Giantfeller, Dead Eye",
                "Braum, Warrior: Clear Soles, Unfallen Sash, Grudgebearer, Rustfang, Counterweight, Nettle Mail",
                "Braum, Vanguard: Iron Soles, Nettle Mail, Slowheart, Hushcloak, Oath Banner, Pactstone",
                "Kite, Hunter: Quick Soles, Stormstring, Dead Eye, Red Thread, Giantfeller, Unfallen Sash",
                "Kite, Longbow: Quick Soles, Dead Eye, Giantfeller, Stormstring, Red Thread, Unfallen Sash",
                "Sable, Flood: Clear Soles, Cinderbook, Frostglass, Ash Veil, Hollow Star, Kind Lantern",
                "Sable, Lance: Clear Soles, Ash Veil, Hollow Star, Cinderbook, Frostglass, Unfallen Sash",
                "Vex, Hit and Run: Clear Soles, Nightstep Cloak, Ambusher's Knife, Giantfeller, Rustfang, Dead Eye",
                "Vex, Executioner: Clear Soles, Ambusher's Knife, Nightstep Cloak, Giantfeller, Unfallen Sash, Dead Eye",
                "Mira, Battlemage: Clear Soles, Cinderbook, Ash Veil, Hollow Star, Frostglass, Unfallen Sash",
                "Mira, Healer: Clear Soles, Kind Lantern, Oath Banner, Frostglass, Pactstone, Ash Veil",
            }, ItemTable.Builds.Select(b => $"{b.Hero.Name}, {b.Spec}: {string.Join(", ", b.Items.Select(i => ItemTable.Of(i).Name))}"));
        }

        [Fact]
        public void Every_hero_has_two_builds()
        {
            Assert.Equal(StatTable.Heroes.SelectMany(h => new[] { h, h }), ItemTable.Builds.Select(b => b.Hero));
            Assert.Equal(12, ItemTable.Builds.Select(b => b.Spec).Distinct().Count());
            foreach (var build in ItemTable.Builds)
            {
                Assert.Equal((6, 6), (build.Items.Count, build.Items.Distinct().Count()));
                Assert.Equal(ItemKind.Boots, ItemTable.Of(build.Items[0]).Kind); // R137
                Assert.Equal(ItemKind.Boots, ItemTable.Of(build.Swapped()[0]).Kind);
                Assert.Equal(5, build.Items.Count(i => ItemTable.Of(i).Kind == ItemKind.Full));
                Assert.Equal(build.Items.Order(), build.Swapped().Order());
            }
        }

        [Fact]
        public void The_swap_is_suggested_by_plain_counts()
        {
            EnemyLook plain = new(StatTable.Kite, new ItemId[6]), mage = new(StatTable.Sable, new[] { Cinderbook });
            EnemyLook armored = new(StatTable.Braum, new[] { IronSoles, NettleMail, RingCoat, PlateScrap }), almost = new(StatTable.Braum, new[] { IronSoles, NettleMail, RingCoat });
            EnemyLook thread = new(StatTable.Kite, new[] { None, RedThread }), healer = new(StatTable.Braum, new ItemId[6], specHeals: true);
            Assert.Equal((40, 37), (armored.ArmorFromItems, almost.ArmorFromItems));
            Assert.Equal((true, true, false), (thread.Heals, healer.Heals, plain.Heals));
            Assert.Equal(new[] { false, false, false, true, false, true }, StatTable.Heroes.Select(h => new EnemyLook(h, new ItemId[6]).IsMage));

            Check("Killing Blow", new[] { ClearSoles, AmbushersKnife, Giantfeller, UnfallenSash, NightstepCloak, DeadEye }, (false, new[] { armored, almost, mage }), (true, new[] { armored, plain, armored }));
            Check("Hunter", new[] { QuickSoles, Stormstring, Giantfeller, DeadEye, RedThread, UnfallenSash }, (false, new[] { armored }), (true, new[] { armored, armored }));
            Check("Iron Body", new[] { IronSoles, UnfallenSash, Hushcloak, NettleMail, Grudgebearer, Slowheart }, (false, new[] { armored, thread }), (true, new[] { plain, mage }));
            Check("Vanguard", new[] { IronSoles, Hushcloak, NettleMail, Slowheart, OathBanner, Pactstone }, (false, new[] { mage, thread }), (true, new[] { plain, mage }));
            Check("Warrior", new[] { ClearSoles, UnfallenSash, Rustfang, Grudgebearer, Counterweight, NettleMail }, (false, new[] { armored, mage }), (true, new[] { healer }));
            Check("Longbow", new[] { QuickSoles, DeadEye, UnfallenSash, Giantfeller, Stormstring, RedThread }, (false, new[] { armored, armored, thread, mage }));
            Check("Flood", new[] { ClearSoles, Cinderbook, Frostglass, AshVeil, HollowStar, KindLantern }, (false, new[] { armored, armored, thread, mage }));

            static void Check(string spec, ItemId[] swapped, params (bool Expected, EnemyLook[] Enemies)[] cases)
            {
                var build = ItemTable.Builds.Single(b => b.Spec == spec);
                Assert.Equal(swapped, build.Swapped());
                foreach (var (expected, enemies) in cases) Assert.Equal(expected, ShopAdvice.SuggestsSwap(build, enemies));
            }
        }
    }
}
