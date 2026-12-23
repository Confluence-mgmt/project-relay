using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using Relay.Game.TestKit;
using Relay.Protocol;
using Relay.Sim;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityStandIns;

namespace Relay.Game.Tests
{
    /// <summary>T-113, only in the cloud: the shop on screen on made-up gold.</summary>
    public class ShopWindowTests
    {
        private ShopStage stage;

        private static Keyboard Keys => Keyboard.current;
        private MadeUpShop Shop => stage.Shop;
        private ShopWindow Window => stage.Window;
        private ShopPlaces Places => ShopPlaces.For(stage.View);

        [SetUp]
        public void OpenStage()
        {
            var camera = new GameObject("Main Camera").AddComponent<Camera>();
            stage = new GameObject("Shop").AddComponent<ShopStage>();
            stage.View = camera;
            Mouse.current.position.Value = default;
            Engine.Frame();
        }

        [TearDown]
        public void CloseStage()
        {
            Keys.tabKey.isPressed = false;
            stage?.Window.Forget();
            if (stage != null) Engine.Frame(); // it stops listening
            Engine.Clear();
            Mouse.current.position.Value = default;
            Screen.SetResolution(1920, 1080, FullScreenMode.Windowed);
        }

        private static string[] Words() => Engine.Writing.Where(w => w.Text != null).Select(w => w.Text).ToArray();

        private static void Press(UnityEngine.InputSystem.Controls.KeyControl key)
        {
            key.wasPressedThisFrame = true;
            Engine.Frame();
        }

        /// <summary>Puts the mouse on the middle of a place of the window. The mouse counts from the bottom.</summary>
        private void PointAt(Rect place)
        {
            float unit = Places.UnitOf(stage.View);
            Rect window = Places.Of(stage.View);
            Mouse.current.position.Value = new Vector2(window.x + place.center.x * unit, Screen.height - window.y - place.center.y * unit);
        }

        private void Click(Rect place, bool isRight = false)
        {
            PointAt(place);
            (isRight ? Mouse.current.rightButton : Mouse.current.leftButton).wasPressedThisFrame = true;
            Engine.Frame();
        }

        private static void Wait(float seconds)
        {
            for (double end = Engine.Seconds + seconds; Engine.Seconds < end;) Engine.Frame();
        }

        /// <summary>The writing inside a place of the window, from top to bottom and left to right.</summary>
        private string[] In(Rect place)
        {
            float unit = Places.UnitOf(stage.View);
            Rect window = Places.Of(stage.View), where = new Rect(window.x + place.x * unit - 1f, window.y + place.y * unit - 1f, place.width * unit + 2f, place.height * unit + 2f);
            return Engine.Writing.Where(w => w.Text != null && w.Text.Length > 0 && where.Contains(w.Place.center)).OrderBy(w => Mathf.RoundToInt(w.Place.y)).ThenBy(w => w.Place.x).Select(w => w.Text).ToArray();
        }

        private float LightOf(ItemId item) => Engine.Writing.First(w => w.Text == ItemTable.Of(item).Name && w.Place.width < 140f && Inside(w.Place, Places.Item(item))).Color.a;

        private bool Inside(Rect what, Rect place)
        {
            float unit = Places.UnitOf(stage.View);
            Rect window = Places.Of(stage.View);
            return what.center.x > window.x + place.x * unit && what.center.x < window.x + place.xMax * unit && what.center.y > window.y + place.y * unit && what.center.y < window.y + place.yMax * unit;
        }

        private static bool Overlap(Rect a, Rect b) => a.x < b.xMax && b.x < a.xMax && a.y < b.yMax && b.y < a.yMax;

        private ItemId[] Bright() => ItemTable.All.Where(i => LightOf(i.Id) > 0.9f).Select(i => i.Id).ToArray();

        // ---- 1 -----------------------------------------------------------------------------------------------------------------------------

