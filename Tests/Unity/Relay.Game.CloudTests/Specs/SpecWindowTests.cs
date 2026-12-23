using System;
using System.Linq;
using NUnit.Framework;
using Relay.Game.TestKit;
using Relay.Protocol;
using Relay.Sim;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityStandIns;

namespace Relay.Game.Tests
{
    /// <summary>T-117, only in the cloud: the two cards at 2:00 and 6:00, on the real rules of the choice and made-up everything else.</summary>
    public class SpecWindowTests
    {
        private const int SpecOpen = 3_600, SpecEnd = 4_050, UpgradeOpen = 10_800, UpgradeEnd = 11_250;

        private DuelScreen screen;
        private FakeServer server;
        private MadeUpSpecs specs;
        private SpecWindow window;

        [SetUp]
        public void OpenGame()
        {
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
            screen = UnityEngine.Object.FindAnyObjectByType<DuelScreen>();
            screen.ShowBodiesOf(_ => false);
        }

        [TearDown]
        public void CloseGame()
        {
            Engine.Clear();
            Keyboard.current.tabKey.isPressed = false;
            Mouse.current.position.Value = default;
            Screen.SetResolution(1920, 1080, FullScreenMode.Windowed);
        }

        private void Join(int seat = 0)
        {
            specs = new MadeUpSpecs(seat);
            window = new SpecWindow(specs);
            screen.Windows.Clear();
            screen.Windows.Add(window);
            screen.Marks = window;
            server = new FakeServer { Match = FakeServer.Units() };
            screen.Join(() => server, seat);
            Engine.Frame();
            server.GiveSeat(seat, FakeServer.Three((0, SeatHolder.Bot, ""), (seat, SeatHolder.Player, "Jo")));
        }

        private void GoTo(int tick, bool isDead = false)
        {
            specs.GoTo(tick);
            specs.IsDead = isDead;
            int me = screen.Session.Client.HeroId;
            server.Match = FakeServer.Units(returns: isDead ? new[] { new HeroReturn(me, tick + 200) } : new HeroReturn[0]);
            server.Show(tick, FakeServer.Six(FakeServer.Hero(me, 0, 0, hp: isDead ? 0 : 900)));
            Engine.Frame();
        }

        // Until the cards listen.
        private static void Wait(float seconds = SpecWindow.DeafSeconds + 0.1f)
        {
            for (int i = 0; i < seconds * 60; i++) Engine.Frame();
        }

        private static void Press(int key)
        {
            (key == 1 ? Keyboard.current.digit1Key : Keyboard.current.digit2Key).wasPressedThisFrame = true;
            Engine.Frame();
        }

        private static string[] Words() => Engine.Writing.Where(w => !string.IsNullOrEmpty(w.Text)).Select(w => w.Text).ToArray();
        private static string[] Signs() => Engine.Writing.Where(w => w.Picture != null && w.Picture.StartsWith("Spec ")).Select(w => w.Picture.Substring(5)).ToArray();

        // The middle of what is written, as the mouse counts.
        private static Vector2 On(string word)
        {
            Vector2 at = Engine.Writing.Last(w => w.Text == word).Place.center;
            return new Vector2(at.x, Screen.height - at.y);
        }

        /// <summary>Both specs, then the two upgrades of the one that was taken, by key and by click, with the time that is left and what comes without a choice.</summary>
        [TestCase(0, "Iron Body", "Killing Blow", "No Escape", "Next!")]
        [TestCase(1, "Warrior", "Vanguard", "War Cry", "Unbreakable")]
        [TestCase(2, "Hunter", "Longbow", "Nail", "Eagle Eye")]
        public void Choose(int seat, string left, string right, string upgradeLeft, string upgradeRight)
        {
            Join(seat);
            GoTo(SpecOpen - 1);
            CollectionAssert.DoesNotContain(Words(), left);
            GoTo(SpecOpen);
            Wait();
            string[] words = Words();
            foreach (string expected in new[] { left, right, "1", "2", "15", $"else {left}", "Get", "Pay", "Weak to" }) CollectionAssert.Contains(words, expected);
            Press(2);
            Assert.AreEqual(ChoiceSide.Right, specs.Asked.Single());
            Engine.Frame();
            CollectionAssert.Contains(Words(), right);
            CollectionAssert.DoesNotContain(Words(), left);
            CollectionAssert.Contains(Words(), "they see it in 15");
            // It is final.
            Press(1);
            Assert.AreEqual(1, specs.Asked.Count);
            GoTo(SpecEnd);
            CollectionAssert.DoesNotContain(Words(), right);

            GoTo(UpgradeOpen + 100);
            Wait();
            words = Words();
            foreach (string expected in new[] { upgradeLeft, upgradeRight, "12", $"else {upgradeLeft}", "Good for" }) CollectionAssert.Contains(words, expected);
            CollectionAssert.DoesNotContain(words, "Pay", "an upgrade costs nothing");
            Mouse.current.position.Value = On(upgradeLeft);
            Mouse.current.leftButton.wasPressedThisFrame = true;
            Engine.Frame();
            CollectionAssert.AreEqual(new[] { ChoiceSide.Right, ChoiceSide.Left }, specs.Asked);
            GoTo(UpgradeEnd);
            Assert.AreEqual(6, Signs().Length, "in the row above, and no card any more");
        }

