using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using Relay.Client;
using Relay.Game.TestKit;
using Relay.Protocol;
using Relay.Sim;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityStandIns;

namespace Relay.Game.Tests
{
    /// <summary>T-099, only in the cloud: the table of all six on Tab and at the end, and what comes after the end.</summary>
    public class ResultScreenTests
    {
        private DuelScreen screen;
        private readonly List<FakeServer> servers = new List<FakeServer>();

        private FakeServer Server => servers[servers.Count - 1];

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
            servers.Clear();
        }

        [TearDown]
        public void CloseGame()
        {
            Keyboard.current.tabKey.isPressed = false;
            Engine.Clear();
            Mouse.current.position.Value = default;
            Screen.SetResolution(1920, 1080, FullScreenMode.Windowed);
        }

        private void Join(int seat = 0, int from = 2)
        {
            screen.Join(() =>
            {
                servers.Add(new FakeServer { Match = FakeServer.Units() });
                return Server;
            }, seat);
            Engine.Frame();
            Begin(seat, from);
        }

        private void Begin(int seat, int from)
        {
            Server.GiveSeat(seat, FakeServer.Three((0, SeatHolder.Bot, ""), (seat, SeatHolder.Player, "Jo"), (4, SeatHolder.Player, "Li"), (5, SeatHolder.Nobody, "")));
            Server.Show(from, FakeServer.Six());
            Engine.Frame();
        }

        private static string[] Words() => Engine.Writing.Where(w => w.Text != null).Select(w => w.Text).ToArray();

        /// <summary>The first words in the row of this seat, from the outer edge to the middle, below the portrait's letter. Empty without a table.</summary>
        internal static string RowOf(int seat, int count)
        {
            var lanes = new[] { "Upper", "Jungle", "Lower" };
            DrawnBox lane = Engine.Writing.FirstOrDefault(w => w.Text == lanes[seat % 3]);
            if (lane.Text == null) return "";
            bool isLeft = seat < 3;
            var cells = Engine.Writing.Where(w => w.Text != null && w.Text.Length > 0 && !w.Text.Equals(lane.Text) && w.Font != null && w.Place.center.y > lane.Place.y && w.Place.center.y < lane.Place.yMax && w.Place.center.x < lane.Place.x == isLeft)
                .Select(w => (w.Text, Out: isLeft ? w.Place.x : -w.Place.xMax, w.Place.y)).OrderBy(w => Mathf.RoundToInt(w.Out)).ThenBy(w => w.y).ToArray();
            // Before the name stand the portrait and the rank on it.
            return string.Join(" ", cells.SkipWhile(c => c.Text != "Jinwoo" && c.Text != "Braum" && c.Text != "Kite").Take(count).Select(c => c.Text));
        }

        private static void Click(Vector2 at)
        {
            Mouse.current.position.Value = at;
            Mouse.current.leftButton.wasPressedThisFrame = true;
            Engine.Frame();
        }

        private static Vector2 Button()
        {
            Vector2 at = Engine.Writing.Single(w => w.Text == "Play again").Place.center;
            return new Vector2(at.x, Screen.height - at.y);
        }

