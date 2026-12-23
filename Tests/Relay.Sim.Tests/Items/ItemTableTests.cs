using Relay.Sim;
using static Relay.Sim.StatKind;

namespace Relay.Sim.Tests.Items
{
    /// <summary>ITEMS.md written down a second time, so that a slip in the table shows. When T-095 moves a number, both change.</summary>
    public class ItemTableTests
    {
        private static readonly Dictionary<string, StatKind> Words = new()
        {
            ["AD"] = AttackDamage, ["AP"] = AbilityPower, ["health"] = Health, ["armor"] = Armor, ["mr"] = MagicResist, ["haste"] = Haste, ["lethality"] = Lethality,
            ["crit%"] = CritChance, ["lifesteal%"] = Lifesteal, ["speed%"] = AttackSpeed, ["armorpen%"] = ArmorPenetration, ["magicpen%"] = MagicPenetration,
            ["tenacity%"] = Tenacity, ["healpower%"] = HealPower, ["mm/s"] = MoveSpeed,
        };

        [Theory]
        [InlineData("Iron Spike", 350, "3 AD")]
        [InlineData("Glow Shard", 400, "6 AP")]
        [InlineData("Heart Stone", 400, "25 health")]
        [InlineData("Plate Scrap", 300, "3 armor")]
        [InlineData("Woven Charm", 400, "4 mr")]
        [InlineData("Sandals", 300, "200 mm/s")]
        [InlineData("Glass Bead", 600, "10 crit%")]
        [InlineData("Sand Glass", 250, "2 haste")]
        [InlineData("Quick String", 250, "4 speed%")]
        public void Parts(string name, int price, string stats) => Check(name, ItemKind.Part, price, ItemRole.None, "", stats);

        [Theory]
        [InlineData("Leech Tooth", 900, "Iron Spike", "4 lifesteal%, 5 AD")]
        [InlineData("Fine Needle", 1_000, "Iron Spike, Iron Spike", "5 lethality, 7 AD")]
        [InlineData("Stone Maul", 875, "Iron Spike", "8 AD")]
        [InlineData("Great Heart", 900, "Heart Stone", "55 health")]
        [InlineData("Ring Coat", 800, "Plate Scrap", "8 armor")]
        [InlineData("Warded Cloak", 850, "Woven Charm", "10 mr")]
        [InlineData("Sworn Hammer", 1_050, "Iron Spike, Iron Spike, Sand Glass", "7 AD, 3 haste")]
        [InlineData("Red Axe", 1_100, "Iron Spike, Heart Stone", "6 AD, 35 health")]
        [InlineData("Tall Candle", 850, "Glow Shard", "13 AP")]
        [InlineData("Ash Page", 850, "Glow Shard, Sand Glass", "9 AP, 3 haste")]
        [InlineData("Twin String", 700, "Quick String, Quick String", "12 speed%")]
        public void Made_of_parts_and_a_part(string name, int price, string parts, string stats) => Check(name, ItemKind.Middle, price, ItemRole.None, parts, stats);

        [Theory]
        [InlineData("Iron Soles", 1_200, "Sandals, Plate Scrap", "400 mm/s, 12 armor")]
        [InlineData("Still Soles", 1_250, "Sandals, Woven Charm", "400 mm/s, 12 mr, 20 tenacity%")]
        [InlineData("Quick Soles", 1_100, "Sandals, Quick String, Quick String", "400 mm/s, 14 speed%")]
        [InlineData("Clear Soles", 900, "Sandals, Sand Glass", "400 mm/s, 8 haste")]
        public void Boots(string name, int price, string parts, string stats) => Check(name, ItemKind.Boots, price, ItemRole.None, parts, stats);