        [Test]
        public void Shows()
        {
            Assert.IsEmpty(Engine.Writing);
            Press(Keys.pKey);
            // All of them on one page: by role, the boots and the parts.
            foreach (ItemDef item in ItemTable.All) CollectionAssert.Contains(In(Places.Item(item.Id)), item.Name);
            foreach (ItemDef item in ItemTable.All.Where(i => i.Kind == ItemKind.Full))
            {
                Rect role = Places.Role((int)item.Role - 1);
                CollectionAssert.Contains(In(role), $"{item.Role}");
                Assert.AreEqual(role.x, Places.Item(item.Id).x);
            }
            // And none on another one.
            foreach (ItemDef a in ItemTable.All)
                foreach (ItemDef b in ItemTable.All.Where(b => b.Id > a.Id)) Assert.IsFalse(Overlap(Places.Item(a.Id), Places.Item(b.Id)), $"{a.Name} and {b.Name}");

            // By stat: the others go dark, and nothing moves.
            Click(Places.Chip(Array.IndexOf(ShopText.Chips, StatKind.Armor)));
            CollectionAssert.AreEquivalent(new[] { ItemId.PlateScrap, ItemId.RingCoat, ItemId.IronSoles, ItemId.NettleMail, ItemId.OathBanner, ItemId.Pactstone }, Bright());
            Click(Places.Chip(Array.IndexOf(ShopText.Chips, StatKind.Armor)));
            Assert.AreEqual(ItemTable.All.Count, Bright().Length);

            // The recommended build, the next step marked, with the part that comes first.
            for (int i = 0; i < 6; i++) CollectionAssert.Contains(In(Places.Goal(i)), ItemTable.Of(Shop.Goals[i]).Name);
            CollectionAssert.Contains(In(Places.Goal(0)), "next: Iron Spike", string.Join(" | ", In(Places.Goal(0))));
            Assert.AreEqual(1, Words().Count(w => w.StartsWith("next")));
            CollectionAssert.AreEquivalent(new[] { "V", "Iron Spike", $"{Price(ItemId.IronSpike)} gold" }, In(Places.Next));

            // An item: what it gives, what it does, what it is made of, what it costs, and what it changes on him.
            Shop.Earned = 20_000;
            Shop.Buy(ItemId.PlateScrap);
            ItemDef mail = ItemTable.Of(ItemId.NettleMail);
            int moreArmor = mail.Of(StatKind.Armor), moreHealth = mail.Of(StatKind.Health);
            string left = $"{mail.Price - Price(ItemId.PlateScrap)}";
            PointAt(Places.Item(ItemId.NettleMail));
            Engine.Frame();
            string[] details = In(Places.Details);
            CollectionAssert.IsSubsetOf(new[] { "Nettle Mail", $"Tank  ·  {mail.Price} gold", $"{moreArmor} armor", $"{moreHealth} health", "Made of" }, details);
            StringAssert.Contains("heals 40% less for 3 s. Good when they live from basics or lifesteal", string.Join(" ", details));
            CollectionAssert.AreEqual(new[] { $"Buy for {left}" }, In(Places.Buy));
            string[] sheet = In(Places.Sheet);
            CollectionAssert.Contains(sheet, "You with Nettle Mail");
            int health = AtLevel(1, StatKind.Health), armor = AtLevel(1, StatKind.Armor);
            CollectionAssert.Contains(sheet, $"{health} → {health + moreHealth}");
            CollectionAssert.Contains(sheet, $"{armor + ItemTable.Of(ItemId.PlateScrap).Stats.Bonuses[0].Amount} → {armor + moreArmor}", "without that of the part that goes into it");
            CollectionAssert.Contains(sheet, $"{AtLevel(1, StatKind.AttackDamage)}", "his attack damage stays");
            Assert.AreEqual(2, sheet.Count(w => w.Contains("→")));

            // Everywhere it costs only what is missing.
            CollectionAssert.Contains(In(Places.Item(ItemId.NettleMail)), left);
            CollectionAssert.Contains(In(Places.Goal(2)), left);
            // His level and his spec count too.
            (Shop.Level, Shop.Stack) = (3, new StatSource(isItem: false, new StatBonus(StatKind.AttackDamage, 5)));
            Shop.Version++;
            Engine.Frame();
            sheet = In(Places.Sheet);
            health = AtLevel(3, StatKind.Health);
            CollectionAssert.Contains(sheet, $"{health} → {health + moreHealth}");
            CollectionAssert.Contains(sheet, $"{AtLevel(3, StatKind.AttackDamage) + 5}");

            // From a piece to the item it goes into, and back.
            Assert.AreEqual(ShopSpot.Item, Window.Spot);
            Click(Places.Item(ItemId.SandGlass));
            CollectionAssert.Contains(In(Places.Details), "Goes into");
            PointAt(new Rect(0f, 0f, 10f, 10f));
            Engine.Frame();
            int into = ItemTable.All.Count(i => i.Parts.Contains(ItemId.SandGlass));
            Click(Places.Piece(0, into));
            CollectionAssert.Contains(In(Places.Details), ItemTable.All.First(i => i.Parts.Contains(ItemId.SandGlass)).Name);
            // An item of parts of parts: what he has of them changes the price and his numbers, at any depth.
            Click(Places.Item(ItemId.Hushcloak));
            Shop.Buy(ItemId.WovenCharm);
            PointAt(new Rect(0f, 0f, 10f, 10f));
            Engine.Frame();
            CollectionAssert.AreEqual(new[] { $"Buy for {Price(ItemId.Hushcloak) - Price(ItemId.WovenCharm)}" }, In(Places.Buy));
            int resist = AtLevel(3, StatKind.MagicResist);
            CollectionAssert.Contains(In(Places.Sheet), $"{resist + ItemTable.Of(ItemId.WovenCharm).Of(StatKind.MagicResist)} → {resist + ItemTable.Of(ItemId.Hushcloak).Of(StatKind.MagicResist)}");
        }

        /// <summary>Attacks a second as the match does them: never more than the cap.</summary>
        [Test]
        public void Attacks_a_second()
        {
            Assert.AreEqual("1.00", Speed(StatTable.Jinwoo, 1, 0));
            Assert.AreEqual("0.91", Speed(StatTable.Braum, 1, 0));
            Assert.AreEqual("1.15", Speed(StatTable.Kite, 1, 0));
            Assert.AreEqual("1.05", Speed(StatTable.Mira, 1, 0), "28.5 ticks");
            Assert.AreEqual("1.50", Speed(StatTable.Jinwoo, 1, 5_000));
            Assert.AreEqual("2.50", Speed(StatTable.Kite, 10, 20_000), "no faster than this");

            string Speed(HeroStats hero, int level, int more) =>
                ShopText.ValueOf(StatKind.AttackSpeed, new StatSheet(hero, level, new[] { new StatStack(new StatSource(isItem: true, new StatBonus(StatKind.AttackSpeed, more))) }));
        }

