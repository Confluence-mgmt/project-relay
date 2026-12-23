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
        [InlineData("Iron Spike", "10 AD")]
        [InlineData("Glow Shard", "18 AP")]
        [InlineData("Heart Stone", "100 health")]
        [InlineData("Plate Scrap", "14 armor")]
        [InlineData("Woven Charm", "14 mr")]
        [InlineData("Sandals", "200 mm/s")]
        [InlineData("Glass Bead", "12 crit%")]
        [InlineData("Sand Glass", "7 haste")]
        [InlineData("Leech Tooth", "6 lifesteal%")]
        [InlineData("Fine Needle", "12 lethality")]
        [InlineData("Quick String", "14 speed%")]
        public void Parts(string name, string stats) => Check(name, ItemKind.Part, 200, ItemRole.None, "", stats);

        [Theory]
        [InlineData("Iron Soles", "400 mm/s, 12 armor")]
        [InlineData("Still Soles", "400 mm/s, 12 mr, 20 tenacity%")]
        [InlineData("Quick Soles", "400 mm/s, 14 speed%")]
        [InlineData("Clear Soles", "400 mm/s, 8 haste")]
        public void Boots(string name, string stats) => Check(name, ItemKind.Boots, 400, ItemRole.None, "Sandals", stats);

        [Theory]
        [InlineData("Grudgebearer", ItemRole.Fighter, "Iron Spike, Heart Stone", "14 AD, 100 health")]
        [InlineData("Counterweight", ItemRole.Fighter, "Iron Spike, Sand Glass", "20 AD, 8 haste")]
        [InlineData("Unfallen Sash", ItemRole.Fighter, "Heart Stone, Iron Spike", "100 health, 14 AD")]
        [InlineData("Nettle Mail", ItemRole.Tank, "Plate Scrap, Heart Stone", "20 armor, 80 health")]
        [InlineData("Hushcloak", ItemRole.Tank, "Woven Charm, Heart Stone", "26 mr, 110 health")]
        [InlineData("Slowheart", ItemRole.Tank, "Heart Stone, Heart Stone", "300 health")]
        [InlineData("Oath Banner", ItemRole.Tank, "Plate Scrap, Woven Charm", "16 armor, 16 mr, 8 haste")]
        [InlineData("Stormstring", ItemRole.Marksman, "Quick String, Iron Spike", "18 speed%, 10 AD")]
        [InlineData("Dead Eye", ItemRole.Marksman, "Glass Bead, Iron Spike", "25 crit%, 12 AD")]
        [InlineData("Red Thread", ItemRole.Marksman, "Leech Tooth, Iron Spike", "10 lifesteal%, 20 AD")]
        [InlineData("Giantfeller", ItemRole.Marksman, "Iron Spike, Fine Needle", "18 AD, 25 armorpen%")]
        [InlineData("Ambusher's Knife", ItemRole.Assassin, "Fine Needle, Iron Spike", "12 lethality, 15 AD")]
        [InlineData("Nightstep Cloak", ItemRole.Assassin, "Iron Spike, Sand Glass", "22 AD, 10 haste")]
        [InlineData("Rustfang", ItemRole.Assassin, "Iron Spike, Heart Stone", "18 AD, 100 health")]
        [InlineData("Cinderbook", ItemRole.Mage, "Glow Shard, Glow Shard", "50 AP")]
        [InlineData("Hollow Star", ItemRole.Mage, "Glow Shard, Glow Shard", "34 AP, 30 magicpen%")]
        [InlineData("Frostglass", ItemRole.Mage, "Glow Shard, Heart Stone", "34 AP, 100 health")]
        [InlineData("Ash Veil", ItemRole.Mage, "Glow Shard, Sand Glass", "38 AP, 10 haste")]
        [InlineData("Kind Lantern", ItemRole.Support, "Glow Shard, Sand Glass", "34 AP, 8 haste, 20 healpower%")]
        [InlineData("Pactstone", ItemRole.Support, "Heart Stone, Plate Scrap", "100 health, 12 armor, 8 haste")]
        public void Full_items(string name, ItemRole role, string parts, string stats) => Check(name, ItemKind.Full, 800, role, parts, stats);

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
        public void Twenty_items_four_boots_eleven_parts()
        {
            Assert.Equal((11, 4, 20), (Count(ItemKind.Part), Count(ItemKind.Boots), Count(ItemKind.Full)));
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
            foreach (int id in new[] { int.MinValue, -1, 0, 12, 20, 25, 51, int.MaxValue })
            {
                Assert.False(ItemTable.Exists((ItemId)id));
                Assert.Throws<ArgumentOutOfRangeException>(() => ItemTable.Of((ItemId)id));
            }
        }

        /// <summary>A few points less are possible, but whoever bought a part for its stat still has that stat.</summary>
        [Fact]
        public void An_item_has_every_stat_of_its_parts()
        {
            foreach (var item in ItemTable.All)
                foreach (var part in item.Parts)
                    foreach (var bonus in ItemTable.Of(part).Stats.Bonuses)
                    {
                        // The one exception of ITEMS.md: the flat penetration of the needle becomes a share.
                        var stat = item.Id == ItemId.Giantfeller && bonus.Stat == Lethality ? ArmorPenetration : bonus.Stat;
                        Assert.True(item.Of(stat) > 0, $"{item.Name} has no {stat}");
                    }
        }

        [Fact]
        public void The_items_that_heal()
        {
            Assert.Equal(new[] { ItemId.Slowheart, ItemId.RedThread, ItemId.KindLantern }, ItemTable.All.Where(i => i.Heals).Select(i => i.Id));
        }
    }
}