        [Theory]
        [InlineData("Grudgebearer", 3_000, ItemRole.Fighter, "Red Axe, Iron Spike, Iron Spike, Heart Stone", "14 AD, 100 health")]
        [InlineData("Counterweight", 3_100, ItemRole.Fighter, "Sworn Hammer, Stone Maul, Iron Spike", "21 AD, 8 haste")]
        [InlineData("Unfallen Sash", 3_200, ItemRole.Fighter, "Red Axe, Stone Maul, Heart Stone", "110 health, 15 AD")]
        [InlineData("Nettle Mail", 2_450, ItemRole.Tank, "Ring Coat, Plate Scrap, Heart Stone, Heart Stone", "17 armor, 65 health")]
        [InlineData("Hushcloak", 2_900, ItemRole.Tank, "Warded Cloak, Warded Cloak, Heart Stone", "25 mr, 105 health")]
        [InlineData("Slowheart", 3_100, ItemRole.Tank, "Great Heart, Great Heart, Heart Stone", "310 health")]
        [InlineData("Oath Banner", 2_200, ItemRole.Tank, "Ring Coat, Woven Charm, Sand Glass", "12 armor, 12 mr, 6 haste")]
        [InlineData("Stormstring", 3_000, ItemRole.Marksman, "Twin String, Stone Maul, Quick String", "18 speed%, 10 AD")]
        [InlineData("Dead Eye", 3_500, ItemRole.Marksman, "Stone Maul, Stone Maul, Glass Bead", "25 crit%, 16 AD")]
        [InlineData("Red Thread", 3_400, ItemRole.Marksman, "Leech Tooth, Stone Maul, Stone Maul", "10 lifesteal%, 21 AD")]
        [InlineData("Giantfeller", 3_300, ItemRole.Marksman, "Fine Needle, Stone Maul, Iron Spike", "20 AD, 25 armorpen%")]
        [InlineData("Ambusher's Knife", 2_800, ItemRole.Assassin, "Fine Needle, Iron Spike, Iron Spike", "11 lethality, 14 AD")]
        [InlineData("Nightstep Cloak", 3_000, ItemRole.Assassin, "Sworn Hammer, Stone Maul, Iron Spike", "22 AD, 10 haste")]
        [InlineData("Rustfang", 2_800, ItemRole.Assassin, "Red Axe, Stone Maul, Heart Stone", "17 AD, 95 health")]
        [InlineData("Cinderbook", 3_000, ItemRole.Mage, "Tall Candle, Tall Candle, Glow Shard", "50 AP")]
        [InlineData("Hollow Star", 3_000, ItemRole.Mage, "Tall Candle, Glow Shard, Glow Shard", "34 AP, 30 magicpen%")]
        [InlineData("Frostglass", 2_600, ItemRole.Mage, "Tall Candle, Glow Shard, Heart Stone", "30 AP, 85 health")]
        [InlineData("Ash Veil", 2_850, ItemRole.Mage, "Ash Page, Tall Candle, Glow Shard", "36 AP, 10 haste")]
        [InlineData("Kind Lantern", 2_200, ItemRole.Support, "Ash Page, Glow Shard, Sand Glass", "25 AP, 6 haste, 20 healpower%")]
        [InlineData("Pactstone", 2_300, ItemRole.Support, "Great Heart, Plate Scrap, Sand Glass", "75 health, 9 armor, 6 haste")]
        public void Full_items(string name, int price, ItemRole role, string parts, string stats) => Check(name, ItemKind.Full, price, role, parts, stats);

        private static void Check(string name, ItemKind kind, int price, ItemRole role, string parts, string stats)
        {
            var item = Assert.Single(ItemTable.All, i => i.Name == name);
            Assert.Same(item, ItemTable.Of(item.Id));
            Assert.Equal((kind, price, role), (item.Kind, item.Price, item.Role));
            Assert.Equal(parts, string.Join(", ", item.Parts.Select(p => ItemTable.Of(p).Name)));

            // On the sheet of a hero without any of it, each stat moves by just that much, and no other one moves.
            var expected = new int[StatTable.StatCount];
            foreach (var line in stats.Split(", "))
            {
                var (amount, word) = (int.Parse(line.Split(' ')[0]), line.Split(' ')[1]);
                expected[(int)Words[word]] = word.EndsWith('%') ? 100 * amount : amount;
            }
            var bag = new HeroBag();
            Assert.Equal(ShopRefusal.None, bag.Buy(item.Id, 10_000, isOpen: true));
            var sources = new List<StatStack>();
            bag.AddStats(sources);
            StatSheet plain = new(StatTable.Jinwoo, 1, Array.Empty<StatStack>()), sheet = new(StatTable.Jinwoo, 1, sources);
            Assert.Equal(expected, Enumerable.Range(0, StatTable.StatCount).Select(i => sheet[(StatKind)i] - plain[(StatKind)i]));
            Assert.Equal(expected, Enumerable.Range(0, StatTable.StatCount).Select(i => sheet.FromItems((StatKind)i)));
        }