        /// <summary>For the winner and the loser: who won, how, after how long, and what is known of each of the six, all of it in the window.</summary>
        [TestCase(0, MatchOutcome.BlueWins, FinishReason.CoreDestroyed, "VICTORY", "The red core is broken  ·  01:10")]
        [TestCase(4, MatchOutcome.BlueWins, FinishReason.CoreDestroyed, "DEFEAT", "The red core is broken  ·  01:10")]
        [TestCase(1, MatchOutcome.RedWins, FinishReason.CoreDestroyed, "DEFEAT", "The blue core is broken  ·  01:10")]
        [TestCase(5, MatchOutcome.RedWins, FinishReason.RingCaptured, "VICTORY", "The ring is taken  ·  01:10")]
        [TestCase(0, MatchOutcome.Draw, FinishReason.OvertimeDraw, "DRAW", "Nobody took the ring in time  ·  01:10")]
        public void Six_rows(int seat, MatchOutcome outcome, FinishReason why, string title, string ending)
        {
            Join(seat);
            foreach (int dead in new[] { 2, 4, 2 }) Server.Announce(1_000, MatchEventKind.HeroFell, dead, amount: 1_300);
            Server.Show(2_000, FakeServer.Six());
            Engine.Frame();
            Server.Finish(outcome, 2_100, why);
            Engine.Frame();
            string[] words = Words();
            CollectionAssert.Contains(words, title);
            CollectionAssert.Contains(words, ending);
            Assert.AreEqual(outcome == MatchOutcome.BlueWins, words.Contains("BLUE WINS"));
            Assert.AreEqual(outcome == MatchOutcome.RedWins, words.Contains("RED WINS"));

            string[] heroes = { "Jinwoo", "Braum", "Kite", "Jinwoo", "Braum", "Kite" }, players = { "Bot", "Bot", "Bot", "Bot", "Li", "nobody" };
            int[] deaths = { 0, 2, 0, 1, 0, 0 };
            for (int i = 0; i < 6; i++)
                Assert.AreEqual($"{heroes[i]} {(i == seat ? "You" : players[i])} – / {deaths[i]} / – – – –", RowOf(i, 9));

            foreach (DrawnBox box in Engine.Writing)
                Assert.IsTrue(box.Place.x >= -0.5f && box.Place.y >= -0.5f && box.Place.xMax <= Screen.width + 0.5f && box.Place.yMax <= Screen.height + 0.5f, $"{box.Text} at {box.Place}");
        }

        /// <summary>What the numbers will look like once the server tells them, each in its own column.</summary>
        [Test]
        public void Numbers_and_what_is_not_known()
        {
            var scores = new MatchScores();
            scores.Read(new SnapshotMessage(MatchScores.NobodyDeadBefore, 0, FakeServer.Six(), FakeServer.Own()));
            scores.Hear(new AnnouncementMessage(200, 1, MatchEventKind.HeroFell, 3, 0, null, null, 500));
            Assert.IsNull(scores.Of(2).Deaths, "he came later and has not seen them all");
            scores.Forget();
            scores.Read(new SnapshotMessage(MatchScores.NobodyDeadBefore - 1, 0, new[] { FakeServer.Hero(1, 0, 0) }, FakeServer.Own()));
            scores.Hear(new AnnouncementMessage(200, 1, MatchEventKind.HeroFell, 3, 0, null, null, 500));
            Assert.AreEqual((int?)1, scores.Of(2).Deaths);
            Assert.AreEqual((int?)0, scores.Of(0).Rank);
            Assert.IsNull(scores.Of(4).Rank, "nobody has seen him yet");
            foreach (ScoreLine line in scores.Lines) Assert.IsTrue(line.Takedowns == null && line.Assists == null && line.LastHits == null && line.Damage == null && line.Gold == null);
        }

        /// <summary>The table is there exactly while Tab is down, with nothing about foes that nobody has seen, and a frame with it makes nothing new.</summary>
        [Test]
        public void Tab_makes_nothing_new()
        {
            Join(from: 0);
            Assert.AreEqual("Braum Li", RowOf(4, 2), "while everybody waits for the start");
            for (int tick = 100; tick <= 180; tick += 2)
            {
                Server.Match = FakeServer.Units(returns: new[] { new HeroReturn(5, 3_000) });
                Server.Show(tick, FakeServer.Hero(1, 0, 0), FakeServer.Hero(2, -3_000, 0), FakeServer.Hero(3, 3_000, 0));
                Engine.Frame();
            }
            Assert.AreEqual("", RowOf(4, 2));
            long Measure(bool isHeld)
            {
                Keyboard.current.tabKey.isPressed = isHeld;
                // Between two snapshots, when everything has been there before.
                for (int i = 0; i < 40; i++) Engine.Frame();
                Assert.AreEqual(isHeld ? "Braum Li – / 0 / – –" : "", RowOf(4, 7));
                long before = GC.GetAllocatedBytesForCurrentThread();
                for (int i = 0; i < 40; i++) Engine.Frame();
                return (GC.GetAllocatedBytesForCurrentThread() - before) / 40;
            }
            Measure(true);
            long without = Measure(false), with = Measure(true);
            TestContext.Progress.WriteLine($"without the table {without} bytes, with it {with}");
            Assert.LessOrEqual(with, without + 64);
            CollectionAssert.DoesNotContain(Words(), "Damage");
            CollectionAssert.DoesNotContain(Words(), "Gold");

            // Another window has the keys now.
            Application.isFocused = false;
            Engine.Frame();
            Application.isFocused = true;
            Assert.AreEqual("", RowOf(4, 2));
        }

