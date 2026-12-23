using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading;
using NUnit.Framework;
using Relay.Client;
using Relay.Content;
using Relay.DevNet;
using Relay.Game.TestKit;
using Relay.Protocol;
using Relay.Server;
using Relay.Sim;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityStandIns;
using OwnHero = Relay.Client.OwnHero; // the bots have one too

namespace Relay.Game.Tests
{
    /// <summary>Only in the cloud, as <see cref="WindowTests"/>: what the window of a whole match draws, writes and costs.</summary>
    public class MatchWindowTests
    {
        private const int Me = 1, Fang = 21, Shell = 22, RedUpperGate = 15;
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
        }

        [TearDown]
        public void CloseGame()
        {
            Engine.Clear();
            // Or the next test begins with the cursor where this one left it.
            Mouse.current.position.Value = default;
            Mouse.current.rightButton.isPressed = false;
            Application.isFocused = true;
        }

        private void Join()
        {
            server = new FakeServer();
            screen.Join(() => server, 0);
            Engine.Frame();
            server.GiveSeat(0);
        }

        private void Show(int tick, params UnitSnapshot[] others)
        {
            server.Match = FakeServer.Units(others: others);
            server.Show(tick, FakeServer.Six(FakeServer.Hero(Me, 0, 0)));
            Engine.Frame();
        }

        private static string[] Words() => Engine.Writing.Where(w => w.Text != null).Select(w => w.Text).ToArray();

        private static int Count(string mesh) => Engine.Shapes.Count(s => s.Mesh == mesh);

        private static float Width(DrawnShape s) => (s.Place.MultiplyPoint3x4(new Vector3(1f, 0f, 0f)) - s.Place.MultiplyPoint3x4(default)).magnitude;

        // The place in the window where this point of the ground is.
        private static Vector2 On(float x, float y)
        {
            Vector3 at = Camera.main.WorldToScreenPoint(new Vector3(x, 0f, y));
            return new Vector2(at.x, at.y);
        }

        private static void RightClick(Vector2 at)
        {
            Mouse.current.position.Value = at;
            Mouse.current.rightButton.wasPressedThisFrame = true;
            Engine.Frame();
        }

        [Test]
        public void Units_and_attacks() => Engine.Run(new MatchScreenTests().Units_and_attacks());

        [Test]
        public void Three_heroes() => Engine.Run(new MatchScreenTests().Three_heroes());

        [Test]
        public void What_the_match_says() => Engine.Run(new MatchScreenTests().What_the_match_says());

        [Test]
        public void A_slam_circle_is_as_wide_as_it_hits_and_goes_with_the_attack()
        {
            Join();
            Show(100, FakeServer.Camp(Shell, 5_000, 0, CampMode.Fighting, hp: 1_000, attack: new UnitAttack(EntityIds.None, 118)));
            DrawnShape edge = Engine.Shapes.Single(s => s.Mesh == "Slam Edge");
            Assert.AreEqual(CampNumbers.Of(CampKind.Shell).ReachMm / 1000f, Width(edge), 0.001f);
            Assert.AreEqual(5f, edge.Place.MultiplyPoint3x4(default).x, 0.001f);
            Assert.AreEqual(7, Count("Bar"));
            Assert.Less(Engine.Shapes.Single(s => s.Mesh == "Shell").Color.a, 1.01f);

            // It gives up: no circle, no bar, and one can see through it.
            Show(102, FakeServer.Camp(Shell, 5_000, 0, CampMode.Returning, hp: 1_000));
            Assert.AreEqual(0, Count("Slam Edge") + Count("Slam"));
            Assert.AreEqual(6, Count("Bar"));
            Assert.Less(Engine.Shapes.Single(s => s.Mesh == "Shell").Color.a, 0.5f);

            Show(104);
            Assert.AreEqual(6, Count("Bar"));
            Assert.AreEqual(0, Count("Shell"));
        }