        private static int Price(ItemId item) => ItemTable.Of(item).Price;

        private static int AtLevel(int level, StatKind stat) => StatTable.Jinwoo.Of(stat).HundredthsAt(level) / 100;

        /// <summary>By name, by stat, by what players of other games call it, and by what it does. Every word has to fit.</summary>
        [TestCase("dead", ItemId.DeadEye)]
        [TestCase("ir", ItemId.IronSpike, ItemId.IronSoles)]
        [TestCase("ad haste", ItemId.SwornHammer, ItemId.Counterweight, ItemId.NightstepCloak)]
        [TestCase("boots mr", ItemId.StillSoles)]
        [TestCase("heal cut", ItemId.NettleMail, ItemId.Rustfang, ItemId.AshVeil)]
        [TestCase("heal", ItemId.NettleMail, ItemId.Slowheart, ItemId.RedThread, ItemId.Rustfang, ItemId.AshVeil, ItemId.KindLantern)]
        [TestCase("SUPPORT  armor", ItemId.Pactstone)]
        [TestCase("nothing like it")]
        public void Finds(string search, params ItemId[] found)
        {
            Press(Keys.pKey);
            Click(Places.Search);
            Assert.IsTrue(Window.IsTyping);
            Engine.Frame();
            Keys.Type(search);
            Engine.Frame();
            CollectionAssert.AreEquivalent(found, Bright());
            Press(Keys.enterKey);
            Assert.AreEqual(found.FirstOrDefault(), Window.Picked);
            Assert.IsEmpty(Shop.Asked, "that only picks it");
            Shop.Earned = 20_000;
            Press(Keys.enterKey);
            Assert.AreEqual(1, Shop.Asked.Count);
        }

        [Test]
        public void Letters_of_a_search_are_no_orders()
        {
            Press(Keys.pKey);
            Click(Places.Search);
            Engine.Frame();
            Keys.qKey.wasPressedThisFrame = Keys.pKey.wasPressedThisFrame = Keys.vKey.wasPressedThisFrame = Keys.bKey.wasPressedThisFrame = true;
            Keys.Type("pvqb");
            Engine.Frame();
            Assert.IsTrue(Window.IsShown);
            Assert.AreEqual("pvqb", Window.Search);
            Assert.IsEmpty(Shop.Asked);
            Assert.IsFalse(stage.Fight.Q || stage.Fight.Recall);
            Press(Keys.backspaceKey);
            Assert.AreEqual("pvq", Window.Search);
            // Escape goes back step by step, and then nobody listens any more.
            Press(Keys.escapeKey);
            Assert.AreEqual((true, "", false), (Window.IsShown, Window.Search, Window.IsTyping));
            Engine.Frame();
            Assert.IsFalse(Keys.IsHeard);
            Press(Keys.qKey);
            Assert.IsTrue(stage.Fight.Q);
            Press(Keys.escapeKey);
            Assert.IsFalse(Window.IsShown);
        }

        /// <summary>The numbers in the words are those of the rules, also the two that the rules keep to themselves.</summary>
        [Test]
        public void Words_say_what_the_rules_do()
        {
            StatSource Hidden(string name) => (StatSource)typeof(ItemTable).GetField(name, BindingFlags.NonPublic | BindingFlags.Static).GetValue(null);
            Assert.AreEqual(ShopText.GrudgeDamage, Hidden("Grudge").Bonuses.Single().Amount);
            Assert.AreEqual(ShopText.StormBp, Hidden("Storm").Bonuses.Single().Amount);
            foreach (ItemPassive passive in Enum.GetValues(typeof(ItemPassive))) Assert.AreEqual(passive == ItemPassive.None, ShopText.Of(passive).Length == 0, $"{passive}");
            StringAssert.Contains("230% damage instead of 200%", ShopText.Of(ItemPassive.DeadEye));
            StringAssert.Contains("cut their healing by 40% for 3 s", ShopText.Of(ItemPassive.Rust));
            foreach (ItemDef item in ItemTable.All) Assert.AreEqual(item.Kind == ItemKind.Part || item.Kind == ItemKind.Middle, ShopText.WhenToBuy(item.Id).Length == 0, item.Name);
            foreach (StatKind stat in ShopText.Stats) Assert.Less(Enumerable.Range(0, StatSign.Side * StatSign.Side).Min(i => StatSign.Distance(stat, i % StatSign.Side / 32f - 1f, i / StatSign.Side / 32f - 1f)), -0.05f, $"{stat} has no sign");
        }

        // ---- 2 -----------------------------------------------------------------------------------------------------------------------------