        /// <summary>Enter or the button begins a new match on a connection of its own. The old one is closed, and closing the window closes the last one.</summary>
        [TestCase(true, 1920)]
        [TestCase(false, 1920)]
        [TestCase(false, 960)]
        public void Again(bool byKey, int width)
        {
            Screen.SetResolution(width, 1080, FullScreenMode.Windowed);
            Join();
            Server.Announce(1_000, MatchEventKind.HeroFell, 1, amount: 1_300);
            Server.Show(2_000, FakeServer.Six());
            Engine.Frame();
            Click(new Vector2(Screen.width / 2f, 180f));
            Keyboard.current.enterKey.wasPressedThisFrame = true;
            Engine.Frame();
            Assert.AreEqual(1, servers.Count, "nobody leaves a match that goes on");

            Server.Finish(MatchOutcome.RedWins, 2_100, FinishReason.CoreDestroyed);
            Engine.Frame();
            Vector2 button = Button();
            Click(new Vector2(button.x, button.y + 300f));
            Assert.AreEqual(1, servers.Count, "beside it");
            if (byKey) Keyboard.current.enterKey.wasPressedThisFrame = true;
            else Click(button);
            Engine.Frame();
            Assert.AreEqual((2, ChannelState.Closed, ChannelState.Open), (servers.Count, servers[0].State, servers[1].State));
            Begin(0, 2);
            CollectionAssert.DoesNotContain(Words(), "DEFEAT");
            Server.Finish(MatchOutcome.BlueWins, 2_100, FinishReason.CoreDestroyed);
            Engine.Frame();
            CollectionAssert.Contains(Words(), "VICTORY");
            Assert.AreEqual("Jinwoo You – / 0 / –", RowOf(0, 3), "nothing is left of the match before");

            UnityEngine.Object.Destroy(screen.gameObject);
            Engine.Frame();
            Assert.IsTrue(servers.All(s => s.State == ChannelState.Closed));
        }

        /// <summary>A duel has no such table, but the same end.</summary>
        [Test]
        public void A_duel_ends_without_a_table()
        {
            screen.Join(() =>
            {
                servers.Add(new FakeServer());
                return Server;
            }, 0);
            Engine.Frame();
            Begin(0, 2);
            Server.Finish(MatchOutcome.BlueWins, 300);
            Engine.Frame();
            CollectionAssert.Contains(Words(), "VICTORY");
            CollectionAssert.DoesNotContain(Words(), "Upper");
            Click(Button());
            Engine.Frame();
            Assert.AreEqual(2, servers.Count);
        }

        [Test]
        public void The_end_on_the_real_screen() => Engine.Run(new EndScreenTests().The_table_the_end_and_again());

        /// <summary>Ruling R104: no letters in the repo without the words of whoever made them.</summary>
        [Test]
        public void Every_font_is_there_with_its_licence()
        {
            string root = AppContext.BaseDirectory;
            while (!File.Exists(Path.Combine(root, "Relay.slnx"))) root = Path.GetDirectoryName(root);
            string folder = Path.Combine(root, "Game", "Assets", "Relay", "Resources", "Interface");
            string[] fonts = Directory.GetFiles(folder).Where(f => f.EndsWith(".ttf") || f.EndsWith(".otf")).Select(Path.GetFileName).ToArray();
            string listed = File.ReadAllText(Path.Combine(root, "docs", "assets", "IN-THE-REPO.md"));
            foreach (string font in fonts)
            {
                StringAssert.Contains("SIL Open Font License", File.ReadAllText(Path.Combine(folder, font.Split('-')[0] + "-OFL.txt")));
                StringAssert.Contains(font, listed);
            }
            foreach (Face face in Enum.GetValues(typeof(Face)))
                Assert.IsTrue(fonts.Any(f => $"Interface/{Path.GetFileNameWithoutExtension(f)}" == Look.FontOf(face).name), $"{face}");
        }
    }
}