        /// <summary>The camp is drawn in the past, but the circle is where it hits, from the first moment. And it is over with its tick, whatever comes.</summary>
        [Test]
        public void A_slam_circle_is_at_its_place_at_once_and_never_late()
        {
            Join();
            Show(100, FakeServer.Camp(Shell, 5_000, 0, CampMode.Fighting));
            Show(102, FakeServer.Camp(Shell, 5_200, 0, CampMode.Fighting));
            Show(104, FakeServer.Camp(Shell, 5_400, 0, CampMode.Fighting, attack: new UnitAttack(EntityIds.None, 108)));
            Assert.AreEqual(5.4f, Engine.Shapes.Single(s => s.Mesh == "Slam Edge").Place.MultiplyPoint3x4(default).x, 0.001f);
            Assert.Less(Engine.Shapes.Single(s => s.Mesh == "Shell").Place.MultiplyPoint3x4(default).x, 5.3f);
            // Nothing more arrives.
            for (int i = 0; i < 40; i++) Engine.Frame();
            Assert.Greater(screen.Session.Picture.Now, 108);
            Assert.AreEqual(0, Count("Slam Edge") + Count("Slam"));
        }

        [Test]
        public void Bars_say_the_newest_hp()
        {
            Join();
            Show(100, FakeServer.Minion(101, Team.Red, 3_000, 0, hp: 90));
            float whole = Engine.Shapes.Where(s => s.Mesh == "Bar Back").Min(Width), life = Engine.Shapes.Where(s => s.Mesh == "Bar").Min(Width);
            Assert.AreEqual(90f / LaneNumbers.Of(UnitKind.MeleeMinion).MaxHp, life / (whole - 0.08f), 0.01f);
            Assert.AreEqual(1, Count("Melee Minion"));
            Assert.AreEqual(1, Count("Red Unit"));
        }

        [Test]
        public void A_gate_that_aims_at_me_shows_it()
        {
            Join();
            UnitSnapshot Gate(UnitAttack? attack) => new UnitSnapshot(RedUpperGate, UnitKind.Gate, Team.Red, new Vec2(46_000, 26_000), Direction.From(new Vec2(-1, 0)), 3_000 * 8 / 10, attack);
            server.Match = FakeServer.Units(others: Gate(new UnitAttack(Me, 104)));
            server.Show(100, FakeServer.Six(FakeServer.Hero(Me, 40_000, 26_000)));
            Engine.Frame();
            Assert.AreEqual(6f, (Engine.Shapes.Single(s => s.Mesh == "Aim").Place.MultiplyPoint3x4(new Vector3(0f, 0f, 1f)) - new Vector3(46f, 0.04f, 26f)).magnitude, 0.01f);
            server.Match = FakeServer.Units(others: Gate(null));
            server.Show(106, FakeServer.Six(FakeServer.Hero(Me, 40_000, 26_000)));
            int frames = 0;
            while (Count("Bolt") == 0 && frames++ < 30) Engine.Frame();
            Assert.AreEqual(1, Count("Bolt"));
            Assert.AreEqual(0, Count("Aim"));
            for (int i = 0; i < 40; i++) Engine.Frame();
            Assert.AreEqual(0, Count("Bolt"));
        }

        [Test]
        public void The_right_click_attacks_units_and_the_small_map_only_walks()
        {
            Join();
            Show(100, FakeServer.Minion(101, Team.Red, 5_000, 2_000), FakeServer.Minion(102, Team.Blue, -5_000, 2_000));
            RightClick(On(5f, 2f));
            for (int i = 0; i < 4; i++) Engine.Frame();
            Assert.AreEqual((Verb.AttackTarget, 101), (server.Orders.Last().Verb, server.Orders.Last().TargetId));
            Assert.IsTrue(Engine.Shapes.Any(s => s.Mesh == "Mark" && Mathf.Abs(s.Place.MultiplyPoint3x4(default).x - 5f) < 0.01f));
            RightClick(On(-5f, 2f));
            for (int i = 0; i < 4; i++) Engine.Frame();
            Assert.AreEqual(Verb.Move, server.Orders.Last().Verb);

            // The red upper gate on the small map: a way to go and nothing to attack.
            Rect map = Minimap.Place(Camera.main);
            RightClick(new Vector2(map.x + map.width * (46f + 72f) / 144f, Screen.height - (map.y + map.height * (40f - 26f) / 80f)));
            for (int i = 0; i < 4; i++) Engine.Frame();
            CommandIntent far = server.Orders.Last();
            Assert.AreEqual(Verb.Move, far.Verb);
            Assert.AreEqual(46_000, far.AimXMm, 300);
            Assert.AreEqual(26_000, far.AimYMm, 300);
        }