        [Test]
        public void Asks()
        {
            // The one key, without the window.
            Press(Keys.vKey);
            CollectionAssert.AreEqual(new[] { "buy IronSpike" }, Shop.Asked);
            Engine.Frame();
            CollectionAssert.Contains(Words(), "Iron Spike is yours");
            Press(Keys.vKey);
            Assert.AreEqual(1, Shop.Asked.Count);
            CollectionAssert.Contains(Words(), $"Heart Stone: {Price(ItemId.HeartStone) - Shop.Gold} more gold");
            Wait(2f);
            Assert.IsEmpty(Engine.Writing);

            // Double click, right click, the button and Enter.
            Shop.Earned = 20_000;
            Press(Keys.pKey);
            Click(Places.Item(ItemId.HeartStone));
            Assert.AreEqual(1, Shop.Asked.Count, "a single click only looks");
            Click(Places.Item(ItemId.HeartStone));
            Assert.AreEqual("buy HeartStone", Shop.Asked.Last());
            Click(Places.Item(ItemId.HeartStone));
            Wait(0.5f);
            Click(Places.Item(ItemId.HeartStone));
            Assert.AreEqual(2, Shop.Asked.Count, "two slow ones are not a double click");
            Click(Places.Item(ItemId.Grudgebearer), isRight: true);
            Assert.AreEqual("buy Grudgebearer", Shop.Asked.Last());
            Click(Places.Item(ItemId.NettleMail));
            // On the way to the button the mouse goes over others. The picked one stays.
            PointAt(Places.Item(ItemId.Frostglass));
            Engine.Frame();
            Click(Places.Buy);
            Assert.AreEqual("buy NettleMail", Shop.Asked.Last());
            Click(Places.Item(ItemId.IronSoles));
            Press(Keys.enterKey);
            Assert.AreEqual("buy IronSoles", Shop.Asked.Last());
            CollectionAssert.AreEqual(new[] { ItemId.IronSoles, ItemId.Grudgebearer, ItemId.NettleMail, ItemId.None, ItemId.None, ItemId.None }, Shop.Slots);

            // Sell: right click, the button, the key. Take back: click and key.
            int gold = Shop.Gold;
            Click(Places.Slot(1), isRight: true);
            Assert.AreEqual(("sell 1", gold + HeroBag.SalePrice(ItemId.Grudgebearer)), (Shop.Asked.Last(), Shop.Gold));
            Click(Places.Undo);
            Assert.AreEqual(("undo", gold), (Shop.Asked.Last(), Shop.Gold));
            Click(Places.Slot(2));
            PointAt(Places.Buy);
            Engine.Frame();
            CollectionAssert.AreEqual(new[] { $"Sell for {HeroBag.SalePrice(ItemId.NettleMail)}" }, In(Places.Buy));
            CollectionAssert.Contains(In(Places.Sheet), "You without Nettle Mail");
            Click(Places.Buy);
            Assert.AreEqual("sell 2", Shop.Asked.Last());
            Press(Keys.zKey);
            Assert.AreEqual("undo", Shop.Asked.Last());
            PointAt(Places.Slot(0));
            Engine.Frame();
            Press(Keys.xKey);
            Assert.AreEqual("sell 0", Shop.Asked.Last());
            int asked = Shop.Asked.Count;
            Click(Places.Slot(4), isRight: true);
            Assert.AreEqual(asked, Shop.Asked.Count, "nothing in there");
        }

        /// <summary>Why it cannot be bought stands on the button, and is said when he tries. Then nothing is asked for.</summary>
        [Test]
        public void Says_why_not()
        {
            Press(Keys.pKey);
            Refuse(ItemId.DeadEye, $"{Price(ItemId.DeadEye) - Shop.Gold} more gold");
            Assert.AreEqual(Look.Ash, Engine.Writing.First(w => w.Text == $"{Price(Shop.Goals[0])}" && Inside(w.Place, Places.Goal(0))).Color, "nor in the list");
            Shop.Earned = 50_000;
            foreach (ItemId item in new[] { ItemId.IronSoles, ItemId.DeadEye }) Shop.Buy(item);
            Refuse(ItemId.DeadEye, "You have it");
            Refuse(ItemId.QuickSoles, "Sell your boots first");
            foreach (ItemId item in new[] { ItemId.RedThread, ItemId.Slowheart, ItemId.Cinderbook, ItemId.Hushcloak }) Shop.Buy(item);
            Refuse(ItemId.Rustfang, "No free slot. Sell something");
            Shop.IsOpen = false;
            Engine.Frame();
            Press(Keys.pKey);
            Refuse(ItemId.Rustfang, "Only at home. B takes you there");
            CollectionAssert.Contains(In(Places.Where), "Only looking");
            // Also from far away he sees what he has the gold for.
            Shop.Earned = Shop.Bag.SpentGold - ItemTable.StartGold + 100;
            PointAt(new Rect(0f, 0f, 4f, 4f));
            Engine.Frame();
            Assert.AreEqual(Look.Ash, PriceColor());
            Shop.Earned = 50_000;
            Engine.Frame();
            Assert.AreEqual(Look.Brass, PriceColor());
            int asked = Shop.Asked.Count;
            Press(Keys.zKey);
            Click(Places.Slot(1), isRight: true);
            Press(Keys.vKey);
            Assert.AreEqual(asked, Shop.Asked.Count);

            Color PriceColor() => Engine.Writing.Single(w => w.Text == $"{Price(ItemId.Rustfang)}" && Inside(w.Place, Places.Item(ItemId.Rustfang))).Color;

            void Refuse(ItemId item, string why)
            {
                int before = Shop.Asked.Count;
                Click(Places.Item(item), isRight: true);
                Assert.AreEqual(before, Shop.Asked.Count);
                CollectionAssert.AreEqual(new[] { why }, In(Places.Buy));
                CollectionAssert.Contains(Words(), $"{ItemTable.Of(item).Name}: {why}");
            }
        }

