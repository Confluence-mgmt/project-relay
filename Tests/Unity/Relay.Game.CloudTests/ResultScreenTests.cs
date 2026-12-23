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

        // The lower right corner of what is drawn, so much further in. The mouse counts from the bottom.
        private static Vector2 Button(float inside)
        {
            Rect at = Engine.Writing.Single(w => w.Text == "Play again").Place;
            return new Vector2(at.xMax - inside, Screen.height - at.yMax + inside);
        }

        private static void AssertAllInTheWindow()
        {
            foreach (DrawnBox box in Engine.Writing)
                Assert.IsTrue(box.Place.x >= -0.5f && box.Place.y >= -0.5f && box.Place.xMax <= Screen.width + 0.5f && box.Place.yMax <= Screen.height + 0.5f, $"{box.Text} at {box.Place}");
        }

        private static ScoreEntry[] Table(bool isFinal, Team? own = null) => Enumerable.Range(0, 6).Select(i => new ScoreEntry(10 + i, i, 20 + i,
            isFinal || LineUp.TeamOf(i) == own ? 100 + i : (int?)null, isFinal ? new FinalScore(i % 3 + 1, i == 3 ? 12_345 : 900 + i, 8_000 + i) : (FinalScore?)null)).ToArray();

        /// <summary>For the winner and the loser: who won, how, after how long, and what each of the six did, all of it in the window.</summary>
        [TestCase(0, MatchOutcome.BlueWins, FinishReason.CoreDestroyed, "VICTORY", "The red core is broken  ·  01:10")]
        [TestCase(4, MatchOutcome.BlueWins, FinishReason.CoreDestroyed, "DEFEAT", "The red core is broken  ·  01:10")]
        [TestCase(1, MatchOutcome.RedWins, FinishReason.CoreDestroyed, "DEFEAT", "The blue core is broken  ·  01:10")]
        [TestCase(5, MatchOutcome.RedWins, FinishReason.RingCaptured, "VICTORY", "The ring is taken  ·  01:10")]
        [TestCase(0, MatchOutcome.Draw, FinishReason.OvertimeDraw, "DRAW", "Nobody took the ring in time  ·  01:10")]
        public void Six_rows(int seat, MatchOutcome outcome, FinishReason why, string title, string ending)
        {
            Join(seat);
            Server.Show(2_000, FakeServer.Six());
            Engine.Frame();
            Server.Score(true, Table(true));
            Server.Finish(outcome, 2_100, why);
            Engine.Frame();
            string[] words = Words();
            CollectionAssert.Contains(words, title);
            CollectionAssert.Contains(words, ending);
            Assert.AreEqual(outcome == MatchOutcome.BlueWins, words.Contains("BLUE WINS"));
            Assert.AreEqual(outcome == MatchOutcome.RedWins, words.Contains("RED WINS"));
            CollectionAssert.Contains(words, "33", "the takedowns of blue");
            CollectionAssert.Contains(words, "42", "and of red");

            string[] heroes = { "Jinwoo", "Braum", "Kite", "Jinwoo", "Braum", "Kite" }, players = { "Bot", "Bot", "Bot", "Bot", "Li", "nobody" };
            for (int i = 0; i < 6; i++)
            {
                Assert.AreEqual($"{heroes[i]} {(i == seat ? "You" : players[i])} {10 + i} / {i} / {20 + i} {100 + i} {(i == 3 ? "12.3k" : $"{900 + i}")} {8_000 + i}", RowOf(i, 9));
                Assert.AreEqual((int?)(i % 3 + 1), screen.Match.Panel.Scores.Of(i).Rank);
            }

            AssertAllInTheWindow();
        }

        /// <summary>Whatever the server does not say stands there as unknown: all of it before the first table, and what is not for this player afterwards.</summary>
        [Test]
        public void What_is_not_known()
        {
            Join();
            Server.Show(100, FakeServer.Hero(1, 0, 0));
            Keyboard.current.tabKey.isPressed = true;
            Engine.Frame();
            Assert.AreEqual("Jinwoo You – / – / – –", RowOf(0, 9));
            Server.Score(false, Table(false, Team.Blue));
            Engine.Frame();
            Assert.AreEqual("Kite Bot 12 / 2 / 22 102", RowOf(2, 9));
            Assert.AreEqual("Kite nobody 15 / 5 / 25 –", RowOf(5, 9));
            foreach (int seat in new[] { 0, 5 }) Assert.IsTrue(screen.Match.Panel.Scores.Of(seat).Damage == null && screen.Match.Panel.Scores.Of(seat).Gold == null);

            // Without a table, as when the server has stopped, the end is still there.
            Server.Finish(MatchOutcome.Void, 2_100, FinishReason.ServerFault);
            Engine.Frame();
            CollectionAssert.Contains(Words(), "NO RESULT");
            Assert.AreEqual("Kite nobody 15 / 5 / 25 – – –", RowOf(5, 9));
        }

        /// <summary>The news stand where the table begins, so they wait until it is gone.</summary>
        [Test]
        public void No_news_under_the_table()
        {
            Join();
            Server.Show(100, FakeServer.Six());
            Server.Announce(100, MatchEventKind.RankReached, 1, amount: 2);
            Engine.Frame();
            string news = screen.Match.Panel.News.Single().Text;
            CollectionAssert.Contains(Words(), news);
            Keyboard.current.tabKey.isPressed = true;
            Engine.Frame();
            CollectionAssert.DoesNotContain(Words(), news);
            Assert.AreEqual(1f, Look.Ink.a, "nothing shines through");
            Keyboard.current.tabKey.isPressed = false;
            Engine.Frame();
            CollectionAssert.Contains(Words(), news);
        }

        /// <summary>The table is there exactly while Tab is down, with nothing about foes that nobody has seen, and a frame with it makes nothing new.</summary>
        [Test]
        public void Tab_makes_nothing_new()
        {
            Join(from: 0);
            Assert.AreEqual("Braum Li", RowOf(4, 2), "while everybody waits for the start");
            Server.Score(false, Table(false, Team.Blue));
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
                Assert.AreEqual(isHeld ? "Braum Li 14 / 4 / 24 –" : "", RowOf(4, 7));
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
            Server.Score(false, Table(false, Team.Blue));
            Server.Show(2_000, FakeServer.Six());
            Engine.Frame();
            Click(new Vector2(Screen.width / 2f, 180f));
            Keyboard.current.enterKey.wasPressedThisFrame = true;
            Engine.Frame();
            Assert.AreEqual(1, servers.Count, "nobody leaves a match that goes on");

            Server.Finish(MatchOutcome.RedWins, 2_100, FinishReason.CoreDestroyed);
            Engine.Frame();
            AssertAllInTheWindow();
            Vector2 button = Button(3f);
            Click(Button(-3f));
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
            Assert.AreEqual("Jinwoo You – / – / –", RowOf(0, 3), "nothing is left of the match before");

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
            Click(Button(3f));
            Engine.Frame();
            Assert.AreEqual(2, servers.Count);
        }

        [Test]
        public void ZWindows()
        {
            var bad = new List<string>();
            foreach (var (w, h) in new[] { (1920, 1080), (1366, 768), (1280, 720), (1024, 768), (800, 600), (640, 360), (400, 300), (320, 900), (900, 320), (3440, 1440), (5120, 1440), (3840, 2160), (1080, 1920), (1067, 600), (850, 478), (200, 150) })
            {
                Engine.Clear(); OpenGame();
                Screen.SetResolution(w, h, FullScreenMode.Windowed);
                Join(); Server.Score(true, Table(true)); Server.Show(2_000, FakeServer.Six());
                Keyboard.current.tabKey.isPressed = true; Engine.Frame(); Engine.Frame();
                Check("tab");
                Keyboard.current.tabKey.isPressed = false;
                Server.Finish(MatchOutcome.RedWins, 2_100, FinishReason.CoreDestroyed); Engine.Frame(); Engine.Frame();
                Check("end");
                int before = servers.Count; Click(Button(2f)); Engine.Frame();
                if (servers.Count != before + 1) bad.Add($"{w}x{h} button");
                void Check(string what)
                {
                    int smallest = Engine.Writing.Where(x => x.Text != null && x.Font != null).Select(x => x.Size).DefaultIfEmpty(0).Min();
                    TestContext.Progress.WriteLine($"{w}x{h} {what} smallest {smallest}");
                    foreach (DrawnBox box in Engine.Writing.Where(x => x.Font != null || what == "end"))
                        if (box.Place.x < -0.5f || box.Place.y < -0.5f || box.Place.xMax > w + 0.5f || box.Place.yMax > h + 0.5f) { bad.Add($"{w}x{h} {what} {box.Text} {box.Place}"); break; }
                }
            }
            Assert.IsEmpty(bad, string.Join("\n", bad));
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