        /// <summary>What lies under the small map in the big picture is not clicked on.</summary>
        [Test]
        public void A_click_on_the_small_map_is_one_order()
        {
            Join();
            Show(100);
            Rect map = Minimap.Place(Camera.main);
            var at = new Vector2(map.center.x, Screen.height - map.center.y);
            MapPoint under = DuelControls.GroundUnder(Camera.main, at);
            Show(102, FakeServer.Minion(101, Team.Red, (int)(under.X * 1000), (int)(under.Y * 1000)));
            for (int i = 0; i < 12; i++) Engine.Frame();
            Assert.AreEqual(101, DuelInput.EnemyAt(screen.Poses, Team.Blue, under, screen.Match.Units));
            RightClick(at);
            Assert.AreEqual(0, Count("Target"));
            Assert.AreEqual(1, Count("Mark"), "one place to walk to, and nobody to attack");
            for (int i = 0; i < 8; i++) Engine.Frame();
            Assert.AreEqual(Verb.Move, server.Orders.Single().Verb);
        }

        /// <summary>A, a ring under the cursor, and the click: in the world and on the small map. Every new connection hears that he hits back.</summary>
        [Test]
        public void Attack_move_by_key_and_on_the_small_map()
        {
            Join();
            Show(100);
            for (int i = 0; i < 6; i++) Engine.Frame();
            screen.Settings.Set(SettingId.AttackMoveMode, (int)AttackMoveMode.Click);
            Rect map = Minimap.Place(Camera.main);
            var onMap = new Vector2(map.center.x, Screen.height - map.center.y);
            foreach (Vector2 at in new[] { On(4f, 2f), onMap })
            {
                int before = server.Orders.Count;
                Mouse.current.position.Value = at;
                Keyboard.current.aKey.wasPressedThisFrame = true;
                Engine.Frame();
                Assert.IsTrue(screen.AttackKey.IsArmed);
                Assert.AreEqual(1, Count("Mark"), "the ring");
                Mouse.current.leftButton.wasPressedThisFrame = true;
                for (int i = 0; i < 6; i++) Engine.Frame();
                Assert.AreEqual(before + 1, server.Orders.Count);
                Assert.AreEqual(Verb.AttackMove, server.Orders.Last().Verb);
                Assert.IsFalse(screen.AttackKey.IsArmed);
                for (int i = 0; i < 90; i++) Engine.Frame();
            }
            Assert.IsTrue(Minimap.TryRead(Camera.main, onMap, out MapPoint far));
            Assert.AreEqual(far.ToMap(), new Vec2(server.Orders[1].AimXMm, server.Orders[1].AimYMm));

            Keyboard.current.leftShiftKey.isPressed = true;
            Mouse.current.position.Value = On(4f, 2f);
            Mouse.current.rightButton.wasPressedThisFrame = true;
            for (int i = 0; i < 6; i++) Engine.Frame();
            Keyboard.current.leftShiftKey.isPressed = false;
            Assert.AreEqual((3, Verb.AttackMove), (server.Orders.Count, server.Orders.Last().Verb));
        }

        /// <summary>The setting for A: at once towards the mouse, or only after a click. A change counts at once, also in the middle of a match.</summary>
        [Test]
        public void The_setting_for_attack_move()
        {
            Join();
            Show(100);
            Mouse.current.position.Value = On(4f, 2f);
            int Press()
            {
                int before = server.Orders.Count;
                Keyboard.current.aKey.wasPressedThisFrame = true;
                for (int i = 0; i < 6; i++) Engine.Frame();
                return server.Orders.Count - before;
            }

            screen.Settings.Set(SettingId.AttackMoveMode, (int)AttackMoveMode.Quick);
            Assert.AreEqual(1, Press());
            Assert.AreEqual(Verb.AttackMove, server.Orders.Single().Verb);
            Assert.IsFalse(screen.AttackKey.IsArmed);
            screen.Settings.Set(SettingId.AttackMoveMode, (int)AttackMoveMode.Click);
            Assert.AreEqual(0, Press());
            Assert.IsTrue(screen.AttackKey.IsArmed);
        }

