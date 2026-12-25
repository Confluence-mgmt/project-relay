using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Relay.Client;
using Relay.Game.TestKit;
using Relay.Protocol;
using Relay.Sim;
using UnityEngine;
using UnityStandIns;

namespace Relay.Game.Tests
{
    /// <summary>T-147: the console of a running match in the new look. What it says comes from the server as before, only its painter is another one.</summary>
    public class DressedConsoleTests
    {
        private const int Me = 1;
        private readonly List<(Rect Where, string Text, int Pixels)> written = new List<(Rect, string, int)>();
        private DuelScreen screen;
        private Camera view;
        private FakeServer server;

        [TearDown]
        public void Close()
        {
            Engine.Clear();
            PartPen.Watch = null;
            Shader.Broken.Clear();
            Screen.SetResolution(1920, 1080, FullScreenMode.Windowed);
        }

        private void Open(MatchSnapshot match, bool isNew = true, int seat = 0)
        {
            Engine.Clear();
            var camera = new GameObject("Main Camera");
            view = camera.AddComponent<Camera>();
            screen = new GameObject("Duel").AddComponent<DuelScreen>();
            screen.Open(camera.AddComponent<RelayCamera>(), new Material(new Shader()), LaunchOptions.Read(isNew ? new[] { LaunchOptions.LookArgument } : new string[0]));
            screen.ShowBodiesOf(_ => false);
            PartPen.Watch = (where, what, pixels, ink, face, side) => written.Add((where, what, pixels));
            server = new FakeServer { Match = match };
            screen.Join(() => server, seat);
            Frame();
            server.GiveSeat(seat, FakeServer.Three());
        }

        private void Frame()
        {
            written.Clear();
            Engine.Frame();
        }

        private void Show(int tick, int hp = 900, Action<HeroState> mine = null)
        {
            server.Mine = FakeServer.Own(mine);
            server.Show(tick, FakeServer.Six(FakeServer.Hero(Me, 0, 0, hp: hp)));
            Frame();
        }

        private static MatchSnapshot Match(int gold = 1_234) => FakeServer.Units(gold: gold);
        private string[] New() => written.Select(w => w.Text).ToArray();
        private static string[] Old() => Engine.Writing.Where(w => !string.IsNullOrEmpty(w.Text)).Select(w => w.Text).ToArray();
        private ConsoleState State => screen.Console.Dressed;

        private static void Stunned(HeroState me)
        {
            me.Statuses = new[] { new Status(StatusKind.Stun, 4, 0, 200) };
            me.Shields = new[] { new Shield(200, 300) };
        }

        [Test]
        public void It_says_what_the_server_said()
        {
            Open(Match());
            Show(100, mine: Stunned);
            foreach (string expected in new[] { "1,234", "900 / 1200   + 200 shield", "1", "Q", "W", "E", "R" }) CollectionAssert.Contains(New(), expected, string.Join(" | ", New()));
            Assert.AreEqual(1, Engine.Meshes.Count, "one draw");
            CollectionAssert.DoesNotContain(Old(), "1234 gold");
            Assert.AreEqual(1, Old().Count(w => w.StartsWith("STUNNED")), "in words, until there is a picture for it");
            Assert.AreEqual((900f, 1_200f, 200f, false), (State.Hp, State.MaxHp, State.Shield, State.IsDead));
            Assert.AreEqual("portrait-jinwoo", State.Portrait.Name);
            CollectionAssert.AreEqual(new[] { "ability-jinwoo-q", "ability-jinwoo-w", "ability-jinwoo-e", "ability-jinwoo-r" }, State.Buttons.Select(b => b.Icon.Name));
            Assert.IsTrue(State.Buttons.All(b => b.State == ButtonState.Held || b.State == ButtonState.Locked), "nothing goes in a stun");

            Show(102, hp: 0);
            Assert.IsTrue(State.IsDead);
        }

        /// <summary>Not before it was seen in Unity: without the word at the start everything is as it was.</summary>
        [Test]
        public void Nobody_gets_it_unasked()
        {
            Open(Match(), isNew: false);
            Show(100);
            Assert.IsNull(State);
            Assert.AreEqual(0, Engine.Meshes.Count + written.Count);
            CollectionAssert.Contains(Old(), "1234 gold");
        }

        [Test]
        public void A_graphics_card_that_cannot_do_it_keeps_the_old_look()
        {
            Shader.Broken.Add("Interface/RelayPen");
            Open(Match());
            Show(100);
            Assert.IsNull(State);
            CollectionAssert.Contains(Old(), "1234 gold");
        }

        [Test]
        public void Buttons()
        {
            Open(Match());
            void Is(ButtonState expected, int slot) => Assert.AreEqual(expected, State.Buttons[slot].State, $"{(AbilitySlot)slot}");
            Show(100, mine: me => me.Abilities[0] = new AbilityState(0, 160, 160));
            Is(ButtonState.Waiting, 0);
            Is(ButtonState.Ready, 1);
            Assert.Greater(State.Buttons[0].WaitPart, 0f);
            CollectionAssert.Contains(New(), State.Buttons[0].Wait);
            Assert.AreEqual(0f, State.Buttons[0].JustReady);

            // It is there again: a flash that fades.
            Show(160, mine: me => me.Abilities[0] = new AbilityState(1, 160, 160));
            Is(ButtonState.Ready, 0);
            Assert.Greater(State.Buttons[0].JustReady, 0.9f);
            for (int i = 0; i < 60; i++) Frame();
            Assert.AreEqual(0f, State.Buttons[0].JustReady);

            Show(300, mine: me => me.Abilities[3] = new AbilityState(0, 0, 0));
            Is(ButtonState.Locked, 3);
            Assert.IsTrue(New().Any(w => w.StartsWith("Level ")));
        }

