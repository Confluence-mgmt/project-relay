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
    /// <summary>T-111, only in the cloud: the whole screen has one look, and the fight in the middle stays free.</summary>
    public class ScreenLookTests
    {
        private const int Me = 1;
        private DuelScreen screen;
        private FakeServer server;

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
            PlayersFiles.Forget();
            Keyboard.current.tabKey.isPressed = false;
            Mouse.current.position.Value = default;
            Screen.SetResolution(1920, 1080, FullScreenMode.Windowed);
        }

        private void Join(MatchSnapshot match)
        {
            server = new FakeServer { Match = match };
            screen.Join(() => server, 0);
            Engine.Frame();
            server.GiveSeat(0, FakeServer.Three());
        }

        // Everything at once: overtime, dead ones, all timers, six news, a recall, a stun and a word to the player.
        private void Fill(bool isDead)
        {
            var timers = Enumerable.Range(21, 6).Select(id => new CampTimerSnapshot(id, id % 2 == 0 ? CampTimerKind.Standing : CampTimerKind.Returns, id % 2 == 0 ? 0 : 30_000)).ToArray();
            MatchSnapshot plain = FakeServer.Units();
            Join(new MatchSnapshot(1_234, new MatchPhase(MatchStatus.Overtime, Team.Red, 30), timers, isDead ? new[] { new HeroReturn(Me, 27_600), new HeroReturn(5, 27_300) } : new[] { new HeroReturn(5, 27_300) }, plain.Units));
            server.Mine = FakeServer.Own(me =>
            {
                me.Statuses = new[] { new Status(StatusKind.Stun, 4, 0, 27_050) };
                me.Shields = new[] { new Shield(200, 27_100) };
                me.Gain(18_450);
            });
            server.Show(26_998, FakeServer.Six(FakeServer.Hero(Me, 0, 0, hp: isDead ? 0 : 900, recall: isDead ? (int?)null : 26_900)));
            for (int i = 0; i < MatchPanel.MostNews; i++) server.Announce(26_998, MatchEventKind.HeroFell, 5, 2, 27_300);
            server.Announce(26_998, MatchEventKind.GoldEarned, Me, 5, 120);
            server.Show(27_000, FakeServer.Six(FakeServer.Hero(Me, 0, 0, hp: isDead ? 0 : 900, recall: isDead ? (int?)null : 26_900)));
            Engine.Frame();
        }

        private static string[] Words() => Engine.Writing.Where(w => !string.IsNullOrEmpty(w.Text)).Select(w => w.Text).ToArray();

        private static void AssertOurLetters()
        {
            foreach (DrawnBox box in Engine.Writing.Where(w => !string.IsNullOrEmpty(w.Text)))
            {
                Assert.IsTrue(box.Font != null && box.Font.StartsWith("Interface/"), $"{box.Text} is written with {box.Font ?? "Unity's own letters"}");
                Assert.GreaterOrEqual(box.Size, 10, box.Text);
            }
        }

        [Test]
        public void Everything_is_there_once_and_in_our_letters()
        {
            AssertOurLetters();
            CollectionAssert.Contains(Words(), "Project Relay");
            Fill(false);
            AssertOurLetters();
            string[] words = Words();
            foreach (string expected in new[] { "15:00", "1234 gold", "+120", "Level 1, 56 to go", "2 gates", "there", "900 / 1200   + 200 shield", "BLUE Braum Bot took RED Braum Bot down, back in 11 s", "Hundred Fists" })
                CollectionAssert.Contains(words, expected, string.Join(" | ", words));
            Assert.IsTrue(words.Any(w => w.StartsWith("OVERTIME: RED holds the ring")) && words.Any(w => w.StartsWith("STUNNED")) && words.Any(w => w.StartsWith("RECALL")));
            Assert.AreEqual(1, words.Count(w => w == "15:00"), "one clock");

            // 44.5 of the way from 140 to 240. With the highest level there is no way left.
            Assert.AreEqual(0.445f, screen.Match.Panel.LevelPart, 0.001f);
            Assert.IsTrue(Engine.Writing.Any(w => w.Text == null && w.Color.Equals(Look.Brass) && w.Place.height == 8f && Mathf.Abs(w.Place.width - 496f * 0.445f) < 0.5f));
            server.Mine = FakeServer.Own(me => me.RaiseTo(StatTable.MostLevel));
            server.Show(27_002, FakeServer.Six());
            Engine.Frame();
            Assert.AreEqual((0, 1f), (screen.Match.Panel.LevelMissing, screen.Match.Panel.LevelPart));
        }

        /// <summary>By light first: ready is bright, on cooldown there is a number and a cover, and what cannot be used now is dark with a line through its letter.</summary>
        [Test]
        public void A_button_says_whether_it_can_be_pressed()
        {
            Join(FakeServer.Units());
            Color Key(string key) => Engine.Writing.First(w => w.Text == key && w.Place.y > Screen.height / 2f).Color;
            void Show(int tick, Action<HeroState> change)
            {
                server.Mine = FakeServer.Own(change);
                server.Show(tick, FakeServer.Six(FakeServer.Hero(Me, 0, 0)));
                Engine.Frame();
            }
            Show(100, null);
            Assert.AreEqual(Look.Parchment, Key("Q"));
            Assert.IsFalse(Engine.Writing.Any(w => w.Text == null && w.Color.Equals(Look.Cover)));

            Show(102, me => me.Abilities[0] = new AbilityState(0, 102 + 60, 102 + 60));
            CollectionAssert.Contains(Words(), "2");
            DrawnBox cover = Engine.Writing.Single(w => w.Text == null && w.Color.Equals(Look.Cover));
            Assert.AreEqual(screen.Session.Own.Buttons[0].WaitPart * 76f, cover.Place.height, 0.5f);

            Show(104, me => me.Statuses = new[] { new Status(StatusKind.Stun, 4, 0, 200) });
            foreach (string key in new[] { "Q", "W", "E", "R" }) Assert.AreEqual(Look.Dim, Key(key), key);
            Assert.AreEqual(4, Engine.Writing.Count(w => w.Text == null && w.Color.Equals(Look.Red) && w.Place.width == 44f));

            Show(106, null);
            Assert.AreEqual(Look.Parchment, Key("Q"));
        }

        /// <summary>What the rules let him do lights up: to leave a block that is held (ruling R116), and to act after a perfect block (ruling R72).</summary>
        [TestCase(0, AbilitySlot.W, false, true)]
        [TestCase(0, AbilitySlot.Q, false, false)]
        [TestCase(0, AbilitySlot.E, false, false)]
        [TestCase(0, AbilitySlot.E, true, false)] // a dash that was stopped holds him to its end
        [TestCase(1, AbilitySlot.W, true, true)]
        [TestCase(1, AbilitySlot.E, true, false)]
        public void A_cast_that_lets_him_go_darkens_nothing(int seat, AbilitySlot running, bool isStopped, bool isFree)
        {
            server = new FakeServer { Match = FakeServer.Units() };
            screen.Join(() => server, seat);
            Engine.Frame();
            server.GiveSeat(seat, FakeServer.Three());
            HeroDef kit = null;
            for (int i = 0; i < 2; i++)
            {
                // The start of a block may still be before its hit, so only what the server says about the cast counts.
                server.Mine = FakeServer.Own(me => me.Cast = i == 0 ? (ActiveCast?)null : new ActiveCast(1, running, 100, me.Facing, isStopped));
                server.Show(100 + 2 * i, FakeServer.Six(FakeServer.Hero(seat + 1, 0, 0)));
                Engine.Frame();
                kit = screen.Session.Own.Kit;
            }
            Assert.AreEqual(seat == 0 ? HeroKind.Jinwoo : HeroKind.Braum, HeroKit.KindOf(kit));
            foreach (SkillButton button in screen.Session.Own.Buttons)
            {
                if (button.IsMissing) continue;
                Assert.AreEqual(button.Slot != running && !isFree, button.IsHeld, $"{button.Slot}");
                if (!button.IsReady) continue;
                Color letter = Engine.Writing.First(w => w.Text == button.Slot.ToString() && w.Place.y > Screen.height / 2f).Color;
                Assert.AreEqual(button.IsHeld ? Look.Dim : Look.Parchment, letter, $"{button.Slot}");
            }
            Assert.AreEqual(screen.Session.Own.Buttons.Count(b => b.IsHeld && b.IsReady && !b.IsMissing), Engine.Writing.Count(w => w.Text == null && w.Color.Equals(Look.Red) && w.Place.width == 44f));
        }

        // The ground of the button with this name on it: its first plate.
        private static Color GroundOf(string name)
        {
            Vector2 at = Engine.Writing.Last(w => w.Text == name).Place.center;
            return Engine.Writing.First(w => w.Text == null && Mathf.Abs(w.Place.width - 118f) < 0.5f && Mathf.Abs(w.Place.height - 76f) < 0.5f && w.Place.Contains(at)).Color;
        }

        private void ShowQ(int tick, bool isReady)
        {
            server.Mine = isReady ? FakeServer.Own() : FakeServer.Own(me => me.Abilities[0] = new AbilityState(0, 300, 300));
            server.Show(tick, FakeServer.Six(FakeServer.Hero(Me, 0, 0)));
            Engine.Frame();
        }

        /// <summary>Back again, it flashes once and then is as bright as any other.</summary>
        [Test]
        public void A_skill_that_is_back_flashes_once()
        {
            Join(FakeServer.Units());
            ShowQ(100, true);
            Assert.AreEqual(Look.Lit, GroundOf("Hundred Fists"), "it was never away");
            ShowQ(102, false);
            Assert.AreEqual(Look.Hollow, GroundOf("Hundred Fists"));
            ShowQ(300, true);
            Color first = GroundOf("Hundred Fists");
            Assert.Greater(first.r, Look.Lit.r + 0.4f);
            Assert.AreEqual(Look.Lit, GroundOf("Phantom Step"));
            for (int i = 0; i < 12; i++) Engine.Frame();
            Assert.That(GroundOf("Hundred Fists").r, Is.InRange(Look.Lit.r + 0.05f, first.r - 0.05f), "it fades");
            for (int i = 0; i < 120; i++) Engine.Frame();
            Assert.AreEqual(Look.Lit, GroundOf("Hundred Fists"));
        }

        /// <summary>A button pressed or cast at the very end does not light up in the next match, and one that was away then does not flash there.</summary>
        [Test]
        public void The_console_forgets_the_match_before()
        {
            Join(FakeServer.Units());
            ShowQ(100, true);
            Keyboard.current.eKey.wasPressedThisFrame = true;
            server.Happen(100, 5, Me, 0, SimEventKind.CastStarted, (int)AbilitySlot.W);
            ShowQ(102, false);
            Assert.AreNotEqual(Look.Lit, GroundOf("Phantom Step"));
            Assert.AreNotEqual(Look.Lit, GroundOf("Perfect Counter"));

            Join(FakeServer.Units());
            ShowQ(2, true);
            foreach (string name in new[] { "Hundred Fists", "Perfect Counter", "Phantom Step" }) Assert.AreEqual(Look.Lit, GroundOf(name), name);
        }

        /// <summary>The health bar has bigger letters than anything said over it, what holds him is a small sign on it, and how to play fades away.</summary>
        [Test]
        public void Health_is_louder_than_words()
        {
            Fill(false);
            DrawnBox health = Engine.Writing.Last(w => w.Text == "900 / 1200   + 200 shield"), said = Engine.Writing.Last(w => w.Text == DuelText.WelcomeToMatch(Team.Blue)), sign = Engine.Writing.Single(w => w.Text != null && w.Text.StartsWith("STUNNED"));
            Assert.Greater(health.Size, said.Size);
            Assert.Greater(said.Size, sign.Size);
            Assert.Less(sign.Place.width, 140f);
            Assert.That(health.Place.y - sign.Place.yMax, Is.InRange(1f, 20f));
            Assert.AreEqual(health.Place.x, sign.Place.x, 0.5f);

            Join(FakeServer.Units());
            float Hint(int tick)
            {
                server.Show(tick, FakeServer.Six(FakeServer.Hero(Me, 0, 0)));
                for (int i = 0; i < 400; i++) Engine.Frame(); // the welcome is over
                server.Show(tick + 2, FakeServer.Six(FakeServer.Hero(Me, 0, 0)));
                Engine.Frame();
                return Engine.Writing.Where(w => w.Text != null && w.Text.StartsWith("Right click")).Select(w => w.Color.a).DefaultIfEmpty(0f).Max();
            }
            Assert.AreEqual(1f, Hint(300));
            Assert.That(Hint(1_738), Is.InRange(0.4f, 0.6f));
            Assert.AreEqual(0f, Hint(1_800));
        }

        /// <summary>Sixteen wide letters end before the score bar, and over a hero before they are three times as wide as his bar.</summary>
        [Test]
        public void Long_names_end_in_time()
        {
            Join(FakeServer.Units());
            const string wide = "WWWWWWWWWWWWWWWW";
            server.Change(FakeServer.Three((1, SeatHolder.Player, wide), (4, SeatHolder.Player, wide)));
            server.Show(100, FakeServer.Six(FakeServer.Hero(Me, 0, 0), FakeServer.Hero(2, 4_000, 0)));
            server.Announce(100, MatchEventKind.HeroFell, 5, 2, 400);
            Engine.Frame();
            DrawnBox[] cut = Engine.Writing.Where(w => w.Text != null && w.Text.Contains("…")).ToArray();
            float bar = Engine.Writing.Single(w => w.Text == "00:03").Place.x;
            Assert.IsTrue(cut.Any(w => w.Text.EndsWith("  1200")) && cut.Any(w => w.Text.StartsWith(wide)));
            foreach (DrawnBox line in cut)
            {
                float width = line.Text.Sum(c => c == 'W' ? 1.01f : 0.62f) * line.Size;
                Assert.LessOrEqual(width, line.Place.width + 1f, line.Text);
                if (line.Text.StartsWith(wide)) Assert.Less(line.Place.x + width, bar);
            }
        }

        private sealed class Watched : IGameWindow
        {
            public readonly System.Collections.Generic.List<string> Calls = new System.Collections.Generic.List<string>();
            public int DrawnAt;
            public Action<DuelButtons> Sees = _ => { };
            public bool TakesAll;

            public void Update(Camera view, float now) => Calls.Add("update");

            public void Filter(ref DuelButtons pressed, Camera view)
            {
                Calls.Add("filter");
                Sees(pressed);
                if (TakesAll) pressed = new DuelButtons();
                pressed.Q = pressed.RightClick = false;
            }

            public void Draw(HudPen pen, Camera view)
            {
                Calls.Add("draw");
                DrawnAt = Engine.Writing.Count;
            }

            public void Forget() => Calls.Add("forget");
        }

        /// <summary>What the shop and the settings need: asked first, what is theirs is no order, drawn last, and over the title and the end too.</summary>
        [Test]
        public void A_window_over_the_game()
        {
            var window = new Watched();
            screen.Windows.Add(window);
            Engine.Frame();
            CollectionAssert.AreEqual(new[] { "update", "filter", "draw" }, window.Calls, "over the title");
            Join(FakeServer.Units());
            CollectionAssert.Contains(window.Calls, "forget");
            server.Show(100, FakeServer.Six(FakeServer.Hero(Me, 0, 0)));
            Engine.Frame();
            window.Calls.Clear();
            Keyboard.current.qKey.wasPressedThisFrame = true;
            Mouse.current.position.Value = new Vector2(700f, 500f);
            Mouse.current.rightButton.wasPressedThisFrame = true;
            Engine.Frame();
            CollectionAssert.AreEqual(new[] { "update", "filter", "draw" }, window.Calls);
            Assert.AreEqual(Engine.Writing.Count, window.DrawnAt, "nothing comes over it");
            for (int i = 0; i < 6; i++) Engine.Frame();
            Assert.IsEmpty(server.Orders);
            server.Finish(MatchOutcome.BlueWins, 102);
            Engine.Frame();
            Assert.AreEqual(Engine.Writing.Count, window.DrawnAt);
        }

        /// <summary>The uppermost is asked first, and what it takes, the lower one does not see.</summary>
        [Test]
        public void The_uppermost_window_is_asked_first()
        {
            var asked = new System.Collections.Generic.List<string>();
            var lower = new Watched { Sees = b => asked.Add($"lower {b.W} {b.LeftClick}") };
            var upper = new Watched { Sees = b => asked.Add($"upper {b.W} {b.LeftClick}"), TakesAll = true };
            screen.Windows.Add(lower);
            screen.Windows.Add(upper);
            Join(FakeServer.Units());
            server.Show(100, FakeServer.Six(FakeServer.Hero(Me, 0, 0)));
            Engine.Frame();
            asked.Clear();
            Keyboard.current.wKey.wasPressedThisFrame = true;
            Mouse.current.leftButton.wasPressedThisFrame = true;
            Engine.Frame();
            CollectionAssert.AreEqual(new[] { "upper True True", "lower False False" }, asked);
            Assert.Greater(upper.DrawnAt, 0);
            Assert.AreEqual(upper.DrawnAt, lower.DrawnAt, "and it is drawn last");
        }

        /// <summary>A click or Enter that is meant for a window begins no new match under it.</summary>
        [TestCase(true)]
        [TestCase(false)]
        public void Play_again_waits_behind_a_window(bool byKey)
        {
            int joined = 0;
            screen.Join(() =>
            {
                joined++;
                return server = new FakeServer { Match = FakeServer.Units() };
            }, 0);
            Engine.Frame();
            server.GiveSeat(0, FakeServer.Three());
            server.Show(100, FakeServer.Six());
            Engine.Frame();
            server.Finish(MatchOutcome.BlueWins, 102);
            Engine.Frame();
            var window = new Watched { TakesAll = true };
            screen.Windows.Add(window);
            Press();
            Assert.AreEqual(1, joined);
            window.TakesAll = false;
            Press();
            Assert.AreEqual(2, joined);

            void Press()
            {
                Rect button = Engine.Writing.Single(w => w.Text == "Play again").Place;
                Mouse.current.position.Value = new Vector2(button.center.x, Screen.height - button.center.y);
                if (byKey) Keyboard.current.enterKey.wasPressedThisFrame = true;
                else Mouse.current.leftButton.wasPressedThisFrame = true;
                Engine.Frame();
            }
        }

        [TestCase(false, 0)]
        [TestCase(true, 3)]
        public void The_title_waits_behind_a_window(bool isRed, int seat)
        {
            Func<int, IChannel> network = MatchNetwork.ConnectLocal;
            MatchNetwork.ConnectLocal = _ => server = new FakeServer();
            try
            {
                var window = new Watched { TakesAll = true };
                screen.Windows.Add(window);
                Press();
                Assert.IsNull(screen.Session);
                window.TakesAll = false;
                Press();
                Assert.IsNotNull(screen.Session);
                Engine.Frame();
                CollectionAssert.AreEqual(SeatToken.For(seat).ToArray(), server.Joined.Token.ToArray());
            }
            finally
            {
                MatchNetwork.ConnectLocal = network;
            }

            void Press()
            {
                (isRed ? Keyboard.current.digit2Key : Keyboard.current.digit1Key).wasPressedThisFrame = true;
                Engine.Frame();
            }
        }

        /// <summary>Side by side in every window: the console and the small map below, the news and the score bar above. Letters of 10 pixels count with their real width.</summary>
        [TestCase(1920, 1080, 80)]
        [TestCase(1920, 1080, 100)]
        [TestCase(1920, 1080, 115)]
        [TestCase(1920, 1080, 130)]
        [TestCase(1280, 720, 80)]
        [TestCase(1280, 720, 100)]
        [TestCase(1280, 720, 115)]
        [TestCase(1280, 720, 130)]
        [TestCase(1024, 768, 80)]
        [TestCase(1024, 768, 100)]
        [TestCase(1024, 768, 115)]
        [TestCase(1024, 768, 130)]
        [TestCase(1067, 600, 80)]
        [TestCase(1067, 600, 100)]
        [TestCase(1067, 600, 115)]
        [TestCase(1067, 600, 130)]
        [TestCase(960, 540, 80)]
        [TestCase(960, 540, 100)]
        [TestCase(960, 540, 115)]
        [TestCase(960, 540, 130)]
        public void Nothing_lies_on_the_small_map_or_the_score(int width, int height, int percent)
        {
            Screen.SetResolution(width, height, FullScreenMode.Windowed);
            screen.Settings.Set(SettingId.InterfaceSize, percent);
            Engine.Frame();
            Fill(false);
            float unit = Mathf.Min(width / 1920f, height / 1080f) * percent / 100f;
            int console = Engine.Writing.FindLastIndex(w => w.Text == null && w.Color.Equals(Look.Ink) && Mathf.Abs(w.Place.height - 146f * unit) < 0.5f);
            int bar = Engine.Writing.FindLastIndex(w => w.Text == null && w.Color.Equals(Look.Ink) && Mathf.Abs(w.Place.height - 52f * unit) < 0.5f);
            Assert.That(console, Is.InRange(0, bar - 1));
            Rect map = Minimap.Place(Camera.main), score = Engine.Writing[bar].Place;
            CollectionAssert.Contains(Words(), unit < 0.66f ? "56 to go" : "Level 1, 56 to go");
            for (int i = console; i < bar; i++)
            {
                DrawnBox box = Engine.Writing[i];
                if (box.Color.a > 0f) Assert.GreaterOrEqual(box.Text == null ? box.Place.x : 0f, 0f, $"{box.Place} leaves the window");
                if (box.Text != "" && box.Color.a > 0f && box.Place.yMax > map.y) Assert.LessOrEqual(End(box), map.x - 3f * unit + 0.01f, $"{box.Text ?? "a plate"} at {box.Place}, the map is at {map}");
            }
            DrawnBox[] news = Engine.Writing.Where(w => w.Text != null && w.Text.Contains(" took ")).ToArray();
            Assert.GreaterOrEqual(news.Length, MatchPanel.MostNews);
            foreach (DrawnBox line in news) Assert.LessOrEqual(End(line), score.x, line.Text);

            // What is written may be wider than its place. In Inter a letter of these lines takes at most 0.51 of its size on average.
            float End(DrawnBox box) => box.Text == null ? box.Place.xMax : box.Side == TextAnchor.MiddleLeft ? box.Place.x + Wide(box) : box.Place.center.x + Wide(box) / 2f;
            float Wide(DrawnBox box) => 0.52f * box.Size * box.Text.Length;
        }

        /// <summary>He and 6 m of ground around him. Bars and numbers over the heroes themselves belong to the picture, and Tab is asked for.</summary>
        [TestCase(1920, 1080, false)]
        [TestCase(1280, 720, false)]
        [TestCase(3440, 1440, false)]
        [TestCase(1024, 768, false)]
        [TestCase(1067, 600, false)]
        [TestCase(960, 540, false)]
        [TestCase(1920, 1080, true)]
        [TestCase(1280, 720, true)]
        [TestCase(3440, 1440, true)]
        [TestCase(1024, 768, true)]
        [TestCase(1067, 600, true)]
        [TestCase(960, 540, true)]
        public void The_middle_is_free(int width, int height, bool isDead)
        {
            Screen.SetResolution(width, height, FullScreenMode.Windowed);
            Engine.Frame();
            Fill(isDead);
            Vector2 low = HudPen.OnScreen(Camera.main, new MapPoint(-6f, -6f), 0f), high = HudPen.OnScreen(Camera.main, new MapPoint(6f, 6f), 0f);
            Vector2 head = HudPen.OnScreen(Camera.main, new MapPoint(0f, 0f), 2.75f);
            float unit = height / 1080f;
            int looked = 0;
            foreach (DrawnBox box in Engine.Writing)
            {
                if (box.Text == "" || box.Color.a == 0f) continue;
                Rect at = box.Place;
                bool isOverHisHead = Mathf.Abs(at.center.x - head.x) < 100f * unit && at.yMax < head.y + 20f * unit && at.y > head.y - 50f * unit;
                // Heroes who are far away have their bars out there too.
                if (at.xMax < 0f || at.x > width || at.yMax < 0f || at.y > height) continue;
                looked++;
                if (isOverHisHead) continue;
                Assert.IsFalse(at.x < high.x && at.xMax > low.x && at.y < low.y && at.yMax > high.y, $"{box.Text ?? "a plate"} at {at}, free is {low} to {high}");
                Assert.IsTrue(at.x >= -0.5f && at.y >= -0.5f && at.xMax <= width + 0.5f && at.yMax <= height + 0.5f, $"{box.Text ?? "a plate"} at {at} leaves the window");
            }
            Assert.Greater(looked, 70);
        }

        /// <summary>How well the own hero was guessed is only for us, and one has to ask for it.</summary>
        [Test]
        public void Nothing_for_builders()
        {
            Assert.IsFalse(LaunchOptions.Read(new[] { LaunchOptions.SeatArgument, "0" }).IsTesting);
            Assert.IsTrue(LaunchOptions.Read(new[] { LaunchOptions.TestArgument }).IsTesting);
            foreach (bool isTesting in new[] { false, true })
            {
                screen.IsTesting = isTesting;
                Fill(false);
                Assert.AreEqual(isTesting, Words().Any(w => w.StartsWith("own hero:")));
                Assert.IsFalse(Words().Any(w => w.Contains("Connected")));
            }
        }

        /// <summary>Otherwise every test that counts bytes is red once in a while, also when nothing is made: see the project file.</summary>
        [Test]
        public void Nothing_collects_beside_a_test() => Assert.AreEqual(System.Runtime.GCLatencyMode.Batch, System.Runtime.GCSettings.LatencyMode);

        [Test]
        public void A_full_screen_makes_nothing_new()
        {
            Join(FakeServer.Units());
            long Measure(bool isStunned)
            {
                server.Mine = isStunned ? FakeServer.Own(me => me.Statuses = new[] { new Status(StatusKind.Stun, 4, 0, 30_000), new Status(StatusKind.Slow, 4, 2_000, 30_000) }) : FakeServer.Own();
                server.Show((screen.Session.Client.State.Newest?.Tick ?? 98) + 2, FakeServer.Six(FakeServer.Hero(Me, 0, 0)));
                // The own hero is guessed ahead for so many ticks, two frames each, and a tick of the rules makes about 2 KB. With only as many frames the
                // last of them sometimes fell into the measuring. Here only the screen is measured.
                for (int i = 0; i < 3 * Relay.Client.OwnHero.MaxAheadTicks; i++) Engine.Frame();
                Assert.AreEqual(isStunned ? 2 : 0, screen.Session.Own.Effects.Count);
                long before = GC.GetAllocatedBytesForCurrentThread();
                for (int i = 0; i < 40; i++) Engine.Frame();
                return (GC.GetAllocatedBytesForCurrentThread() - before) / 40;
            }
            Measure(true);
            long quiet = Measure(false), busy = Measure(true);
            Assert.LessOrEqual(busy, quiet + 64, $"{quiet} bytes, and {busy} with two effects");
        }
    }
}