        /// <summary>The setting for hitting back goes to the server: at the start of each match, and when it changes. It is no order.</summary>
        [TestCase(true)]
        [TestCase(false)]
        public void The_setting_for_hitting_back(bool isOn)
        {
            screen.Settings.Set(SettingId.HitsBack, isOn ? 1 : 0);
            for (int match = 0; match < 2; match++)
            {
                Join();
                Assert.IsNull(server.HitsBack);
                Show(100);
                for (int i = 0; i < 6; i++) Engine.Frame();
                Assert.AreEqual(isOn, server.HitsBack.Value);
            }
            screen.Settings.Set(SettingId.HitsBack, isOn ? 0 : 1);
            for (int i = 0; i < 6; i++) Engine.Frame();
            Assert.AreEqual(!isOn, server.HitsBack.Value);
            Assert.IsEmpty(server.Orders);
        }

        /// <summary>Down and up within one frame, on the small map and in the world, also when it is the very first click of all.</summary>
        [TestCase(true)]
        [TestCase(false)]
        public void A_very_quick_click_counts(bool isFirst)
        {
            Mouse.current.rightButton.BeNew();
            if (isFirst) Application.isFocused = false; // the window opens behind another one
            Join();
            Show(100);
            Show(102);
            Application.isFocused = true;
            Rect map = Minimap.Place(Camera.main);
            foreach (Vector2 at in new[] { new Vector2(map.center.x, Screen.height - map.center.y), On(4f, 2f) })
            {
                int before = server.Orders.Count;
                Mouse.current.position.Value = at;
                Mouse.current.rightButton.Tap();
                for (int i = 0; i < 6; i++) Engine.Frame();
                Assert.AreEqual(before + 1, server.Orders.Count);
                Assert.AreEqual(Verb.Move, server.Orders.Last().Verb);
            }
        }

        /// <summary>The click that brings the window back is an order, once. What is pressed while another window has the focus is none.</summary>
        [Test]
        public void The_click_that_brings_the_window_back_counts()
        {
            Join();
            Show(100);
            Rect map = Minimap.Place(Camera.main);
            Mouse.current.position.Value = new Vector2(map.center.x, Screen.height - map.center.y);
            Application.isFocused = false;
            for (int i = 0; i < 5; i++) Engine.Frame();
            Mouse.current.rightButton.Tap();
            Keyboard.current.sKey.wasPressedThisFrame = true;
            for (int i = 0; i < 5; i++) Engine.Frame();
            Application.isFocused = true;
            for (int i = 0; i < 5; i++) Engine.Frame();
            Assert.IsEmpty(server.Orders, "that was for the other window");

            Application.isFocused = false;
            for (int i = 0; i < 5; i++) Engine.Frame();
            // Down on the last frame without the focus, and held for some more, as a finger does.
            Mouse.current.rightButton.wasPressedThisFrame = true;
            Mouse.current.rightButton.isPressed = true;
            Engine.Frame();
            Application.isFocused = true;
            for (int i = 0; i < 10; i++) Engine.Frame();
            Mouse.current.rightButton.isPressed = false;
            for (int i = 0; i < 10; i++) Engine.Frame();
            Assert.AreEqual(Verb.Move, server.Orders.Single().Verb);
        }

        /// <summary>North is up, and nobody is on it who is dead.</summary>
        [Test]
        public void The_small_map_shows_the_living_where_they_are()
        {
            Join();
            server.Match = FakeServer.Units(others: new[] { FakeServer.Minion(101, Team.Red, 20_000, 30_000), FakeServer.Minion(102, Team.Red, 20_000, -10_000, hp: 0) });
            server.Show(100, FakeServer.Six(FakeServer.Hero(Me, -30_000, -20_000), FakeServer.Hero(4, 30_000, 10_000, hp: 0)));
            Engine.Frame();
            Rect map = Minimap.Place(Camera.main);
            Assert.AreEqual(1, Dots(20f, 30f));
            Assert.AreEqual(0, Dots(20f, -30f));
            Assert.AreEqual(0, Dots(20f, -10f), "a dead minion");
            Assert.AreEqual(2, Dots(-30f, -20f), "the own hero and its rim");
            Assert.AreEqual(0, Dots(-30f, 20f));
            Assert.AreEqual(0, Dots(30f, 10f), "a dead hero");

            int Dots(float x, float y) => Engine.Writing.Count(w => w.Text == null && w.Place.width < 20f && w.Place.height > 1f
                && Mathf.Abs(w.Place.center.x - (map.x + (x + 72f) / 144f * map.width)) < 0.5f && Mathf.Abs(w.Place.center.y - (map.y + (40f - y) / 80f * map.height)) < 0.5f);
        }