        /// <summary>Another order is only suggested. He takes it with a click, and it never happens alone.</summary>
        [Test]
        public void A_swap_is_only_suggested()
        {
            Press(Keys.pKey);
            Click(Places.Swap);
            Assert.IsEmpty(Shop.Asked);
            Shop.IsSwapSuggested = true;
            Shop.Version++;
            PointAt(new Rect(0f, 0f, 4f, 4f));
            Engine.Frame();
            CollectionAssert.AreEqual(new[] { "They have a mage", "Hushcloak earlier?" }, In(Places.Swap));
            CollectionAssert.Contains(In(Places.Goal(4)), "Hushcloak");
            Click(Places.Swap);
            CollectionAssert.AreEqual(new[] { "swap" }, Shop.Asked);
            CollectionAssert.Contains(In(Places.Goal(2)), "Hushcloak");
            Assert.IsEmpty(In(Places.Swap));
        }

        // ---- 3 -----------------------------------------------------------------------------------------------------------------------------

        [Test]
        public void Never_in_the_way()
        {
            // Anywhere to look.
            Shop.IsOpen = false;
            Engine.Frame();
            Press(Keys.pKey);
            Assert.IsTrue(Window.IsShown);
            // He comes home, then he walks away.
            Shop.IsOpen = true;
            Engine.Frame();
            Assert.IsTrue(Window.IsShown);
            Shop.IsOpen = false;
            Engine.Frame();
            Assert.IsFalse(Window.IsShown);
            Assert.IsEmpty(Engine.Writing);

            // Hurt, wherever he is. And it opens again when he wants it.
            foreach (bool isHome in new[] { true, false })
            {
                Shop.IsOpen = isHome;
                Engine.Frame();
                Press(Keys.pKey);
                Assert.IsTrue(Window.IsShown);
                Shop.LastHurtTick += 7;
                Engine.Frame();
                Assert.IsFalse(Window.IsShown);
                Press(Keys.pKey);
                Assert.IsTrue(Window.IsShown);
                Press(Keys.pKey);
                Assert.IsFalse(Window.IsShown);
            }

            // While he walks he is seen through it, from the first step on. What is written stays as it is.
            Shop.IsOpen = false;
            Engine.Frame();
            Press(Keys.pKey);
            Assert.AreEqual(1f, Ground());
            Shop.IsWalking = true;
            Engine.Frame();
            Assert.Less(Ground(), 1f);
            Wait(0.3f);
            Assert.AreEqual(0.35f, Ground(), 0.001f);
            Assert.AreEqual(1f, LightOf(ItemId.DeadEye));
            // Together with a plate on it still half of what is behind.
            Assert.Less(1f - (1f - 0.35f) * (1f - 0.30f), 0.56f);
            Press(Keys.pKey);
            Press(Keys.pKey);
            Assert.AreEqual(0.35f, Ground(), 0.001f, "opened on the way");
            Shop.IsWalking = false;
            Wait(0.3f);
            Assert.AreEqual(1f, Ground());
            Press(Keys.pKey);

            float Ground() => Engine.Writing[0].Color.a;

            // A right click beside it still sends him somewhere, one on it does not. Skills go on.
            Press(Keys.pKey);
            Mouse.current.position.Value = new Vector2(60f, 60f);
            Mouse.current.rightButton.wasPressedThisFrame = true;
            Keys.eKey.wasPressedThisFrame = true;
            Engine.Frame();
            Assert.IsTrue(stage.Fight.RightClick && stage.Fight.E);
            Assert.IsTrue(Window.IsShown);
            Click(Places.Item(ItemId.DeadEye), isRight: true);
            Assert.IsFalse(stage.Fight.RightClick);
            Click(Places.Close);
            Assert.IsFalse(Window.IsShown);

            // Nothing is remembered from a match to the next one.
            Press(Keys.pKey);
            Window.Forget();
            Assert.IsFalse(Window.IsShown);
        }

