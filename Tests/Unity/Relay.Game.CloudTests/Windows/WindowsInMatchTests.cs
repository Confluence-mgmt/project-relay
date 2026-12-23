using System;
using System.IO;
using System.Linq;
using System.Threading;
using NUnit.Framework;
using Relay.Content;
using Relay.DevNet;
using Relay.Game.TestKit;
using Relay.Protocol;
using Relay.Server;
using Relay.Sim;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityStandIns;

namespace Relay.Game.Tests
{
    /// <summary>T-134, only in the cloud: what the player opens over a match, with a real server behind it wherever the server has a say.</summary>
    public class WindowsInMatchTests
    {
        private DuelScreen screen;
        private MatchHost host;
        private FakeServer server;

        [SetUp]
        public void OpenGame()
        {
            CloseGame();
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
            host = null;
            Mouse.current.position.Value = default;
            foreach (GameKey key in new[] { GameKey.F, GameKey.Tab, GameKey.MouseLeft }) KeyReader.ButtonOf(key).isPressed = false;
            if (Directory.Exists(Application.persistentDataPath)) Directory.Delete(Application.persistentDataPath, recursive: true);
            DuelControls.Keys = new KeySet();
        }

        // ---- a real match ----------------------------------------------------------------------------------------------------------------

        private void JoinRealMatch(Action<WorldState> atStart = null)
        {
            screen = new GameObject("Another").AddComponent<DuelScreen>();
            screen.Open(UnityEngine.Object.FindAnyObjectByType<RelayCamera>(), new Material(new Shader()), LaunchOptions.Read(new[] { LaunchOptions.MapArgument, "full" }));
            for (int i = 0; i < 12_000 && !screen.IsReady; i++)
            {
                Engine.Frame();
                Thread.Sleep(5);
            }
            Assert.IsTrue(screen.IsReady);
            screen.ShowBodiesOf(_ => false);
            host = new MatchHost(new MatchSettings { StartPlayers = 1, Map = MatchMaps.FullCrossroads });
            screen.Join(() =>
            {
                var (near, far) = MemoryChannel.CreatePair(new LinkConditions(delayMs: 40, jitterMs: 5), 3);
                host.Add(far);
                return near;
            }, 0);
            Play(60);
            atStart?.Invoke(host.World);
            host.World.Heroes[0].Position = new Vec2(-40_000, 0);
            Play(60);
        }

        private void Play(int frames)
        {
            for (; frames > 0; frames--)
            {
                Engine.Frame();
                host?.Advance((long)(Engine.Seconds * 1000));
            }
        }

        private void Join()
        {
            server = new FakeServer { Match = FakeServer.Units() };
            screen.Join(() => server, 0);
            Engine.Frame();
            server.GiveSeat(0);
            Show(100);
        }

        private void Show(int tick)
        {
            server.Show(tick, FakeServer.Six(FakeServer.Hero(1, 0, 0)));
            Play(1);
        }

        private void Press(GameKey key, int after = 0)
        {
            KeyReader.ButtonOf(key).wasPressedThisFrame = true;
            Play(1 + after);
        }

        private SettingsWindow Settings => ((SettingsScreen)screen.Windows.Last(w => w is SettingsScreen)).Window;

        private void Click(Rect place)
        {
            var view = UnityEngine.Object.FindAnyObjectByType<Camera>();
            float unit = SettingsPlaces.UnitOf(view, Settings.Size);
            Rect window = SettingsPlaces.Of(HudPen.Area(view), unit);
            Mouse.current.position.Value = new Vector2(window.x + place.center.x * unit, Screen.height - window.y - place.center.y * unit);
            Press(GameKey.MouseLeft);
        }

        private static string[] Words() => Engine.Writing.Where(w => !string.IsNullOrEmpty(w.Text)).Select(w => w.Text).ToArray();