        /// <summary>Whoever does nothing gets the left one, and nobody is asked for him.</summary>
        [Test]
        public void Without_a_choice()
        {
            Join();
            GoTo(SpecOpen);
            Wait();
            GoTo(SpecEnd - 60);
            Assert.AreEqual(Look.Red, Engine.Writing.Last(w => w.Text == "2" && w.Size == 23 && w.Place.width > 100f).Color, "it hurries");
            GoTo(SpecEnd);
            Assert.IsEmpty(specs.Asked);
            Assert.AreEqual(SpecId.IronBody, specs.Of(0).Spec);
            Assert.IsNull(specs.Offer);
        }

        /// <summary>
        /// Never over the hero and the 6 m around him, big, small, chosen and dead. In a fight only signs and names are left. The first moment counts for
        /// nothing, a right click on a card is an order to walk, and the skills go on working.
        /// </summary>
        [TestCase(1920, 1080)]
        [TestCase(1280, 720)]
        [TestCase(3440, 1440)]
        public void Never_in_the_way(int width, int height)
        {
            Screen.SetResolution(width, height, FullScreenMode.Windowed);
            Engine.Frame();
            Join();
            GoTo(SpecOpen);
            AssertFree();
            Press(1);
            Mouse.current.position.Value = On("Killing Blow");
            Mouse.current.leftButton.wasPressedThisFrame = true;
            Engine.Frame();
            Assert.IsEmpty(specs.Asked, "that was meant for something else");

            Wait();
            int orders = server.Orders.Count;
            Mouse.current.rightButton.wasPressedThisFrame = true;
            for (int i = 0; i < 6; i++) Engine.Frame();
            Assert.AreEqual((orders + 1, Verb.Move), (server.Orders.Count, server.Orders.Last().Verb));
            Keyboard.current.qKey.wasPressedThisFrame = true;
            for (int i = 0; i < 6; i++) Engine.Frame();
            Assert.AreEqual(Verb.CastQ, server.Orders.Last().Verb);
            Assert.IsEmpty(specs.Asked);

            specs.IsFighting = true;
            Engine.Frame();
            Assert.IsTrue(window.IsSmall);
            CollectionAssert.DoesNotContain(Words(), "Get");
            CollectionAssert.Contains(Words(), "Killing Blow");
            Assert.LessOrEqual(Engine.Writing.Last(w => w.Text == "Killing Blow").Place.yMax, 113f * height / 1080f);
            AssertFree();
            Press(1);
            Assert.IsEmpty(specs.Asked, "they have just changed their places");
            // It does not jump back and forth between two blows.
            specs.IsFighting = false;
            Wait(1f);
            Assert.IsTrue(window.IsSmall);
            Wait(1f);
            Assert.IsFalse(window.IsSmall);

            // While he is dead the seconds until he is back stay to be read.
            GoTo(SpecOpen + 200, isDead: true);
            DrawnBox back = Engine.Writing.Last(w => w.Text != null && w.Text.StartsWith("You are back in"));
            int at = Engine.Writing.IndexOf(back);
            foreach (DrawnBox box in Engine.Writing.Skip(at + 1).Where(w => string.IsNullOrEmpty(w.Text) && w.Color.a > 0f))
                Assert.IsFalse(box.Place.x < back.Place.xMax && box.Place.xMax > back.Place.x && box.Place.y < back.Place.yMax && box.Place.yMax > back.Place.y, "covered");
            AssertFree();
            Wait();
            Press(1);
            Assert.AreEqual(ChoiceSide.Left, specs.Asked.Single());
            Engine.Frame();
            AssertFree();

            void AssertFree()
            {
                Vector2 low = HudPen.OnScreen(Camera.main, new MapPoint(-6f, -6f), 0f), high = HudPen.OnScreen(Camera.main, new MapPoint(6f, 6f), 0f);
                int from = Engine.Writing.Count;
                window.Draw(Pen(), Camera.main);
                Assert.Greater(Engine.Writing.Count, from + 4);
                foreach (DrawnBox box in Engine.Writing.Skip(from))
                {
                    Assert.IsFalse(box.Place.x < high.x && box.Place.xMax > low.x && box.Place.y < low.y && box.Place.yMax > high.y, $"{box.Text ?? "a plate"} from {box.Place.y} to {box.Place.yMax}");
                    Assert.IsTrue(box.Place.x >= 0f && box.Place.xMax <= width && box.Place.y >= 0f, box.Text ?? "a plate");
                }
            }
        }