        /// <summary>One white ring, on exactly the one that a click attacks.</summary>
        [Test]
        public void Whoever_a_click_would_hit_stands_out()
        {
            Join();
            var units = new[] { FakeServer.Minion(101, Team.Red, 5_000, 2_000), FakeServer.Minion(102, Team.Red, 5_600, 2_000), FakeServer.Minion(103, Team.Blue, -5_000, 2_000) };
            Show(100, units);
            foreach (float x in new[] { 4.9f, 5.2f, 5.4f, 5.7f })
            {
                Mouse.current.position.Value = On(x, 2f);
                Engine.Frame();
                int expected = x < 5.3f ? 101 : 102;
                Assert.AreEqual(expected, screen.Match.PointedAt);
                Assert.AreEqual(expected == 101 ? 5f : 5.6f, Engine.Shapes.Single(s => s.Mesh == "Target").Place.MultiplyPoint3x4(default).x, 0.001f);
                Assert.AreEqual(1, Engine.Shapes.Count(s => s.Mesh == "Bar Back" && s.Color.Equals(Color.white)));
                RightClick(On(x, 2f));
                for (int i = 0; i < 4; i++) Engine.Frame();
                Assert.AreEqual(expected, server.Orders.Last().TargetId);
            }
            Mouse.current.position.Value = On(-5f, 2f);
            Engine.Frame();
            Assert.AreEqual(0, Count("Target"), "a friend");
        }

        [Test]
        public void A_core_is_closed_until_a_gate_falls()
        {
            Join();
            server.Match = FakeServer.Units();
            server.Show(100, FakeServer.Six(FakeServer.Hero(Me, 58_000, 5_000)));
            Engine.Frame();
            Assert.AreEqual(2, Count("Closed Core"));
            RightClick(On(62f, 0f));
            CollectionAssert.Contains(Words(), DuelText.CoreIsClosed);
            server.Match = FakeServer.Units(others: new UnitSnapshot(RedUpperGate, UnitKind.Gate, Team.Red, new Vec2(46_000, 26_000), Direction.From(new Vec2(-1, 0)), 0));
            server.Show(102, FakeServer.Six(FakeServer.Hero(Me, 58_000, 5_000)));
            for (int i = 0; i < 180; i++) Engine.Frame();
            Assert.AreEqual(1, Count("Closed Core"), "blue's own");
            RightClick(On(62f, 0f));
            CollectionAssert.DoesNotContain(Words(), DuelText.CoreIsClosed);
        }

        /// <summary>It says so once and goes on running, and nobody can join a match without a map.</summary>
        [Test]
        public void A_map_that_cannot_be_made_is_said_once()
        {
            var errors = new List<string>();
            Application.LogCallback note = (text, _, type) => { if (type == LogType.Exception) errors.Add(text); };
            Application.logMessageReceived += note;
            Func<int, IChannel> network = MatchNetwork.ConnectLocal;
            MatchNetwork.ConnectLocal = _ => new FakeServer();
            try
            {
                screen.Load(() => throw new InvalidOperationException("no ways"));
                for (int i = 0; i < 200 && errors.Count == 0; i++)
                {
                    Engine.Frame();
                    Thread.Sleep(5);
                }
                Keyboard.current.digit1Key.wasPressedThisFrame = true;
                for (int i = 0; i < 5; i++) Engine.Frame();
            }
            finally
            {
                Application.logMessageReceived -= note;
                MatchNetwork.ConnectLocal = network;
            }
            StringAssert.Contains("no ways", errors.Single());
            Assert.IsNull(screen.Session);
            Assert.IsTrue(Words().Any(w => w.StartsWith("The map could not be made")));
        }