        /// <summary>
        /// In a match that runs: Escape opens the settings, and from then on nothing is an order until they are closed, the press that closes them included. A new key counts at
        /// once, the old one no longer, and the next start of the game knows it.
        /// </summary>
        [Test]
        public void Settings_in_a_real_match()
        {
            JoinRealMatch();
            HeroState me = host.World.Heroes[0];
            Vec2 stands = me.Position;
            Press(GameKey.Escape);
            Assert.IsTrue(Settings.IsShown);
            CollectionAssert.Contains(Words(), "Settings");
            var view = UnityEngine.Object.FindAnyObjectByType<Camera>();
            Mouse.current.position.Value = new Vector2(view.pixelRect.width * 0.95f, view.pixelRect.height * 0.5f);
            foreach (GameKey key in new[] { GameKey.Q, GameKey.W, GameKey.E, GameKey.B, GameKey.S, GameKey.F, GameKey.MouseRight, GameKey.Digit1 }) Press(key, 5);
            Play(60);
            Assert.AreEqual((stands, false, false), (me.Position, me.Cast.HasValue, me.RecallStartTick.HasValue));
            Assert.IsTrue(me.Abilities.Take(3).All(a => a.NextChargeTick == 0), "nothing was cast");

            Click(SettingsPlaces.Key(GameAction.Q, 0));
            Press(GameKey.C);
            Assert.AreEqual(GameKey.C, screen.Settings.Keys.Of(GameAction.Q, 0));
            Press(GameKey.Escape);
            Assert.IsFalse(Settings.IsShown);
            Play(20);
            Assert.AreEqual(stands, me.Position);
            Press(GameKey.Q, 30);
            Assert.IsFalse(me.Cast.HasValue, "the old key");
            Press(GameKey.C, 30);
            Assert.AreEqual(AbilitySlot.Q, me.Cast?.Slot);
            CollectionAssert.Contains(Words(), "C", "it stands on the button too");
            CollectionAssert.DoesNotContain(Words(), "Q");
            Assert.AreEqual(0, screen.Session.Client.Own.Faults);

            GameSettings tomorrow = new SettingsFile(new SettingsDisk(Application.persistentDataPath)).Load();
            Assert.AreEqual((GameKey.C, 0), (tomorrow.Keys.Of(GameAction.Q, 0), tomorrow.Notes.Count));
        }

        /// <summary>The shop of the same match, on keys of his own: it buys at the real server, Escape closes it first, and under the settings nothing is bought.</summary>
        [Test]
        public void Shop_and_settings_in_a_real_match()
        {
            Vec2 home = default;
            JoinRealMatch(world => home = world.Heroes[0].Position);
            HeroState me = host.World.Heroes[0];
            me.Position = home;
            Play(60);
            ShopWindow shop = screen.Windows.OfType<ShopScreen>().Single().Window;
            screen.Settings.Keys.Set(GameAction.Shop, 0, GameKey.M, out _);
            screen.Settings.Keys.Set(GameAction.BuyNext, 0, GameKey.N, out _);
            Press(GameKey.P);
            Assert.IsFalse(shop.IsShown, "the old key");
            Press(GameKey.M);
            Assert.IsTrue(shop.IsShown);
            CollectionAssert.IsSubsetOf(new[] { "N", "Take back   Z" }, Words());
            Press(GameKey.V, 60);
            Assert.IsTrue(me.Bag.IsEmpty, "the old key");

            Press(GameKey.Escape);
            Assert.AreEqual((false, false), (shop.IsShown, Settings.IsShown));
            Press(GameKey.Escape);
            Assert.IsTrue(Settings.IsShown);
            Press(GameKey.N, 60);
            Press(GameKey.M, 60);
            Assert.IsTrue(me.Bag.IsEmpty && !shop.IsShown, "he is in the settings");
            Press(GameKey.Escape);
            Press(GameKey.N, 60);
            Assert.IsFalse(me.Bag.IsEmpty);
            Assert.AreEqual(me.Bag.SpentGold, screen.Session.Client.State.Newest.Match.Bag.SpentGold);
        }