        /// <summary>
        /// A small window has everything of the fight smaller, and so are these. Where nobody could read the lines there are only signs and names, also for a dead
        /// one. Nothing lies on the hero, on the clock or on the seconds until he is back, nothing sticks out, and a click hits what one sees.
        /// </summary>
        [TestCase(1920, 1080, false)]
        [TestCase(1280, 720, false)]
        [TestCase(1024, 768, true)]
        [TestCase(960, 540, true)]
        [TestCase(800, 600, true)]
        [TestCase(640, 480, true)]
        public void In_a_small_window(int width, int height, bool isSmall)
        {
            Screen.SetResolution(width, height, FullScreenMode.Windowed);
            Engine.Frame();
            foreach (int seat in new[] { 0, 1, 2 })
                foreach (ChoiceSide? branch in new ChoiceSide?[] { null, ChoiceSide.Left, ChoiceSide.Right })
                    foreach (string how in new[] { "alive", "dead", "fighting" })
                    {
                        bool isUpgrade = branch != null;
                        string what = $"seat {seat}, {how}, upgrades of {branch}";
                        Join(seat);
                        if (isUpgrade)
                        {
                            GoTo(SpecOpen);
                            specs.PickFor(seat, branch.Value);
                            GoTo(SpecEnd);
                        }
                        specs.IsFighting = how == "fighting";
                        GoTo((isUpgrade ? UpgradeOpen : SpecOpen) + 30, how == "dead");
                        Wait();
                        Assert.AreEqual(isSmall || specs.IsFighting, window.IsSmall, what);
                        Check(what);
                        string name = SpecCard.Of(specs.Offer.Value.Right).Name;
                        Mouse.current.position.Value = On(name);
                        Engine.Frame();
                        Assert.AreEqual(ChoiceSide.Right, window.Pointed, what);
                        Mouse.current.leftButton.wasPressedThisFrame = true;
                        Engine.Frame();
                        Assert.AreEqual(ChoiceSide.Right, specs.Asked.Single(), what);
                        Mouse.current.position.Value = default;
                        Engine.Frame();
                        Check(what + ", chosen");
                    }

            void Check(string what)
            {
                HudPen pen = Pen();
                DrawnBox[] others = Engine.Writing.Where(w => w.Text != null && (w.Text.StartsWith("You are back in") || w.Text == "02:01" || w.Text == "06:01")).ToArray();
                Assert.AreEqual(specs.IsDead ? 2 : 1, others.Length, what);
                int from = Engine.Writing.Count;
                float before = pen.Scale;
                window.Draw(pen, Camera.main);
                Assert.AreEqual(before, pen.Scale, "the next window has its own size");
                DrawnBox[] ours = Engine.Writing.Skip(from).ToArray();
                Assert.Greater(ours.Length, 4, what);
                Rect area = HudPen.Area(Camera.main);
                Vector2 low = HudPen.OnScreen(Camera.main, new MapPoint(-6f, -6f), 0f), high = HudPen.OnScreen(Camera.main, new MapPoint(6f, 6f), 0f);
                foreach (DrawnBox box in ours)
                {
                    string which = $"{what}: {box.Text ?? "a plate"} at {box.Place}";
                    Assert.IsTrue(box.Place.x >= area.x && box.Place.xMax <= area.xMax && box.Place.y >= area.y, which);
                    Assert.IsFalse(box.Place.x < high.x && box.Place.xMax > low.x && box.Place.y < low.y && box.Place.yMax > high.y, $"{which}, on the hero");
                    foreach (DrawnBox other in others) Assert.IsFalse(IsOn(box, other), $"{which}, on {other.Text}");
                }
                // In the small ones no writing runs into the next.
                if (isSmall || specs.IsFighting)
                    foreach (DrawnBox text in ours.Where(w => w.Text != null && w.Text.Length > 2)) Assert.LessOrEqual(WidthOf(text), text.Place.width + 0.5f, $"{what}: {text.Text}");
            }

            // About as wide as the letters in the files of Grenze and Inter: "Shieldsplitter" is 5.1 times its size there, and "Killing Blow" 4.6.
            static float WidthOf(DrawnBox text) => text.Size * text.Text.Sum(c => !text.Font.Contains("Grenze") ? 0.5f : "ilrtf ".Contains(c) ? 0.28f : "wWmM".Contains(c) ? 0.65f : 0.5f);

            static bool IsOn(DrawnBox a, DrawnBox b) =>
                a.Place.x < b.Place.xMax - 0.5f && b.Place.x < a.Place.xMax - 0.5f && a.Place.y < b.Place.yMax - 0.5f && b.Place.y < a.Place.yMax - 0.5f;
        }