        [Test]
        public void The_words_of_a_match_are_on_the_screen()
        {
            Join();
            var timers = new[] { new CampTimerSnapshot(21, CampTimerKind.Standing, 0), new CampTimerSnapshot(22, CampTimerKind.Returns, 3_000), new CampTimerSnapshot(23, CampTimerKind.Unknown, 0), new CampTimerSnapshot(24, CampTimerKind.Returns, 2_100) };
            server.Match = FakeServer.Units(200, timers, new[] { new HeroReturn(Me, 1_020), new HeroReturn(5, 960) });
            server.Show(900, FakeServer.Six(FakeServer.Hero(Me, 0, 0, hp: 0)));
            server.Announce(899, MatchEventKind.GoldEarned, Me, 5, 60);
            Engine.Frame();
            string[] words = Words();
            foreach (string expected in new[] { "00:30", "2 gates", "200 gold", "+60", "Level 1, 60 to go", "there", "1:10", "?", "You are back in 4", "4", "2", DuelText.WelcomeToMatch(Team.Blue) })
                CollectionAssert.Contains(words, expected, string.Join(" | ", words));

            // Both of the dead in the row of the six, each at his own place: blue's first and red's second.
            float clock = Engine.Writing.Single(w => w.Text == "00:30").Place.center.x;
            Assert.AreEqual(clock - Engine.Writing.Single(w => w.Text == "4").Place.center.x + 48f, Engine.Writing.Single(w => w.Text == "2").Place.center.x - clock, 1f);

            // Each time under its own side.
            float X(string text) => Engine.Writing.Last(w => w.Text == text).Place.center.x;
            Assert.AreEqual(X("ours"), X("1:10"), 1f);
            Assert.AreEqual(X("theirs"), X("0:40"), 1f);
        }

        // The blue parts of the bars of a recall, big ones first.
        private static float[] Ways() => Engine.Writing.Where(w => w.Text == null && w.Color.Equals(Palette.Recall)).Select(w => w.Place.width).OrderByDescending(w => w).ToArray();

        /// <summary>A big bar for the own one, a small one over everybody who can be seen going home, and both fill with the server's time.</summary>
        [Test]
        public void Everybody_sees_who_goes_home()
        {
            Join();
            server.Match = FakeServer.Units();
            Go(100, null, null);
            Assert.IsEmpty(Ways());
            Go(130, 100, null);
            float[] early = Ways();
            Assert.AreEqual(2, early.Length, "the big one and the one over him");
            Assert.AreEqual(30f / RecallStage.ChannelTicks, early[0] / Whole(early[0]), 0.03f);
            Assert.IsTrue(Words().Any(w => w.StartsWith("RECALL")));
            Go(175, 100, 170);
            float[] later = Ways();
            Assert.AreEqual(3, later.Length);
            Assert.AreEqual(75f / RecallStage.ChannelTicks, later[0] / Whole(later[0]), 0.03f);
            Assert.AreEqual(5f / 75f, later[2] / later[1], 0.03f, "the foe has just begun");
            Go(177, null, 170);
            Assert.AreEqual(1, Ways().Length);
            Assert.IsFalse(Words().Any(w => w.StartsWith("RECALL")));

            void Go(int tick, int? mine, int? his)
            {
                server.Show(tick, FakeServer.Six(FakeServer.Hero(Me, 0, 0, recall: mine), FakeServer.Hero(4, 5_000, 0, recall: his)));
                Engine.Frame();
            }

            // Black, a little wider, and right before it.
            float Whole(float part)
            {
                int at = Engine.Writing.FindIndex(w => w.Text == null && w.Color.Equals(Palette.Recall) && w.Place.width == part);
                return Engine.Writing[at - 1].Place.width - 4f;
            }
        }

