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
            Application.isFocused = true;
            KeyReader.ButtonOf(GameKey.Q).displayName = "";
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
            int heard = AudioSource.Played.Count;
            Press(GameKey.M);
            Assert.IsTrue(shop.IsShown);
            Assert.AreEqual(heard + 1, AudioSource.Played.Count, "one hears it open");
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
            KeyReader.ButtonOf(GameKey.Q).wasPressedThisFrame = true;
            Press(GameKey.Escape);
            Assert.AreEqual((false, true), (shop.Window.IsShown, Settings.IsShown));
            Play(5);
            Assert.IsEmpty(server.Orders, "Q went down together with the press that opened the settings");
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

        /// <summary>What lies over the settings has the keys and the mouse, whatever is open below.</summary>
        [Test]
        public void A_window_above_the_settings()
        {
            Join();
            Press(GameKey.Escape);
            var above = new Greedy();
            screen.Windows.Add(above);
            Press(GameKey.Escape);
            Click(SettingsPlaces.Page(2));
            Assert.AreEqual((true, SettingPage.Keys), (Settings.IsShown, Settings.Page));
            screen.Windows.Remove(above);
            Press(GameKey.Escape);
            Assert.IsFalse(Settings.IsShown);
        }

        private sealed class Greedy : IGameWindow
        {
            public void Update(Camera view, float now) { }
            public void Filter(ref DuelButtons pressed, Camera view) => pressed = new DuelButtons();
            public void Draw(HudPen pen, Camera view) { }
            public void Forget() { }
        }

        /// <summary>The arrows reach the last line of the page, wherever new actions come.</summary>
        [Test]
        public void Up_from_the_bottom_to_the_last_key()
        {
            Join();
            Press(GameKey.Escape);
            Press(GameKey.UpArrow);
            Assert.AreEqual(SettingsSpotKind.Done, Settings.Focus.Kind);
            Press(GameKey.UpArrow);
            Assert.IsTrue(Settings.Focus.Is(SettingsSpotKind.Key, (int)GameAction.ChooseRight));
            Press(GameKey.DownArrow);
            Press(GameKey.LeftArrow);
            Assert.AreEqual(SettingsSpotKind.Reset, Settings.Focus.Kind);
            Press(GameKey.UpArrow);
            Assert.IsTrue(Settings.Focus.Is(SettingsSpotKind.Key, (int)GameAction.Sell), "the last one on the left");
        }

        // ---- the keys --------------------------------------------------------------------------------------------------------------------

        /// <summary>Every action that the match reads, on another key: the new one counts, the usual one no longer.</summary>
        [Test]
        public void Every_action_goes_by_its_own_key()
        {
            Join();
            var view = UnityEngine.Object.FindAnyObjectByType<Camera>();
            Mouse.current.position.Value = view.pixelRect.center;
            var reads = new (GameAction Action, GameKey Usual, Func<DuelButtons, bool> Is)[]
            {
                (GameAction.Move, GameKey.MouseRight, p => p.RightClick), (GameAction.Stop, GameKey.S, p => p.Stop), (GameAction.Hold, GameKey.H, p => p.Hold),
                (GameAction.Q, GameKey.Q, p => p.Q), (GameAction.W, GameKey.W, p => p.W), (GameAction.E, GameKey.E, p => p.E), (GameAction.R, GameKey.R, p => p.R),
                (GameAction.Recall, GameKey.B, p => p.Recall), (GameAction.Interact, GameKey.F, p => p.Claim),
                (GameAction.ChooseLeft, GameKey.Digit1, p => p.Choice == ChoiceSide.Left && p.Lane == SmithLane.Upper),
                (GameAction.ChooseRight, GameKey.Digit2, p => p.Choice == ChoiceSide.Right && p.Lane == SmithLane.Lower),
                (GameAction.Shop, GameKey.P, _ => DuelControls.IsPressed(GameAction.Shop)), (GameAction.BuyNext, GameKey.V, _ => DuelControls.IsPressed(GameAction.BuyNext)),
                (GameAction.TakeBack, GameKey.Z, _ => DuelControls.IsPressed(GameAction.TakeBack)), (GameAction.Sell, GameKey.X, _ => DuelControls.IsPressed(GameAction.Sell)),
            };
            GameKey NewOf(int i) => i < 12 ? GameKey.F1 + i : GameKey.Numpad0 + i;
            for (int i = 0; i < reads.Length; i++) screen.Settings.Keys.Set(reads[i].Action, 0, NewOf(i), out _, ClashAnswer.Swap);
            for (int i = 0; i < reads.Length; i++)
            {
                Assert.IsFalse(IsRead(reads[i].Usual, reads[i].Is), $"{reads[i].Action} on its usual key");
                Assert.IsTrue(IsRead(NewOf(i), reads[i].Is), $"{reads[i].Action} on its new key");
            }

            // Those that count for as long as they are held.
            screen.Settings.Keys.Set(GameAction.Table, 0, GameKey.Home, out _);
            screen.Settings.Keys.Clear(GameAction.Table, 1);
            Assert.IsFalse(IsHeld(GameKey.F, () => DuelControls.Read(view).HoldsClaim) || IsHeld(GameKey.Tab, DuelControls.IsTableHeld) || IsHeld(GameKey.O, DuelControls.IsTableHeld));
            Assert.IsTrue(IsHeld(NewOf(8), () => DuelControls.Read(view).HoldsClaim) && IsHeld(GameKey.Home, DuelControls.IsTableHeld));

            // The press that brings the window to the front is an order too, whichever it is.
            Assert.IsFalse(IsOrderOnFocus(GameKey.MouseRight));
            Assert.IsTrue(IsOrderOnFocus(NewOf(0)));

            bool IsRead(GameKey key, Func<DuelButtons, bool> what)
            {
                Play(1);
                KeyReader.ButtonOf(key).wasPressedThisFrame = true;
                bool found = what(DuelControls.Read(view));
                KeyReader.ButtonOf(key).wasPressedThisFrame = false;
                return found;
            }

            bool IsHeld(GameKey key, Func<bool> what)
            {
                Play(1);
                KeyReader.ButtonOf(key).isPressed = true;
                bool found = what();
                KeyReader.ButtonOf(key).isPressed = false;
                return found;
            }

            bool IsOrderOnFocus(GameKey key)
            {
                Application.isFocused = false;
                Play(3);
                KeyReader.ButtonOf(key).isPressed = true;
                Application.isFocused = true;
                int before = server.Orders.Count;
                Play(6);
                KeyReader.ButtonOf(key).isPressed = false;
                return server.Orders.Count > before;
            }
        }

        /// <summary>In the search of the shop every letter is a letter, whatever the game has on it: O is the table too, S stops, and here B walks. Tab stays the table.</summary>
        [Test]
        public void Letters_in_the_search_are_no_keys()
        {
            var shop = OpenMadeUpShop(() => screen.Settings.Keys.Set(GameAction.Move, 1, GameKey.B, out _, ClashAnswer.Swap));
            DrawnBox search = Engine.Writing.First(w => w.Text != null && w.Text.StartsWith("Search", StringComparison.OrdinalIgnoreCase));
            Mouse.current.position.Value = new Vector2(search.Place.center.x, Screen.height - search.Place.center.y);
            Press(GameKey.MouseLeft);
            Assert.IsTrue(shop.Window.IsTyping);
            Mouse.current.position.Value = new Vector2(20f, 500f); // beside the shop
            foreach (GameKey letter in new[] { GameKey.B, GameKey.O, GameKey.O, GameKey.T, GameKey.S })
            {
                KeyReader.ButtonOf(letter).isPressed = true;
                Keyboard.current.Type(letter.ToString().ToLowerInvariant());
                Press(letter);
                Assert.IsFalse(shop.Window.IsAside, $"{letter}");
                KeyReader.ButtonOf(letter).isPressed = false;
                Play(1);
            }
            Assert.AreEqual((true, "boots"), (shop.Window.IsTyping, shop.Window.Search.ToLowerInvariant()));
            Play(10);
            Assert.IsEmpty(server.Orders);
            KeyReader.ButtonOf(GameKey.Tab).isPressed = true;
            Play(1);
            Assert.IsTrue(shop.Window.IsAside);
        }

        /// <summary>Whoever casts Q with the right button buys with it in the shop, and casts beside it.</summary>
        [Test]
        public void A_button_of_the_mouse_over_the_shop()
        {
            OpenMadeUpShop(() => screen.Settings.Keys.Set(GameAction.Q, 0, GameKey.MouseRight, out _, ClashAnswer.Swap));
            Rect picture = UnityEngine.Object.FindAnyObjectByType<Camera>().pixelRect;
            Mouse.current.position.Value = new Vector2(picture.center.x, picture.yMax - 300f);
            Press(GameKey.MouseRight, 6);
            Assert.IsEmpty(server.Orders);
            Mouse.current.position.Value = new Vector2(20f, 500f);
            Press(GameKey.MouseRight, 6);
            Assert.AreEqual(Verb.CastQ, server.Orders.Last().Verb);
        }

        private ShopScreen OpenMadeUpShop(Action before)
        {
            var made = new MadeUpShop();
            var shop = new ShopScreen(() => made);
            screen.Windows.RemoveAll(w => w is ShopScreen);
            screen.Windows.Insert(1, shop);
            before();
            Join();
            Press(GameKey.P);
            Assert.IsTrue(shop.Window.IsShown);
            return shop;
        }

        /// <summary>A file from before the choice existed, where 1 is on something else: he is told, and nothing of his is taken away.</summary>
        [Test]
        public void An_old_file_without_the_choice()
        {
            GameSettings old = SettingsText.Read("version 1\nkey.stop = Digit1\nend");
            Assert.AreEqual((GameAction.Stop, false, true), (old.Keys.ActionOf(GameKey.Digit1), old.Keys.HasKey(GameAction.ChooseLeft), old.Keys.HasKey(GameAction.ChooseRight)));
            CollectionAssert.AreEqual(new[] { "Left choice is new and has no key: 1 is on Stop" }, old.Notes);
            Assert.IsEmpty(SettingsText.Read("version 1\nend").Notes);
        }

        // ---- one set of settings ---------------------------------------------------------------------------------------------------------

        /// <summary>A change counts in the match while the window is still open, is there after the next start, and also when the game closes in the same moment.</summary>
        [Test]
        public void A_change_counts_now_and_after_a_restart()
        {
            Join();
            screen.Sounds.Click(Sound.Buy);
            Play(1);
            AudioSource voice = AudioSource.Played.Last().Source;
            float before = voice.volume;
            Assert.Greater(before, 0f);
            Press(GameKey.Escape);
            Click(SettingsPlaces.Page((int)SettingPage.Sound));
            Click(SettingsPlaces.Less(SettingId.Master));
            Assert.AreEqual(75, screen.Settings[SettingId.Master]);
            Assert.AreEqual(before * 75f / 80f, voice.volume, 0.001f, "heard while the window is open");
            screen.Settings.Set(SettingId.HitsBack, 0);

            OpenGameAgain();
            Assert.AreEqual((75, false), (screen.Settings[SettingId.Master], screen.Settings.IsOn(SettingId.HitsBack)));
            Assert.AreEqual(AttackMoveMode.Click, new GameSettings().AttackMoveMode, "as in League, until he wants it otherwise");
        }

        private void OpenGameAgain()
        {
            Engine.Clear();
            UnityEngine.SceneManagement.SceneManager.LoadSceneAsync("Boot");
            Engine.Frame();
            screen = UnityEngine.Object.FindAnyObjectByType<DuelScreen>();
        }

        /// <summary>He may plug in another keyboard while he is in another window.</summary>
        [Test]
        public void The_names_of_another_keyboard()
        {
            Join();
            for (int tick = 102; tick < 110; tick += 2) Show(tick);
            CollectionAssert.Contains(Words(), "Q");
            Application.isFocused = false;
            Play(3);
            KeyReader.ButtonOf(GameKey.Q).displayName = "a";
            Application.isFocused = true;
            Play(2);
            CollectionAssert.Contains(Words(), "A");
            CollectionAssert.DoesNotContain(Words(), "Q");
        }

        /// <summary>Who walks with another key still buys with the right button. As long as he walks with it, a window above the shop can take it.</summary>
        [Test]
        public void The_right_button_in_the_shop()
        {
            var right = new ShopButtons { RightClick = true };
            Assert.IsFalse(ShopControls.Left(right, new DuelButtons { HasKeys = true }).RightClick);
            Assert.IsTrue(ShopControls.Left(right, new DuelButtons { HasKeys = true, RightClick = true }).RightClick);
            DuelControls.Keys.Set(GameAction.Move, 0, GameKey.MouseBack, out _);
            Assert.IsTrue(ShopControls.Left(right, new DuelButtons { HasKeys = true }).RightClick);
            Assert.IsFalse(ShopControls.Left(right, new DuelButtons()).RightClick);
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
            var heard = new System.Collections.Generic.List<Sound>();
            screen.Windows.Insert(1, new SpecWindow(specs) { Heard = heard.Add });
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
            // The open shop has the numbers for itself.
            var made = new MadeUpShop();
            var shop = new ShopScreen(() => made);
            screen.Windows.RemoveAll(w => w is ShopScreen);
            screen.Windows.Insert(2, shop);
            Press(GameKey.P);
            Press(GameKey.K);
            Assert.IsTrue(shop.Window.IsShown);
            Assert.IsEmpty(specs.Asked);
            Press(GameKey.Escape);
            // During a claim they belong to the rams.
            server.Smith = SmithClaimedBy(1);
            Show(ChoiceClock.OpenTick(ChoiceTier.Branch) + 2);
            specs.AreKeysTaken = true;
            Play(60);
            Press(GameKey.K, 6);
            Assert.IsEmpty(specs.Asked);
            Assert.AreEqual((Verb.PingLane, (int)SmithLane.Lower), (server.Orders.Last().Verb, server.Orders.Last().TargetId));
            specs.AreKeysTaken = false;
            Play(60);
            Press(GameKey.K);
            CollectionAssert.AreEqual(new[] { ChoiceSide.Right }, specs.Asked);
            CollectionAssert.AreEqual(new[] { Sound.Choose }, heard);
        }

        private static SmithSnapshot SmithClaimedBy(int hero) => new SmithSnapshot(true, 2, null, null, new[] { new SmithClaimSnapshot(hero, 3_600, null) }, null, null);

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
                for (int j = 0; j < i; j++) Assert.IsFalse(places[i].x < places[j].xMax && places[j].x < places[i].xMax && places[i].y < places[j].yMax && places[j].y < places[i].yMax, $"{places[i]} and {places[j]}");
        }
    }
}