        /// <summary>He holds Tab to look at the table. The cards make room for it, and are back when he lets go.</summary>
        [Test]
        public void Small_beside_the_table()
        {
            Join();
            GoTo(SpecOpen);
            foreach (bool isDead in new[] { false, true })
            {
                specs.IsDead = isDead;
                Keyboard.current.tabKey.isPressed = false;
                Wait();
                Assert.IsFalse(window.IsSmall);
                Keyboard.current.tabKey.isPressed = true;
                Engine.Frame();
                Assert.IsTrue(window.IsSmall);
                CollectionAssert.DoesNotContain(Words(), "Get");
                DrawnBox name = Engine.Writing.Last(w => w.Text == "Killing Blow"), table = Engine.Writing.First(w => w.Text == "Upper");
                Assert.Less(name.Place.yMax, table.Place.y);
                Press(1);
                Assert.IsEmpty(specs.Asked, "it has just changed its place");
                Wait();
            }
            Press(1);
            Assert.AreEqual(ChoiceSide.Left, specs.Asked.Single());
        }

        /// <summary>
        /// The claim is over, and he presses 2 once more for the rams. That must not choose something for the whole match. The same when the claim begins, for a click.
        /// </summary>
        [Test]
        public void The_claim_ends_and_the_keys_come_back()
        {
            Join();
            GoTo(SpecOpen);
            GoTo(SpecEnd);
            GoTo(UpgradeOpen);
            Wait();
            specs.AreKeysTaken = true;
            Mouse.current.position.Value = On("Reversal");
            Mouse.current.leftButton.wasPressedThisFrame = true;
            Engine.Frame();
            Wait(2f);
            Mouse.current.position.Value = default;
            Press(2);
            Assert.IsEmpty(specs.Asked, "for the rams");
            specs.AreKeysTaken = false;
            Press(2);
            Wait(SpecWindow.DeafSeconds - 0.1f);
            Press(2);
            Assert.IsEmpty(specs.Asked, "still meant for the rams");
            Wait(0.2f);
            Press(2);
            Assert.AreEqual(ChoiceSide.Right, specs.Asked.Single());
        }