        [Test]
        public void The_next_match_has_its_gates_again()
        {
            Join();
            Show(100, new UnitSnapshot(RedUpperGate, UnitKind.Gate, Team.Red, new Vec2(46_000, 26_000), Direction.From(new Vec2(-1, 0)), 0));
            GameObject tower = screen.transform.Find("Gate RedUpper").gameObject;
            Assert.IsFalse(tower.activeSelf);
            Assert.AreEqual(1, Count("Rubble"));
            // The dragon flies through where it stood.
            float Way() => screen.Session.Casts.FreeWay(new MapPoint(40f, 26f), new MapPoint(1f, 0f));
            Assert.Greater(Way(), 7.5f);
            CollectionAssert.Contains(Words(), "1 gate");
            // A shot is in the air when the connection breaks.
            Show(102, FakeServer.Minion(101, Team.Red, 10_000, 0, UnitKind.RangedMinion, attack: new UnitAttack(Me, 107)));
            for (int i = 0; i < 30 && Count("Bolt") == 0; i++) Engine.Frame();
            Assert.AreEqual(1, Count("Bolt"));
            Join();
            Engine.Frame();
            Assert.IsEmpty(screen.Match.Fights.Shots);
            Assert.Greater(screen.Match.Fights.SinceBlow(101, 104), 100);
            Assert.IsTrue(tower.activeSelf);
            Assert.Less(Way(), 4.5f);
            Assert.IsEmpty(screen.Match.Units);
        }

        /// <summary>The options of scripts/play-match.ps1: the map is made while the window goes on, and then a real match runs.</summary>
        [Test]
        public void Against_the_real_server()
        {
            screen = new GameObject("Another").AddComponent<DuelScreen>();
            screen.Open(UnityEngine.Object.FindAnyObjectByType<RelayCamera>(), new Material(new Shader()), LaunchOptions.Read(new[] { LaunchOptions.MapArgument, "full" }));
            var wait = Stopwatch.StartNew();
            while (!screen.IsReady && wait.Elapsed.TotalSeconds < 60)
            {
                Engine.Frame();
                Thread.Sleep(5);
            }
            Assert.IsTrue(screen.IsReady);
            Assert.AreSame(MatchMaps.FullCrossroads.Map, DuelRules.Of(false, true).Map);

            var host = new MatchHost(new MatchSettings { StartPlayers = 1, Map = MatchMaps.FullCrossroads });
            screen.Join(() =>
            {
                var (near, far) = MemoryChannel.CreatePair(new LinkConditions(delayMs: 40, jitterMs: 5), 3);
                host.Add(far);
                return near;
            }, 0);
            Play(60);
            Assert.AreEqual(6, screen.Match.Units.Count(u => EntityIds.IsStructure(u.Id)));
            host.World.Heroes[0].Position = new Vec2(-4_000, 26_000); // the test does not walk for a minute
            Play(60);
            // The first waves meet here after about 15 seconds.
            int target = EntityIds.None, shots = 0, most = 0;
            for (int i = 0; i < 60 * 40; i++)
            {
                host.World.Heroes[0].Hp = host.World.Heroes[0].MaxHp;
                if (i % 20 == 0)
                {
                    UnitPose foe = screen.Match.Units.Where(u => u.CanBeAttackedBy(Team.Blue) && EntityIds.IsMinion(u.Id)).OrderBy(u => (u.Position - Mine()).Length).FirstOrDefault();
                    if (foe.Id != EntityIds.None && foe.Id != target && (foe.Position - Mine()).Length < 8f)
                    {
                        target = foe.Id;
                        Mouse.current.position.Value = On(foe.Position.X, foe.Position.Y);
                        Mouse.current.rightButton.wasPressedThisFrame = true;
                    }
                }
                Play(1);
                shots = Math.Max(shots, screen.Match.Fights.Shots.Count);
                most = Math.Max(most, screen.Match.Units.Count);
            }
            OwnHero own = screen.Session.Client.Own;
            Assert.AreNotEqual(EntityIds.None, target);
            Assert.Greater(host.World.EconomyMemory.GoldOf(0), 20, "he got a last hit");
            Assert.AreEqual(host.World.EconomyMemory.GoldOf(0), screen.Match.Panel.Gold, 1);
            Assert.Greater(shots, 0);
            Assert.GreaterOrEqual(most, 6 + 15);
            Assert.AreEqual(0, own.Faults, DuelText.Corrections(screen.Session));

            // B, and a click ends it. B again, and he is home at once.
            host.World.Heroes[0].Position = new Vec2(-40_000, 0);
            Play(60);
            Press();
            Play(60);
            Assert.IsNotNull(screen.Match.Recall.Channel);
            Assert.AreEqual(1f / 5, screen.Match.Recall.Channel.Value.Done, 0.07f);
            Mouse.current.position.Value = On(Mine().X + 3f, Mine().Y);
            Mouse.current.rightButton.wasPressedThisFrame = true;
            Play(20);
            Assert.IsNull(screen.Match.Recall.Channel);
            CollectionAssert.Contains(Words(), "You moved. Recall stopped.");
            Play(60);
            MapPoint stands = Mine();
            Assert.Greater(stands.X, -39f);
            Press();
            int snaps = own.Snaps;
            for (int i = 0; i < 60 * 6 && Mine().X > -60f; i++)
            {
                Play(1);
                Assert.IsTrue((Mine() - stands).Length < 0.4f || Mine().X < -67f, $"he glides: {Mine().X}");
            }
            Assert.AreEqual(-68f, Mine().X, 0.01f);
            Play(10);
            CollectionAssert.Contains(Words(), "You are home.");
            Assert.AreEqual((0, snaps), (own.Faults, own.Snaps));

            void Press()
            {
                Keyboard.current.bKey.wasPressedThisFrame = true;
                Play(1);
            }
            Assert.LessOrEqual(own.Snaps, 2, DuelText.Corrections(screen.Session));

            void Play(int frames)
            {
                for (; frames > 0; frames--)
                {
                    Engine.Frame();
                    host.Advance((long)(Engine.Seconds * 1000));
                }
            }

            MapPoint Mine() => Interpolation.TryFind(screen.Poses, Me, out HeroPose me) ? me.Position : default;
        }