        /// <summary>
        /// With rooms around the match there is still one owner of Escape and one set of settings: the shop closes first, then comes the menu, and a key that is changed from there
        /// counts in the match behind it.
        /// </summary>
        [Test]
        public void With_a_room_around_it()
        {
            Engine.Clear();
            var rig = new LobbyRig();
            try
            {
                screen = rig.Duel;
                Assert.IsFalse(screen.Windows.Any(w => w is SettingsScreen));
                Assert.AreSame(rig.Window.Below, screen.Windows[0]);
                Assert.AreSame(rig.Window, screen.Windows[screen.Windows.Count - 1]);
                Assert.IsTrue(screen.Windows.Any(w => w is ShopScreen));
                Assert.AreSame(screen.Settings, rig.Settings.Settings);
                rig.Settings.Open();
                rig.Settings.Settings.Keys.Set(GameAction.Q, 0, GameKey.C, out _);
                rig.Press(Key.Escape);
                Assert.IsFalse(rig.Settings.IsShown);
                Assert.AreEqual(GameKey.C, DuelControls.Keys.Of(GameAction.Q, 0));
            }
            finally
            {
                rig.Close();
            }
        }

        /// <summary>Whoever claims the Smith and opens the settings lets go of him, although his finger stays on F.</summary>
        [Test]
        public void Who_opens_the_settings_lets_go_of_the_Smith()
        {
            Join();
            KeyReader.ButtonOf(GameKey.F).isPressed = true;
            Press(GameKey.F, 6);
            CollectionAssert.Contains(server.Orders.Select(o => o.Verb), Verb.Claim);
            CollectionAssert.DoesNotContain(server.Orders.Select(o => o.Verb), Verb.LetGo);
            Press(GameKey.Escape, 6);
            CollectionAssert.Contains(server.Orders.Select(o => o.Verb), Verb.LetGo);
            int claims = server.Orders.Count(o => o.Verb == Verb.Claim);
            Press(GameKey.Escape, 6);
            Assert.AreEqual(claims, server.Orders.Count(o => o.Verb == Verb.Claim), "he has to press again");
        }

        // ---- Escape ----------------------------------------------------------------------------------------------------------------------

        /// <summary>One press closes one thing, the uppermost first. Only when nothing is open it opens the settings.</summary>
        [Test]
        public void Escape_closes_the_uppermost_and_opens_the_settings_last()
        {
            var made = new MadeUpShop();
            var shop = new ShopScreen(() => made);
            screen.Windows.RemoveAll(w => w is ShopScreen);
            screen.Windows.Insert(1, shop);
            Join();
            Press(GameKey.P);
            Assert.IsTrue(shop.Window.IsShown);
            Press(GameKey.Escape);
            Assert.AreEqual((false, false), (shop.Window.IsShown, Settings.IsShown));
            Press(GameKey.Escape);
            Assert.AreEqual((false, true), (shop.Window.IsShown, Settings.IsShown));
            Press(GameKey.P);
            Assert.IsFalse(shop.Window.IsShown, "the keys of the shop are asleep");
            // A key that waits takes the wish back first.
            Click(SettingsPlaces.Key(GameAction.W, 1));
            Assert.IsNotNull(Settings.Catching);
            Press(GameKey.Escape);
            Assert.IsTrue(Settings.IsShown && Settings.Catching == null);
            Press(GameKey.Escape);
            Assert.IsFalse(Settings.IsShown);
            Play(5);
            Assert.IsFalse(Settings.IsShown);
        }