        /// <summary>Whoever wins at 2:05 sees the end of the match, with the sign of each hero in its table, and no cards on it. Keys and clicks choose nothing.</summary>
        [Test]
        public void Gone_when_the_match_is_over()
        {
            Join();
            GoTo(SpecOpen);
            GoTo(SpecEnd);
            GoTo(UpgradeOpen);
            Wait();
            Vector2 card = On("Reversal");
            specs.IsOver = true;
            server.Finish(MatchOutcome.BlueWins, UpgradeOpen + 40, FinishReason.CoreDestroyed);
            for (int i = 0; i < 3; i++) Engine.Frame();
            Assert.IsNotNull(specs.Offer, "also if whoever connects it forgets");
            CollectionAssert.Contains(Words(), "Play again");
            foreach (string gone in new[] { "Reversal", "Mountain", "Press 1 or 2" }) CollectionAssert.DoesNotContain(Words(), gone);
            Assert.AreEqual(6, Signs().Length, "one for each in the table");
            CollectionAssert.IsSubsetOf(new[] { "IronBody, None", "Warrior, None", "Hunter, None" }, Signs());
            Press(1);
            Mouse.current.position.Value = card;
            Mouse.current.leftButton.wasPressedThisFrame = true;
            Engine.Frame();
            Assert.IsEmpty(specs.Asked);
            Assert.IsNull(window.Pointed);

            // Also what he has chosen is no news any more.
            Join();
            GoTo(SpecOpen);
            specs.PickFor(0, ChoiceSide.Right);
            Engine.Frame();
            CollectionAssert.Contains(Words(), "Killing Blow");
            specs.IsOver = true;
            Engine.Frame();
            CollectionAssert.DoesNotContain(Words(), "Killing Blow");
        }

        /// <summary>A click on a card is for the card alone, also while it is deaf. Beside it, it goes on.</summary>
        [Test]
        public void A_click_on_a_card_goes_no_further()
        {
            Join();
            GoTo(SpecOpen);
            foreach (bool isDeaf in new[] { true, false })
            {
                Mouse.current.position.Value = On("Iron Body");
                DuelButtons pressed = Clicked();
                window.Filter(ref pressed, Camera.main);
                Assert.AreEqual((false, isDeaf ? 0 : 1), (pressed.LeftClick, specs.Asked.Count));
                if (!isDeaf) break;
                Wait();
                Mouse.current.position.Value = new Vector2(Screen.width / 2f, 200f);
                pressed = Clicked();
                window.Filter(ref pressed, Camera.main);
                Assert.AreEqual((true, 0), (pressed.LeftClick, specs.Asked.Count));
            }

            static DuelButtons Clicked()
            {
                var pressed = DuelControls.Read(Camera.main);
                pressed.LeftClick = true;
                return pressed;
            }
        }

        /// <summary>The connection broke and is back: the same cards come anew, and a press from before them counts for nothing.</summary>
        [Test]
        public void After_a_new_connection_they_are_new()
        {
            Join();
            GoTo(SpecOpen);
            Wait();
            window.Forget();
            Press(1);
            Assert.IsEmpty(specs.Asked);
            Wait();
            Press(1);
            Assert.AreEqual(ChoiceSide.Left, specs.Asked.Single());
        }

        // One that is ready to draw outside of OnGUI.
        private static HudPen Pen()
        {
            var pen = new HudPen();
            var drawer = new GameObject("Pen").AddComponent<PenMaker>();
            drawer.Pen = pen;
            Engine.Frame();
            UnityEngine.Object.Destroy(drawer.gameObject);
            return pen;
        }

        private sealed class PenMaker : MonoBehaviour
        {
            public HudPen Pen;
            private void OnGUI() => Pen.Prepare(Camera.main);
        }

        // Every field, so that a button which comes later is not forgotten.
        private static string Say(DuelButtons pressed) => string.Join(" ", typeof(DuelButtons).GetFields().Select(f => $"{f.Name}={f.GetValue(pressed)}"));

        /// <summary>
        /// While the cards are open, 1 and 2 are theirs alone: nothing of the press is left for anything below. During the own claim at the Smith they send the
        /// rams, all of it is left, and only a click chooses.
        /// </summary>
        [TestCase(1)]
        [TestCase(2)]
        public void Who_gets_the_keys(int key)
        {
            Join();
            GoTo(SpecOpen);
            GoTo(SpecEnd);
            GoTo(UpgradeOpen);
            Wait();
            string quiet = Say(DuelControls.Read(Camera.main));
            DuelButtons Pressed()
            {
                (key == 1 ? Keyboard.current.digit1Key : Keyboard.current.digit2Key).wasPressedThisFrame = true;
                return DuelControls.Read(Camera.main);
            }

            DuelButtons pressed = Pressed();
            string whole = Say(pressed);
            Assert.AreNotEqual(quiet, whole);
            specs.AreKeysTaken = true;
            window.Filter(ref pressed, Camera.main);
            Assert.AreEqual(whole, Say(pressed), "all of it goes to the rams");
            Assert.IsEmpty(specs.Asked);
            Engine.Frame();
            CollectionAssert.Contains(Words(), "Click one");
            Wait(); // they are deaf when the keys go to somebody else
            Mouse.current.position.Value = On("Reversal");
            Mouse.current.leftButton.wasPressedThisFrame = true;
            Engine.Frame();
            Assert.AreEqual(ChoiceSide.Right, specs.Asked.Single(), "the mouse still chooses");

            Join();
            GoTo(SpecOpen);
            Wait();
            Mouse.current.position.Value = default;
            Engine.Frame();
            quiet = Say(DuelControls.Read(Camera.main));
            pressed = Pressed();
            window.Filter(ref pressed, Camera.main);
            Assert.AreEqual(quiet, Say(pressed), "nothing is left of it");
            Assert.AreEqual(key == 1 ? ChoiceSide.Left : ChoiceSide.Right, specs.Asked.Single());
        }

