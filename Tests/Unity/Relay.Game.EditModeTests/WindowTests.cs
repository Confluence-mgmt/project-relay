using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using NUnit.Framework;
using Relay.Game.TestKit;
using Relay.Protocol;
using Relay.Sim;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityStandIns;

namespace Relay.Game.Tests
{
    /// <summary>
    /// Only in the cloud: runs the whole window without Unity, on the stand-ins in Tests/Unity/StandIns. It shows that the scripts
    /// work together. What it looks like, and whether Unity agrees, only a run on the PC shows.
    /// </summary>
    public class WindowTests
    {
        private const int Me = 1, Foe = 4;
        private readonly List<FakeServer> servers = new List<FakeServer>();
        private DuelScreen screen;

        [SetUp]
        public void OpenGame()
        {
            servers.Clear();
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
        public void CloseGame() => Engine.Clear();

        private FakeServer Server => servers.Last();

        private void Join()
        {
            screen.Join(() =>
            {
                servers.Add(new FakeServer());
                return Server;
            }, 0);
            Server.GiveSeat(0);
        }

        private static string[] Words() => Engine.Writing.Where(w => w.Text != null).Select(w => w.Text).ToArray();

        /// <summary>The same test that Unity runs in play mode.</summary>
        [Test]
        public void A_whole_fight_is_drawn() => Engine.Run(new DuelScreenTests().A_whole_fight_is_drawn());

        [Test]
        public void The_camera_shows_the_right_piece()
        {
            var test = new CameraTests();
            Engine.Run(test.T23_wide_view());
            Engine.Run(test.CleanUp());
        }

        /// <summary>Ruling R33: he walks east while he punches north.</summary>
        [Test]
        public void The_cone_walks_with_him_and_keeps_its_direction()
        {
            Join();
            for (int tick = 100; tick <= 140; tick += 2)
            {
                Server.Show(tick, FakeServer.Six(FakeServer.Hero(Me, (tick - 100) * 183, 0, faceX: 0, faceY: 1)));
                if (tick == 102) Server.Happen(102, 1, Me, 0, SimEventKind.CastStarted, (int)AbilitySlot.Q);
                for (int i = 0; i < 4; i++) Engine.Frame();
                if (tick < 106) continue;
                Assert.IsTrue(Interpolation.TryFind(screen.Poses, Me, out HeroPose me));
                DrawnShape cone = Engine.Shapes.Single(s => s.Mesh == "Cone");
                Vector3 at = cone.Place.MultiplyPoint3x4(default), tip = cone.Place.MultiplyPoint3x4(new Vector3(0f, 0f, 1f));
                Assert.AreEqual(me.Position.X, at.x, 0.001f);
                Assert.AreEqual(at.x, tip.x, 0.001f);
                Assert.AreEqual(2.8f, tip.z - at.z, 0.001f);
            }
            Assert.Greater(screen.Poses[0].Position.X, 5f);
        }

        [Test]
        public void The_numbers_are_on_the_screen()
        {
            Join();
            Server.Mine = FakeServer.Own(h =>
            {
                h.Abilities[(int)AbilitySlot.Q] = new AbilityState(0, 300, 0);
                h.Abilities[(int)AbilitySlot.E] = new AbilityState(1, 400, 0);
                h.Shields = new[] { new Shield(150, 900) };
            });
            Server.Show(100, FakeServer.Six(FakeServer.Hero(Me, 0, 0, hp: 800), FakeServer.Hero(Foe, 4_000, 0, hp: 640)));
            Engine.Frame();
            string[] words = Words();
            foreach (string expected in new[] { "7", "1/2", "next 10", "800 / 1200   + 150 shield", "YOU  800", "RED 1  640" })
                CollectionAssert.Contains(words, expected, string.Join(" | ", words));

            // Out of sight: no body, no bar, no name.
            Server.ShowChanges(102, FakeServer.Six(FakeServer.Hero(Me, 0, 0, hp: 800)).Where(h => h.EntityId != Foe).ToArray());
            for (int i = 0; i < 30; i++) Engine.Frame();
            Assert.IsFalse(Words().Any(w => w.StartsWith("RED 1")));
        }

        [Test]
        public void A_waiting_skill_shows_and_a_click_leaves_it()
        {
            Join();
            Server.Mine = FakeServer.Own(h => h.Cast = new ActiveCast(1, AbilitySlot.Q, 50, h.Facing));
            Server.Show(100, FakeServer.Six(FakeServer.Hero(Me, 0, 0)));
            Engine.Frame();
            Engine.PointAt(new Vector2(700f, 500f));
            Keyboard.current.wKey.wasPressedThisFrame = true;
            Engine.Frame();
            CollectionAssert.Contains(Words(), "NEXT");
            Mouse.current.rightButton.wasPressedThisFrame = true;
            Engine.Frame();
            CollectionAssert.Contains(Words(), "NEXT");
            Assert.IsTrue(Engine.Shapes.Any(s => s.Mesh == "Mark"));
            Keyboard.current.sKey.wasPressedThisFrame = true;
            Engine.Frame();
            CollectionAssert.DoesNotContain(Words(), "NEXT");
        }

        [Test]
        public void Playing_again_shows_nothing_of_the_last_match()
        {
            Join();
            Server.Show(900, FakeServer.Six(FakeServer.Hero(Me, 0, 0)));
            Engine.Frame();
            Server.Happen(900, 5, Me, 0, SimEventKind.CastStarted, (int)AbilitySlot.Q);
            Server.RefuseOrder(1, OrderRefusal.Busy);
            Engine.PointAt(new Vector2(700f, 500f));
            Mouse.current.rightButton.wasPressedThisFrame = true;
            Engine.Frame();
            Assert.IsTrue(Engine.Shapes.Any(s => s.Mesh == "Cone") && Engine.Shapes.Any(s => s.Mesh == "Mark"));
            CollectionAssert.Contains(Words(), DuelText.Of(OrderRefusal.Busy));
            Server.Finish(MatchOutcome.BlueWins, 901);
            Engine.Frame();
            CollectionAssert.Contains(Words(), "BLUE WINS");

            Keyboard.current.enterKey.wasPressedThisFrame = true;
            Engine.Frame();
            Assert.AreEqual(2, servers.Count);
            Assert.IsEmpty(Engine.Shapes);
            Assert.IsEmpty(screen.Poses);
            Assert.IsEmpty(screen.Bars);
            CollectionAssert.DoesNotContain(Words(), "BLUE WINS");
            CollectionAssert.DoesNotContain(Words(), DuelText.Of(OrderRefusal.Busy));

            Server.GiveSeat(0);
            Server.Show(2, FakeServer.Six());
            Engine.Frame();
            Assert.AreEqual(6, screen.Poses.Count);
            Assert.IsFalse(Engine.Shapes.Any(s => s.Mesh == "Cone" || s.Mesh == "Mark"));
            CollectionAssert.Contains(Words(), DuelText.Welcome(Team.Blue), "The new match has its own beginning.");
        }

        /// <summary>
        /// A script that no project here compiles would not be checked. And .NET looks through references to the next one, Unity
        /// does not, so each project may have only those of its .asmdef.
        /// </summary>
        [Test]
        public void Every_script_and_reference_is_checked()
        {
            string root = TestContext.CurrentContext.TestDirectory;
            while (!File.Exists(Path.Combine(root, "Relay.slnx"))) root = Path.GetDirectoryName(root);
            string assets = Path.Combine(root, "Game", "Assets", "Relay"), projects = Path.Combine(root, "Tests", "Unity");
            // Only Unity can compile these: they set up the editor itself.
            var leftOut = new[] { "Relay.Game.Editor" };
            string[] asmdefs = Directory.GetFiles(assets, "*.asmdef", SearchOption.AllDirectories);
            Assert.Greater(asmdefs.Length, 4);
            foreach (string asmdef in asmdefs)
            {
                string name = Path.GetFileNameWithoutExtension(asmdef);
                if (leftOut.Contains(name)) continue;
                string project = Path.Combine(projects, name, name + ".csproj");
                Assert.IsTrue(File.Exists(project), $"{name} is not compiled in the cloud. Give it a project in Tests/Unity.");
                XDocument xml = XDocument.Load(project);
                string folder = Path.GetRelativePath(assets, Path.GetDirectoryName(asmdef)).Replace('\\', '/');
                Assert.IsTrue(xml.Descendants("Compile").Any(c => (string)c.Attribute("Include") == $"$(Assets){folder}/**/*.cs"), $"{name} does not compile {folder}");
                if (name == "Relay.Game.EditModeTests") continue; // This one runs tests that Unity does not, and needs more for them.
                string list = Regex.Match(File.ReadAllText(asmdef), "\"references\"\\s*:\\s*\\[([^\\]]*)\\]").Groups[1].Value;
                CollectionAssert.AreEquivalent(
                    Regex.Matches(list, "\"(Relay\\.[\\w.]+)\"").Select(m => m.Groups[1].Value),
                    xml.Descendants("ProjectReference").Select(r => Path.GetFileNameWithoutExtension(((string)r.Attribute("Include")).Replace('\\', '/'))).Where(r => r != "UnityStandIns"),
                    name);
            }
            string[] owned = asmdefs.Select(a => Path.GetDirectoryName(a) + Path.DirectorySeparatorChar).ToArray();
            CollectionAssert.IsEmpty(Directory.GetFiles(assets, "*.cs", SearchOption.AllDirectories).Where(f => !owned.Any(f.StartsWith)), "scripts without an .asmdef");
        }

        /// <summary>Windows PowerShell 5.1 reads a file without a mark in the old Windows alphabet, so anything but plain letters breaks it.</summary>
        [TestCase("play-duel.ps1")]
        [TestCase("play-duel.cmd")]
        public void The_start_script_is_plain_text(string name)
        {
            string root = TestContext.CurrentContext.TestDirectory;
            while (!File.Exists(Path.Combine(root, "Relay.slnx"))) root = Path.GetDirectoryName(root);
            Assert.IsTrue(File.ReadAllBytes(Path.Combine(root, "scripts", name)).All(b => b < 128), name);
        }
    }
}