        /// <summary>Tab turns the page in there. The table of all six is not for this press, and no enemy lights up under the mouse.</summary>
        [Test]
        public void Nothing_shines_through()
        {
            server = new FakeServer { Match = FakeServer.Units() };
            screen.Join(() => server, 0);
            Engine.Frame();
            server.GiveSeat(0, FakeServer.Three((0, SeatHolder.Player, "Jo")));
            for (int tick = 100; tick < 112; tick += 2)
            {
                server.Show(tick, FakeServer.Six(FakeServer.Hero(1, 0, 0), FakeServer.Hero(4, 3_000, 0)));
                Play(2);
            }
            Vector3 at = Camera.main.WorldToScreenPoint(new Vector3(screen.Poses.Single(p => p.EntityId == 4).Position.X, 0f, 0f));
            Mouse.current.position.Value = new Vector2(at.x, at.y);
            Play(1);
            Assert.AreEqual(4, screen.Match.PointedAt);
            int before = Words().Length;
            KeyReader.ButtonOf(GameKey.Tab).isPressed = true;
            Play(1);
            Assert.Greater(Words().Length, before + 5, "the table");
            KeyReader.ButtonOf(GameKey.Tab).isPressed = false;
            Press(GameKey.Escape);
            Assert.AreEqual(EntityIds.None, screen.Match.PointedAt);
            int page = Words().Length;
            KeyReader.ButtonOf(GameKey.Tab).isPressed = true;
            Press(GameKey.Tab);
            Assert.AreEqual(SettingPage.Fight, Settings.Page);
            Press(GameKey.PageUp);
            Assert.AreEqual((SettingPage.Keys, page), (Settings.Page, Words().Length), "Tab is still down");
        }

        // ---- the choice ------------------------------------------------------------------------------------------------------------------

        /// <summary>The two cards have keys of their own in the settings, they stand on the cards, and the same two send the rams of a claim.</summary>
        [Test]
        public void The_choice_has_its_own_keys()
        {
            var specs = new MadeUpSpecs();
            screen.Windows.Insert(1, new SpecWindow(specs));
            screen.Settings.Keys.Set(GameAction.ChooseRight, 0, GameKey.K, out _);
            Join();
            specs.GoTo(ChoiceClock.OpenTick(ChoiceTier.Branch));
            Show(ChoiceClock.OpenTick(ChoiceTier.Branch));
            Play(60);
            CollectionAssert.IsSubsetOf(new[] { "1", "K", "Press 1 or K" }, Words());
            Press(GameKey.Digit2);
            Assert.IsEmpty(specs.Asked);
            // Under the settings it is only a letter.
            Press(GameKey.Escape);
            Press(GameKey.K);
            Press(GameKey.Escape);
            Assert.IsEmpty(specs.Asked);
            // During a claim they belong to the rams.
            specs.AreKeysTaken = true;
            Play(60);
            Press(GameKey.K);
            Assert.IsEmpty(specs.Asked);
            specs.AreKeysTaken = false;
            Play(60);
            Press(GameKey.K);
            CollectionAssert.AreEqual(new[] { ChoiceSide.Right }, specs.Asked);
        }

        /// <summary>Whatever key somebody takes, it fits on a button in the fight, and no two look alike.</summary>
        [Test]
        public void Every_key_has_a_short_name()
        {
            string[] names = ((GameKey[])Enum.GetValues(typeof(GameKey))).Where(k => k != GameKey.None && KeyNames.WhyNot(k) == null).Select(KeyNames.ShortOf).ToArray();
            CollectionAssert.AllItemsAreUnique(names);
            Assert.IsTrue(names.All(n => n.Length >= 1 && n.Length <= 3), string.Join(" ", names));
        }

        /// <summary>Every action has its line on the page, and nothing lies on anything else.</summary>
        [Test]
        public void All_keys_fit_on_the_page()
        {
            Rect[] places = ActionInfo.All.SelectMany(a => new[] { SettingsPlaces.ActionName(a.Action), SettingsPlaces.Key(a.Action, 0), SettingsPlaces.Key(a.Action, 1) })
                .Concat(((ActionGroup[])Enum.GetValues(typeof(ActionGroup))).Select(SettingsPlaces.GroupHead)).Append(SettingsPlaces.Help).Append(SettingsPlaces.Preset(0)).ToArray();
            for (int i = 0; i < places.Length; i++)
                for (int j = 0; j < i; j++) Assert.IsFalse(places[i].xMin < places[j].xMax && places[j].xMin < places[i].xMax && places[i].yMin < places[j].yMax && places[j].yMin < places[i].yMax, $"{places[i]} and {places[j]}");
        }
    }
}