        [Fact]
        public void Twenty_items_four_boots_twenty_parts()
        {
            Assert.Equal((9, 11, 4, 20), (Count(ItemKind.Part), Count(ItemKind.Middle), Count(ItemKind.Boots), Count(ItemKind.Full)));
            Assert.Equal(new[] { 3, 4, 4, 3, 4, 2 }, Enumerable.Range(1, 6).Select(role => ItemTable.All.Count(i => i.Role == (ItemRole)role)));
            Assert.Equal(ItemTable.All.Count, ItemTable.All.Select(i => i.Name).Distinct().Count());
            Assert.Equal(Enum.GetValues<ItemId>().Where(id => id != ItemId.None), ItemTable.All.Select(i => i.Id));

            // Each passive is on one item, and only Hollow Star has none.
            var passives = ItemTable.All.Where(i => i.Kind == ItemKind.Full).Select(i => i.Passive).ToArray();
            Assert.Equal(Enum.GetValues<ItemPassive>(), passives.Order());
            Assert.Equal(ItemPassive.None, ItemTable.Of(ItemId.HollowStar).Passive);
            Assert.All(ItemTable.All.Where(i => i.Kind != ItemKind.Full), i => Assert.Equal(ItemPassive.None, i.Passive));

            static int Count(ItemKind kind) => ItemTable.All.Count(i => i.Kind == kind);
        }

        [Fact]
        public void Nothing_else_is_an_item()
        {
            foreach (int id in new[] { int.MinValue, -1, 0, 25, 30, 51, int.MaxValue })
            {
                Assert.False(ItemTable.Exists((ItemId)id));
                Assert.Throws<ArgumentOutOfRangeException>(() => ItemTable.Of((ItemId)id));
            }
        }

        /// <summary>
        /// Whoever finishes an item never loses a point of what its parts gave him, and always pays something for it. The parts of parts too, and nothing is
        /// made of itself.
        /// </summary>
        [Fact]
        public void An_item_is_more_than_its_parts()
        {
            foreach (var item in ItemTable.All)
            {
                Assert.InRange(item.Parts.Count, item.Kind == ItemKind.Part ? 0 : 1, 4);
                Assert.True(item.CombinePrice > 0, $"{item.Name} costs {item.CombinePrice} to put together");
                Assert.Equal(item.Price, item.CombinePrice + item.Parts.Sum(p => ItemTable.Of(p).Price));
                Assert.All(item.Parts, p => Assert.True(ItemTable.Of(p).Kind is ItemKind.Part or ItemKind.Middle && ItemTable.Of(p).Price < item.Price));
                for (var stat = (StatKind)0; (int)stat < StatTable.StatCount; stat++)
                {
                    // The one exception of ITEMS.md: the flat penetration of the needle becomes a share.
                    if (item.Id == ItemId.Giantfeller && stat == Lethality) continue;
                    int ofParts = item.Parts.Sum(p => ItemTable.Of(p).Of(stat));
                    Assert.True(item.Of(stat) >= ofParts, $"{item.Name}: {item.Of(stat)} {stat}, its parts {ofParts}");
                }
            }
        }

        [Fact]
        public void The_items_that_heal()
        {
            Assert.Equal(new[] { ItemId.Slowheart, ItemId.RedThread, ItemId.KindLantern }, ItemTable.All.Where(i => i.Heals).Select(i => i.Id));
        }
    }
}