        /// <summary>White for what a hit just took, for a moment. What he gets back is not white.</summary>
        [Test]
        public void A_hit_leaves_a_white_part()
        {
            Open(Match());
            Show(100, hp: 1_200);
            Assert.AreEqual(1_200f, State.WasHp, "full, and nothing was taken");
            Show(102, hp: 600);
            Assert.That(State.WasHp, Is.InRange(1_100f, 1_200f));
            float before = State.WasHp;
            Frame();
            Assert.Less(State.WasHp, before);
            for (int i = 0; i < 300; i++) Frame();
            Assert.AreEqual(600f, State.WasHp);
            Show(104, hp: 1_000);
            Assert.AreEqual(1_000f, State.WasHp);
        }

        /// <summary>No gold, no level and no way home, and so none of their signs.</summary>
        [Test]
        public void A_duel()
        {
            Open(null);
            Show(100);
            Assert.IsTrue(State.Gold == null && State.Level == null && !State.IsHomeShown);
            CollectionAssert.DoesNotContain(New(), "P");
            CollectionAssert.DoesNotContain(New(), "B");
            CollectionAssert.Contains(New(), "900 / 1200");
        }

        /// <summary>Braum's abilities are not drawn yet. Then their keys stand there large.</summary>
        [Test]
        public void A_hero_without_pictures()
        {
            Open(Match(), seat: 1);
            Show(100);
            Assert.AreEqual("portrait-braum", State.Portrait.Name);
            Assert.IsTrue(State.Buttons.All(b => b.Icon == null));
            foreach (string key in new[] { "Q", "W", "E", "R" }) Assert.AreEqual(2, New().Count(w => w == key), "large and small");
        }

        /// <summary>The words over it stay over it, and it stays beside the small map.</summary>
        [TestCase(1920, 1080)]
        [TestCase(1280, 720)]
        [TestCase(2560, 1440)]
        [TestCase(3440, 1440)]
        [TestCase(1024, 768)]
        public void Nothing_lies_on_it(int width, int height)
        {
            Screen.SetResolution(width, height, FullScreenMode.Windowed);
            Open(Match());
            Show(100, mine: Stunned);
            Rect area = HudPen.Area(view);
            float scale = DressedConsole.ScaleOf(area);
            Assert.AreEqual(Mathf.Max(area.height / 1080f, height == 720 ? 0.75f : 0f), scale, area.height >= 720f ? 0.001f : 0.1f);
            var console = new Rect(area.center.x - 460f * scale, area.yMax - 184f * scale, 920f * scale, 184f * scale); // without the row for the signs
            Assert.IsTrue(console.x >= area.x);
            Assert.LessOrEqual(console.xMax, Minimap.Place(view).x);
            float signs = Engine.Writing.First(w => w.Text != null && w.Text.StartsWith("STUNNED")).Place.y;
            Assert.AreEqual(area.yMax - DressedConsole.Tall * scale, signs, 0.01f);
            // The status, the small map and his own bar are there too, so this is not about nothing.
            foreach (DrawnBox box in Engine.Writing.Where(w => !string.IsNullOrEmpty(w.Text) && w.Place.width < area.width / 2f && w.Place.x < Minimap.Place(view).x))
                Assert.IsFalse(box.Place.x < console.xMax && box.Place.xMax > console.x && box.Place.yMax > console.y && box.Place.y < console.yMax, $"{box.Text} lies on the console");
            foreach (DrawnBox box in Engine.Writing.Where(w => w.Text != null && w.Text.StartsWith("Right click"))) Assert.LessOrEqual(box.Place.yMax, signs, "the line over it");
            Assert.IsTrue(Engine.Writing.Any(w => w.Text != null && w.Text.StartsWith("Right click")) || Engine.Writing.Any(w => w.Text != null && w.Place.width > area.width / 2f));
            foreach (var (where, text, pixels) in written)
            {
                Assert.GreaterOrEqual(pixels, 10, text);
                Assert.IsTrue(where.x >= area.x && where.xMax <= area.xMax && where.y < area.yMax, text);
            }
        }

        [Test]
        public void The_height_goes_back_with_it()
        {
            Open(Match(), isNew: false);
            float plain = FightConsole.Height;
            Open(Match());
            Show(100);
            Assert.AreEqual(DressedConsole.Tall, FightConsole.Height, 0.01f);
            Engine.Clear();
            Assert.AreEqual(plain, FightConsole.Height);
        }

        [Test]
        public void A_quiet_frame_of_a_match_makes_nothing_new()
        {
            long Measure(bool isNew)
            {
                Open(Match(), isNew);
                Show(100, mine: Stunned);
                PartPen.Watch = null;
                for (int i = 0; i < 4 * Relay.Client.OwnHero.MaxAheadTicks; i++) Engine.Frame();
                long before = GC.GetAllocatedBytesForCurrentThread();
                for (int i = 0; i < 40; i++) Engine.Frame();
                return GC.GetAllocatedBytesForCurrentThread() - before;
            }
            Measure(true);
            long old = Measure(false), dressed = Measure(true);
            TestContext.Progress.WriteLine($"40 quiet frames of a match: {old} bytes in the old look, {dressed} in the new one");
            Assert.LessOrEqual(dressed, old);
        }
    }
}