        /// <summary>In the real window of the game, over a match that goes on. A duel has none.</summary>
        [Test]
        public void In_a_match()
        {
            stage = null;
            Engine.Scenes["Boot"] = () =>
            {
                var camera = new GameObject("Main Camera");
                camera.AddComponent<Camera>();
                var boot = new GameObject("Boot").AddComponent<BootScene>();
                boot.View = camera.AddComponent<RelayCamera>();
                boot.Plain = new Material(new Shader());
            };
            UnityEngine.SceneManagement.SceneManager.LoadSceneAsync("Boot");
            Engine.Frame();
            var screen = UnityEngine.Object.FindAnyObjectByType<DuelScreen>();
            screen.ShowBodiesOf(_ => false);
            var view = UnityEngine.Object.FindAnyObjectByType<Camera>();
            var made = new MadeUpShop();
            IShop now = null;
            var shop = new ShopScreen(() => now);
            screen.Windows.Add(shop);
            var server = new FakeServer { Match = FakeServer.Units() };
            int joined = 0;
            screen.Join(() =>
            {
                joined++;
                return joined == 1 ? server : new FakeServer();
            }, 0);
            Engine.Frame();
            server.GiveSeat(0, FakeServer.Three());
            server.Show(100, FakeServer.Six());
            for (int i = 0; i < 3; i++) Engine.Frame();

            Press(Keys.pKey);
            Press(Keys.vKey);
            Assert.IsFalse(shop.Window.IsShown);
            CollectionAssert.DoesNotContain(Words(), "Shop");
            now = made;
            Press(Keys.pKey);
            CollectionAssert.Contains(Words(), "Shop");
            Assert.AreEqual(Look.Ink.a, 1f);

            ShopPlaces places = ShopPlaces.For(view);
            Rect window = places.Of(view), item = places.Item(ItemId.IronSpike);
            Mouse.current.position.Value = new Vector2(window.x + item.center.x * places.UnitOf(view), Screen.height - window.y - item.center.y * places.UnitOf(view));
            int given = server.Orders.Count;
            Mouse.current.rightButton.wasPressedThisFrame = true;
            for (int i = 0; i < 6; i++) Engine.Frame();
            CollectionAssert.AreEqual(new[] { "buy IronSpike" }, made.Asked);
            Assert.AreEqual(given, server.Orders.Count, "he does not walk there");
            Press(Keys.sKey);
            for (int i = 0; i < 6; i++) Engine.Frame();
            Assert.AreEqual(given + 1, server.Orders.Count, "the fight still hears its keys");

            // While Tab is held the table of all six is there instead of the shop, and a click goes where it is seen to go. Then it is back as it was.
            Click(places.Item(ItemId.DeadEye), places, window);
            Keyboard.current.tabKey.isPressed = true;
            for (int i = 0; i < 2; i++) Engine.Frame();
            CollectionAssert.DoesNotContain(Words(), "Shop");
            CollectionAssert.Contains(Words(), "K / D / A");
            made.Asked.Clear();
            given = server.Orders.Count;
            Mouse.current.rightButton.wasPressedThisFrame = true;
            for (int i = 0; i < 6; i++) Engine.Frame();
            Assert.AreEqual((0, given + 1), (made.Asked.Count, server.Orders.Count));
            Keyboard.current.tabKey.isPressed = false;
            Engine.Frame();
            CollectionAssert.Contains(Words(), "Shop");
            CollectionAssert.DoesNotContain(Words(), "K / D / A");
            Assert.AreEqual(ItemId.DeadEye, shop.Window.Picked);

            // The match is over and there is nothing to buy from any more. The shop was open, and Enter begins the next match all the same.
            server.Finish(MatchOutcome.BlueWins, 102);
            now = null;
            Engine.Frame();
            CollectionAssert.DoesNotContain(Words(), "Shop");
            Assert.AreEqual(1, joined);
            Press(Keys.enterKey);
            Assert.AreEqual(2, joined);

            void Click(Rect place, ShopPlaces all, Rect whole)
            {
                Mouse.current.position.Value = new Vector2(whole.x + place.center.x * all.UnitOf(view), Screen.height - whole.y - place.center.y * all.UnitOf(view));
                Mouse.current.leftButton.wasPressedThisFrame = true;
                Engine.Frame();
            }
        }

        /// <summary>A window that lies over the shop.</summary>
        private sealed class Above : IGameWindow
        {
            public bool TakesAll, TakesClicks, TakesEnter;

            public void Update(Camera view, float now) { }

            public void Filter(ref DuelButtons pressed, Camera view)
            {
                if (TakesAll) pressed = new DuelButtons();
                if (TakesClicks) pressed.LeftClick = pressed.RightClick = false;
                if (TakesEnter) pressed.Again = false;
            }

            public void Draw(HudPen pen, Camera view) { }
            public void Forget() { }
        }

        /// <summary>What a window above has taken the shop does not get: no click, no key and no letter. What is left, it does.</summary>
        [Test]
        public void Under_another_window()
        {
            var above = new Above();
            stage.Above = above;
            Shop.Earned = 9_000;
            Press(Keys.pKey);
            Click(Places.Item(ItemId.DeadEye));
            above.TakesAll = true;
            Click(Places.Item(ItemId.IronSpike), true);
            Click(Places.Close);
            foreach (var key in new[] { Keys.vKey, Keys.enterKey, Keys.zKey, Keys.xKey, Keys.escapeKey, Keys.pKey }) Press(key);
            Assert.IsEmpty(Shop.Asked);
            Assert.AreEqual((true, ItemId.DeadEye), (Window.IsShown, Window.Picked));

            (above.TakesAll, above.TakesClicks) = (false, true);
            Click(Places.Item(ItemId.IronSpike), true);
            Click(Places.Close);
            Assert.IsTrue(Window.IsShown);
            Assert.IsEmpty(Shop.Asked);
            above.TakesEnter = true;
            Press(Keys.enterKey);
            Assert.IsEmpty(Shop.Asked);
            Press(Keys.vKey);
            Assert.AreEqual(1, Shop.Asked.Count, "that key nobody wanted");

            stage.Above = null;
            Click(Places.Search);
            Engine.Frame();
            stage.Above = above;
            above.TakesAll = true;
            Keys.Type("boots");
            Engine.Frame();
            above.TakesAll = false;
            Engine.Frame();
            Assert.AreEqual((true, ""), (Window.IsTyping, Window.Search));
        }