        /// <summary>
        /// What our part of a frame costs with 80 minions who fight, against the same frame without them. The numbers here are not those of
        /// the PC: that has a graphics card, and Unity's own work comes on top.
        /// </summary>
        [Test]
        public void Eighty_minions_make_nothing_new_on_a_frame()
        {
            (long Bytes, double Milliseconds, int Shapes) Measure(int minions)
            {
                Join();
                var units = Enumerable.Range(0, minions).Select(i => FakeServer.Minion(101 + i, i % 2 == 0 ? Team.Red : Team.Blue, 800 * (i % 10) - 4_000, 700 * (i / 10) - 2_500,
                    i % 3 == 0 ? UnitKind.RangedMinion : UnitKind.MeleeMinion, attack: new UnitAttack(101 + (i + 1) % minions, 104))).ToArray();
                for (int round = 0; round < 40; round++) Show(100 + 2 * round, units.Select(u => new UnitSnapshot(u.Id, u.Kind, u.Team, u.Position, u.Facing, u.Hp, new UnitAttack(u.Attack.Value.TargetId, 104 + 2 * round))).ToArray());
                // Between two snapshots, when everything has been there before.
                for (int i = 0; i < 40; i++) Engine.Frame();
                long before = GC.GetAllocatedBytesForCurrentThread();
                var watch = Stopwatch.StartNew();
                const int frames = 40;
                for (int i = 0; i < frames; i++) Engine.Frame();
                watch.Stop();
                return ((GC.GetAllocatedBytesForCurrentThread() - before) / frames, watch.Elapsed.TotalMilliseconds / frames, Engine.Shapes.Count);
            }

            long before = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 40; i++) Engine.Frame();
            TestContext.Progress.WriteLine($"without a match: {(GC.GetAllocatedBytesForCurrentThread() - before) / 40} bytes, which are the stand-ins and the title");
            Measure(80);
            var none = Measure(0);
            var many = Measure(80);
            server.Show(182, FakeServer.Six().Select(h => FakeServer.Hero(h.EntityId, 1_000 * h.EntityId, 0, recall: 100)).ToArray());
            for (int i = 0; i < 40; i++) Engine.Frame();
            Assert.AreEqual(7, Ways().Length);
            long start = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 40; i++) Engine.Frame();
            // Less is no fault. How much .NET gives out at once is not the same on every run.
            Assert.LessOrEqual((GC.GetAllocatedBytesForCurrentThread() - start) / 40, many.Bytes + 64, "six who go home");
            string about = $"no minions: {none.Bytes} bytes, {none.Milliseconds:0.000} ms, {none.Shapes} shapes. 80 minions: {many.Bytes} bytes, {many.Milliseconds:0.000} ms, {many.Shapes} shapes";
            TestContext.Progress.WriteLine(about);
            Assert.LessOrEqual(many.Bytes, none.Bytes + 64, about);
            Assert.Less(many.Milliseconds, 8, about);
        }
    }
}