        /// <summary>The own team's at once, the enemy's only from the deadline on, on the faces above, and in Tab with the upgrade.</summary>
        [Test]
        public void Known_to_all()
        {
            Join();
            GoTo(SpecOpen + 30);
            specs.PickFor(1, ChoiceSide.Right);
            specs.PickFor(3, ChoiceSide.Right);
            Engine.Frame();
            CollectionAssert.AreEquivalent(new[] { "Vanguard, None", "IronBody, None", "KillingBlow, None" }, Signs(), "his friend's, and the two on the cards");
            GoTo(SpecEnd);
            CollectionAssert.AreEquivalent(new[] { "IronBody, None", "Vanguard, None", "Hunter, None", "KillingBlow, None", "Warrior, None", "Hunter, None" }, Signs());

            GoTo(UpgradeOpen + 30);
            specs.PickFor(3, ChoiceSide.Left);
            Keyboard.current.tabKey.isPressed = true;
            Engine.Frame();
            CollectionAssert.DoesNotContain(Signs(), "KillingBlow, NoEscape");
            GoTo(UpgradeEnd);
            Assert.AreEqual(1, Signs().Count(s => s == "KillingBlow, NoEscape"));
            Assert.AreEqual(6 + 6 + 6, Signs().Length, "above, and both in the table");

            // They hang over the lower edge of the faces, half of each, and leave the letters whole.
            Keyboard.current.tabKey.isPressed = false;
            Engine.Frame();
            DrawnBox letter = Engine.Writing.First(w => w.Text == "K"), sign = Engine.Writing.First(w => w.Picture == "Spec Hunter, None");
            Assert.AreEqual(letter.Place.yMax + 8f, sign.Place.center.y, 1f);
            Assert.AreEqual(letter.Place.center.x, sign.Place.center.x, 1f);
            Assert.Greater(sign.Place.y - 2f, letter.Place.center.y + letter.Size * 0.4f);
        }