        /// <summary>What the shop has used is gone for everything behind it, also on the frame on which it closes.</summary>
        [Test]
        public void Nothing_goes_through()
        {
            Press(Keys.pKey);
            Click(Places.Item(ItemId.DeadEye));
            Assert.IsFalse(stage.Fight.LeftClick);
            Keys.enterKey.wasPressedThisFrame = Keys.digit2Key.wasPressedThisFrame = true;
            Engine.Frame();
            Assert.IsFalse(stage.Fight.Again || stage.Fight.Seat.HasValue || stage.Fight.HasKeys);
            Click(Places.Close);
            Assert.IsFalse(Window.IsShown);
            Assert.IsFalse(stage.Fight.LeftClick, "that click was for the cross");
            Keys.enterKey.wasPressedThisFrame = true;
            Click(new Rect(0f, 0f, 10f, 10f));
            Assert.IsTrue(stage.Fight.LeftClick && stage.Fight.Again && stage.Fight.HasKeys, "now it is nobody's");

            // Another match on the very next frame: what was open in the one before takes nothing.
            Press(Keys.pKey);
            Window.Forget();
            var left = new DuelButtons { Again = true };
            Window.Filter(ref left, stage.View);
            Assert.IsTrue(left.Again);
        }

        /// <summary>While the shop is aside for the table all keys are the game's again, also those that went into the search. After it nothing is lost.</summary>
        [Test]
        public void Aside_it_takes_nothing()
        {
            Press(Keys.pKey);
            Click(Places.Search);
            Engine.Frame();
            Keys.Type("boots");
            Engine.Frame();
            Keys.tabKey.isPressed = true;
            Engine.Frame();
            Keys.qKey.wasPressedThisFrame = Keys.enterKey.wasPressedThisFrame = true;
            Click(Places.Item(ItemId.DeadEye));
            Assert.IsTrue(stage.Fight.Q && stage.Fight.Again && stage.Fight.LeftClick);
            Keys.tabKey.isPressed = false;
            Engine.Frame();
            Assert.AreEqual((true, "boots", false, ItemId.None), (Window.IsShown, Window.Search, Window.IsTyping, Window.Picked));
            Assert.IsEmpty(Shop.Asked);
        }

        /// <summary>A slow answer: V twice is one purchase and not the same part twice, and a slot that may change is not sold.</summary>
        [Test]
        public void One_thing_at_a_time()
        {
            Shop.Earned = 9_000;
            Shop.IsFar = true;
            Press(Keys.pKey);
            Press(Keys.vKey);
            Press(Keys.vKey);
            Click(Places.Item(ItemId.IronSpike), true);
            Assert.AreEqual(1, Shop.Asked.Count);
            // A new level is no answer.
            Shop.Level++;
            Shop.Version++;
            Press(Keys.vKey);
            Assert.AreEqual(1, Shop.Asked.Count);
            Shop.Answer();
            Press(Keys.vKey);
            Assert.AreEqual(2, Shop.Asked.Count);
            Assert.AreNotEqual(Shop.Asked[0], Shop.Asked[1]);
            Shop.Answer();
            Engine.Frame();

            // A sale waits and is waited for, and so does taking back.
            int slot = Shop.Slots.ToList().FindIndex(i => i != ItemId.None);
            Click(Places.Slot(slot), true);
            Click(Places.Slot(slot), true);
            Press(Keys.zKey);
            Press(Keys.vKey);
            Assert.AreEqual(3, Shop.Asked.Count);
            Shop.Answer();
            Press(Keys.zKey);
            Press(Keys.zKey);
            Press(Keys.vKey);
            Click(Places.Slot(slot), true);
            CollectionAssert.AreEqual(new[] { $"sell {slot}", "undo" }, Shop.Asked.Skip(2));
        }

        /// <summary>At 140 ms of ping and with an order lost twice the answer takes 840 ms. After a refusal he need not wait, and not for ever without any answer.</summary>
        [Test]
        public void Waits_no_longer_than_it_must()
        {
            Shop.Earned = 9_000;
            Shop.IsFar = true;
            Press(Keys.vKey);
            Wait(0.84f);
            Press(Keys.vKey);
            Assert.AreEqual(1, Shop.Asked.Count);
            Wait(0.2f);
            Press(Keys.vKey);
            Assert.AreEqual(2, Shop.Asked.Count);
            Window.Refused(Shop, ShopRefusal.NotAtHome, (float)Engine.Seconds);
            Press(Keys.vKey);
            Assert.AreEqual(3, Shop.Asked.Count);
            Window.Forget();
            Press(Keys.vKey);
            Assert.AreEqual(4, Shop.Asked.Count);
        }