        /// <summary>What a card promises is what the rules do.</summary>
        [Test]
        public void Cards_say_what_the_rules_do()
        {
            void Says(SpecId spec, UpgradeId upgrade, params double[] numbers)
            {
                SpecCard card = SpecCard.Of(new HeroSpec(spec, upgrade));
                string all = $"{card.Get} | {card.Pay} | {card.Weak}";
                foreach (double number in numbers)
                    Assert.IsTrue(System.Text.RegularExpressions.Regex.IsMatch(all, $@"(?<![\d.]){System.Text.RegularExpressions.Regex.Escape(number.ToString(System.Globalization.CultureInfo.InvariantCulture))}(?![\d.]*\d)"), $"{card.Name}: {number} is not in \"{all}\"");
            }

            const double second = Simulation.TicksPerSecond;
            Says(SpecId.IronBody, UpgradeId.None, 2 * SpecTable.IronMostLayers, SpecTable.IronTicks / second, 20);
            Says(SpecId.KillingBlow, UpgradeId.None, SpecTable.ChainJabs, SpecTable.ChainCritBp / 100, 10);
            Says(SpecId.Warrior, UpgradeId.None, 3, 3 * SpecTable.RageMostStacks, SpecTable.RageTicks / second, 4);
            Says(SpecId.Vanguard, UpgradeId.None, SpecTable.ShoutRadiusMm / 1000.0, -SpecTable.VanguardDamageBp / 100);
            Says(SpecId.Hunter, UpgradeId.None, 5, 20, SpecTable.HuntMost, StatTable.Kite.RangeMm / 1000.0, (StatTable.Kite.RangeMm + SpecTable.HunterReachMm) / 1000.0);
            Says(SpecId.Longbow, UpgradeId.None, (StatTable.Kite.RangeMm + SpecTable.LongbowReachMm) / 1000.0, SpecTable.LongbowArrowBp / 100, 10);
            Says(SpecId.KillingBlow, UpgradeId.NoEscape, SpecTable.NoEscapeReachMm / 1000.0);
            Says(SpecId.Warrior, UpgradeId.Shieldsplitter, SpecTable.ShieldsplitterBp / 100);
            Says(SpecId.Warrior, UpgradeId.Relentless, SpecTable.RelentlessTicks / second);
            Says(SpecId.Vanguard, UpgradeId.WarCry, SpecTable.ShoutRadiusMm / 1000.0, SpecTable.WarCryRadiusMm / 1000.0);
            Says(SpecId.Vanguard, UpgradeId.Unbreakable, SpecTable.UnbreakableOfHealthBp / 100);
            Says(SpecId.Hunter, UpgradeId.TwinArrow, SpecTable.TwinArrowBp / 100);
            Says(SpecId.Hunter, UpgradeId.BloodTrail, SpecTable.BloodTrailSpeedBp / 100);
            Says(SpecId.Longbow, UpgradeId.Nail, SpecTable.NailSlowBp / 100, SpecTable.NailTicks / second);
            Says(SpecId.Longbow, UpgradeId.EagleEye, SpecTable.EagleEyeFromMm / 1000.0, SpecTable.EagleEyePenetrationBp / 100);

            // Every spec of the heroes that can be played has a card with a sign, its name is the one of the rules, and every line fits.
            foreach (SpecDef spec in SpecTable.All.Take(6))
            {
                Assert.AreEqual(spec.Name, SpecCard.Of(new HeroSpec(spec.Id)).Name);
                foreach (HeroSpec what in new[] { new HeroSpec(spec.Id), new HeroSpec(spec.Id, spec.LeftUpgrade), new HeroSpec(spec.Id, spec.RightUpgrade) })
                {
                    SpecCard card = SpecCard.Of(what);
                    foreach (string line in new[] { card.Get, card.Pay, card.Weak, card.Against }) Assert.LessOrEqual(line?.Length ?? 0, 48, line);
                    int inside = Enumerable.Range(0, 1_600).Count(i => SpecSign.Distance(what, (i % 40 + 0.5f) / 20f - 1f, (i / 40 + 0.5f) / 20f - 1f) < 0f);
                    Assert.That(inside, Is.InRange(100, 1_000), what.ToString());
                }
            }
            Assert.IsNull(SpecCard.Of(new HeroSpec(SpecId.Flood)), "not in the game yet");
        }

        // The made-up rules make new objects themselves, so here is one that stands still.
        private sealed class Still : ISpecs
        {
            private static readonly HeroSpec Known = new HeroSpec(SpecId.Hunter, UpgradeId.BloodTrail);

            public SpecOffer? Offer { get; set; }
            public bool IsFighting { get; set; }
            public bool IsDead => false;
            public bool AreKeysTaken => false;
            public bool IsOver => false;
            public HeroSpec Of(int seat) => Known;
            public void Pick(ChoiceSide side) { }
        }

        [Test]
        public void Nothing_new_on_a_frame()
        {
            Join();
            var still = new Still();
            screen.Windows[0] = window = new SpecWindow(still);
            screen.Marks = window;
            GoTo(SpecOpen);
            Keyboard.current.tabKey.isPressed = true;
            long Measure()
            {
                Wait(2.5f);
                long before = GC.GetAllocatedBytesForCurrentThread();
                for (int i = 0; i < 40; i++) Engine.Frame();
                return (GC.GetAllocatedBytesForCurrentThread() - before) / 40;
            }
            Assert.LessOrEqual(Measure(), 64, "closed");
            still.Offer = new SpecOffer(new HeroSpec(SpecId.IronBody), new HeroSpec(SpecId.KillingBlow), 300);
            Assert.LessOrEqual(Measure(), 64, "two cards");
            still.IsFighting = true;
            Assert.LessOrEqual(Measure(), 64, "small");
            still.Offer = new SpecOffer(new HeroSpec(SpecId.IronBody), new HeroSpec(SpecId.KillingBlow), 300, ChoiceSide.Left);
            Assert.LessOrEqual(Measure(), 64, "chosen");
        }
    }
}