        /// <summary>Hurt in the middle of a word: the shop is gone at once, and the letters still on their way cast nothing and open nothing. The mouse is free.</summary>
        [Test]
        public void Hurt_while_typing()
        {
            Press(Keys.pKey);
            Click(Places.Search);
            Engine.Frame();
            Shop.LastHurtTick++;
            Shop.Earned = 9_000;
            Letters();
            Assert.IsFalse(Window.IsShown);
            Wait(0.4f);
            Letters();
            Assert.IsFalse(Window.IsShown);
            Assert.IsEmpty(Shop.Asked);
            Click(new Rect(0f, 0f, 10f, 10f), true);
            Assert.IsTrue(stage.Fight.RightClick);
            Wait(0.1f);
            Press(Keys.qKey);
            Assert.IsTrue(stage.Fight.Q);
            // Who was not typing has his keys at once.
            Press(Keys.pKey);
            Assert.IsTrue(Window.IsShown);
            Shop.LastHurtTick++;
            Press(Keys.qKey);
            Assert.IsTrue(!Window.IsShown && stage.Fight.Q);

            void Letters()
            {
                Keys.qKey.wasPressedThisFrame = Keys.pKey.wasPressedThisFrame = Keys.vKey.wasPressedThisFrame = true;
                Engine.Frame();
                Assert.IsFalse(stage.Fight.Q);
            }
        }

        // ---- 4 -----------------------------------------------------------------------------------------------------------------------------

        [TestCase(1920, 1080)]
        [TestCase(1280, 720)]
        [TestCase(960, 1040)] // half of a screen
        [TestCase(3440, 1440)]
        public void Sizes(int width, int height)
        {
            Screen.SetResolution(width, height, FullScreenMode.Windowed);
            Engine.Frame();
            Frames(400); // until .NET has made fast code of it
            long closed = Measure();
            Assert.AreEqual(0, closed, "closed");

            Press(Keys.pKey);
            Shop.IsSwapSuggested = true;
            var bought = new[] { ItemId.IronSoles, ItemId.Grudgebearer, ItemId.PlateScrap };
            Shop.Earned = bought.Sum(Price) - ItemTable.StartGold + 100;
            foreach (ItemId item in bought) Shop.Buy(item);
            Wait(2f);
            float unit = Places.UnitOf(stage.View);
            Rect window = Places.Of(stage.View);
            foreach (ItemDef item in ItemTable.All)
            {
                PointAt(Places.Item(item.Id));
                Engine.Frame();
                AssertFits(window, item.Name);
                // The words end above the small signs, or beside them at the end of their place.
                float last = Engine.Writing.Where(w => w.Text != null && w.Text.Length > 0 && Inside(w.Place, Places.Details) && w.Text != "Made of" && w.Text != "Goes into" && w.Text.Length > 1 && !Inside(w.Place, Places.Buy)).Max(w => w.Place.yMax);
                Assert.LessOrEqual(last, (Places.TextTop == null ? Engine.Writing.Single(w => w.Text == "Made of" || w.Text == "Goes into").Place.y : window.y + Places.Details.yMax * unit) + 0.5f, item.Name);
            }
            // It can be read, and what he needs in a fight is free.
            int smallest = Engine.Writing.Where(w => w.Text != null && w.Text.Length > 0).Min(w => w.Size);
            Assert.GreaterOrEqual(smallest, width == 1280 ? 11 : 12);
            Press(Keys.vKey);
            Engine.Frame();
            Assert.IsNotNull(Window.Saying);
            Assert.LessOrEqual(Engine.Writing.Max(w => w.Place.yMax), height - FightConsole.Height * HudPen.ScaleOf(stage.View) + 0.5f);
            Wait(2f);
            // The mouse finds everything at every size.
            Click(Places.Item(ItemId.Cinderbook));
            Assert.AreEqual(ItemId.Cinderbook, Window.Picked);
            Frames(400);
            Assert.LessOrEqual(Measure(), 64, "open, and nothing changes");

            void Frames(int count)
            {
                for (int i = 0; i < count; i++) Engine.Frame();
            }

            long Measure()
            {
                long before = GC.GetAllocatedBytesForCurrentThread();
                Frames(20);
                long all = GC.GetAllocatedBytesForCurrentThread() - before;
                stage.IsOff = true;
                before = GC.GetAllocatedBytesForCurrentThread();
                Frames(20);
                stage.IsOff = false;
                return (all - (GC.GetAllocatedBytesForCurrentThread() - before)) / 20;
            }
        }

        // Everything lies in the window, and no word is wider than its place.
        private static void AssertFits(Rect window, string what)
        {
            foreach (DrawnBox box in Engine.Writing)
            {
                Assert.IsTrue(box.Place.x >= window.x - 0.5f && box.Place.xMax <= window.xMax + 0.5f && box.Place.y >= window.y - 0.5f && box.Place.yMax <= window.yMax + 0.5f, $"{what}: {box.Text} at {box.Place}");
                Assert.IsTrue(box.Place.x >= -0.5f && box.Place.y >= -0.5f && box.Place.xMax <= Screen.width + 0.5f && box.Place.yMax <= Screen.height + 0.5f);
            }
        }
    }
}
