using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Relay.Client;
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
            // Here it is about the plain shapes, which every hero has who has no body of his own yet. For Jinwoo's see HeroWindowTests.
            screen.ShowBodiesOf(_ => false);
        }

        [TearDown]
        public void CloseGame() => Engine.Clear();

        private FakeServer Server => servers.Last();

        private void Join(LineUp lineUp = null)
        {
            screen.Join(() =>
            {
                servers.Add(new FakeServer());
                return Server;
            }, 0);
            // The answer comes after the question: how long it took is the client's first guess of the distance.
            Engine.Frame();
            Server.GiveSeat(0, lineUp);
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
            Server.Mine = FakeServer.Own(h => h.Cast = new ActiveCast(1, AbilitySlot.Q, 102, Direction.From(new Vec2(0, 1))));
            for (int tick = 102; tick <= 142; tick += 2)
            {
                Server.Show(tick, FakeServer.Six(FakeServer.Hero(Me, (tick - 102) * 183, 0, faceX: 0, faceY: 1)));
                if (tick == 102) Server.Happen(102, 1, Me, 0, SimEventKind.CastStarted, (int)AbilitySlot.Q);
                for (int i = 0; i < 4; i++) Engine.Frame();
                if (tick < 108) continue;
                Assert.IsTrue(Interpolation.TryFind(screen.Poses, Me, out HeroPose me));
                DrawnShape cone = Engine.Shapes.Single(s => s.Mesh == "Cone");
                Vector3 at = cone.Place.MultiplyPoint3x4(default), tip = cone.Place.MultiplyPoint3x4(new Vector3(0f, 0f, 1f));
                Assert.AreEqual(me.Position.X, at.x, 0.001f);
                Assert.AreEqual(at.x, tip.x, 0.001f);
                // The last punch reaches further, and that shows as soon as the four before it are out.
                Assert.AreEqual(screen.Session.Casts.Casts.Single().Releases < 4 ? 2.8f : 3.2f, tip.z - at.z, 0.001f);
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
            Server.Mine = FakeServer.Own(h => h.Cast = new ActiveCast(1, AbilitySlot.Q, 46, h.Facing)); // over on 103
            Server.Show(100, FakeServer.Six(FakeServer.Hero(Me, 0, 0)));
            Engine.Frame();
            Mouse.current.position.Value = new Vector2(700f, 500f);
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

        /// <summary>The server puts him 1.2 m aside, he slides there, and in the middle of it the player presses Q: it goes from where he is to the cursor.</summary>
        [Test]
        public void A_skill_in_the_middle_of_a_glide_goes_to_the_cursor()
        {
            Join();
            for (int tick = 100; tick < 110; tick += 2)
            {
                Server.Show(tick, FakeServer.Six(FakeServer.Hero(Me, 0, 0)));
                for (int i = 0; i < 4; i++) Engine.Frame();
            }
            Server.Show(110, FakeServer.Six(FakeServer.Hero(Me, 0, 1_200)));
            for (int i = 0; i < 6; i++) Engine.Frame();
            OwnHero own = screen.Session.Client.Own;
            Assert.AreEqual((1, 0), (own.Corrections, own.Hops));
            Assert.That(own.Position.Y, Is.InRange(200, 1_000), "in the middle of it");

            Mouse.current.position.Value = new Vector2(1_400f, 700f);
            MapPoint cursor = DuelControls.GroundUnder(Camera.main, Mouse.current.position.Value);
            Keyboard.current.qKey.wasPressedThisFrame = true;
            for (int i = 0; i < 6; i++) Engine.Frame();
            CommandIntent order = Server.Orders.Single(o => o.Verb == Verb.CastQ);
            Assert.AreEqual(cursor.X * 1_000f, order.AimXMm, 2f);
            Assert.AreEqual(cursor.Y * 1_000f - 1_200f, order.AimYMm, 2f);
        }

        /// <summary>BLUE WINS stands there, or the server is gone, and he does not hang in the air behind it.</summary>
        [TestCase(true)]
        [TestCase(false)]
        public void He_lands_when_the_match_is_over(bool isFinished)
        {
            Join();
            Server.Mine = FakeServer.Own(h => h.Cast = new ActiveCast(1, AbilitySlot.R, 100, h.Facing));
            Server.Show(108, FakeServer.Six(FakeServer.Hero(Me, 0, 0)));
            for (int i = 0; i < 4; i++) Engine.Frame();
            Assert.Greater(Height(), 0.5f, "in the middle of the kick");
            if (isFinished) Server.Finish(MatchOutcome.BlueWins, 109);
            for (int i = 0; i < 90; i++) Engine.Frame();
            Assert.AreEqual(0f, Height(), 0.001f);
            Assert.IsEmpty(screen.Session.Casts.Casts);

            // Everybody stands on the ground. Heads of bodies are 2 m up.
            float Height() => Engine.Shapes.Where(s => s.Mesh == "Body").Max(s => s.Place.MultiplyPoint3x4(default).y);
        }

        /// <summary>
        /// The kit that counts is the one the server names, whatever the window was started with: only practice has R at once, in the real one it comes with level 3. Until T-091 no
        /// message said it, and the start script had to tell both the same.
        /// </summary>
        [TestCase("practice", true)]
        [TestCase("real", false)]
        public void The_screen_plays_with_the_kit_it_was_told(string kit, bool hasKick)
        {
            screen = new GameObject("Another").AddComponent<DuelScreen>();
            screen.Open(UnityEngine.Object.FindAnyObjectByType<RelayCamera>(), new Material(new Shader()), LaunchOptions.Read(new[] { LaunchOptions.KitArgument, kit == "real" ? "practice" : "real" }));
            Join(new LineUp(Enumerable.Repeat(new SeatEntry(HeroKind.Jinwoo), 6).ToArray(), isPractice: kit == "practice"));
            if (!hasKick) Server.Mine = FakeServer.Own(h => h.Abilities[(int)AbilitySlot.R] = default);
            Server.Show(100, FakeServer.Six(FakeServer.Hero(Me, 0, 0)));
            Engine.Frame();
            var words = Engine.Writing.Select(w => w.Text).ToArray();
            Assert.AreEqual((!hasKick, !hasKick), (words.Contains("at level"), words.Contains("3")), "The button says when it opens.");
            Keyboard.current.rKey.wasPressedThisFrame = true;
            for (int i = 0; i < 6; i++) Engine.Frame();
            Assert.AreEqual(hasKick, screen.Session.Client.Own.Cast.HasValue);
        }

        [TestCase(true)]
        [TestCase(false)]
        public void A_guard_on_cooldown_is_not_even_hinted_at(bool isReady)
        {
            Join();
            if (!isReady) Server.Mine = FakeServer.Own(h => h.Abilities[(int)AbilitySlot.W] = new AbilityState(0, 300, 90));
            Server.Show(100, FakeServer.Six(FakeServer.Hero(Me, 0, 0)));
            Engine.Frame();
            Mouse.current.position.Value = new Vector2(700f, 500f);
            Keyboard.current.wKey.wasPressedThisFrame = true;
            for (int i = 0; i < 3; i++) Engine.Frame(); // to the next tick of the rules
            // His arms go up at once (ruling R109), so nothing is asked for and nothing waits.
            Assert.AreEqual(isReady, Engine.Shapes.Any(s => s.Mesh == "Guard"));
            Assert.IsFalse(Engine.Shapes.Any(s => s.Mesh == "Asked Guard"));
            Assert.IsFalse(Words().Contains("NEXT"));
        }

        /// <summary>The trail grows with him. By the clock of the others it would begin four ticks later.</summary>
        [Test]
        public void The_own_dash_has_its_trail_at_once()
        {
            Join();
            Server.Show(100, FakeServer.Six(FakeServer.Hero(Me, 0, 0)));
            for (int i = 0; i < 3; i++) Engine.Frame();
            Mouse.current.position.Value = new Vector2(1_700f, 540f);
            Keyboard.current.eKey.wasPressedThisFrame = true;
            int frames = 0;
            while (Trail() < 0.3f && frames++ < 60) Engine.Frame();
            Assert.LessOrEqual(frames, 6);
            Assert.IsTrue(Interpolation.TryFind(screen.Poses, Me, out HeroPose me));
            Assert.AreEqual(me.Position.X, Trail(), 0.7f, "as long as the way he has gone");

            // The strip that is 0.8 m wide. The others are thinner.
            float Trail() => Engine.Shapes.Where(s => s.Mesh == "Strip" && Mathf.Abs(Side(s) - 0.8f) < 0.01f)
                .Select(s => (s.Place.MultiplyPoint3x4(new Vector3(0f, 0f, 1f)) - s.Place.MultiplyPoint3x4(default)).magnitude).DefaultIfEmpty(0f).Max();
            float Side(DrawnShape s) => (s.Place.MultiplyPoint3x4(new Vector3(1f, 0f, 0f)) - s.Place.MultiplyPoint3x4(default)).magnitude;
        }

        [Test]
        public void Playing_again_shows_nothing_of_the_last_match()
        {
            Join();
            Server.Show(900, FakeServer.Six(FakeServer.Hero(Me, 0, 0)));
            Engine.Frame();
            Server.Mine = FakeServer.Own(h => h.Cast = new ActiveCast(5, AbilitySlot.Q, 900, h.Facing));
            Server.Show(902, FakeServer.Six(FakeServer.Hero(Me, 0, 0)));
            Server.RefuseOrder(1, OrderRefusal.Busy);
            Mouse.current.position.Value = new Vector2(700f, 500f);
            Mouse.current.rightButton.wasPressedThisFrame = true;
            Engine.Frame();
            Assert.IsTrue(Engine.Shapes.Any(s => s.Mesh == "Cone") && Engine.Shapes.Any(s => s.Mesh == "Mark"));
            CollectionAssert.Contains(Words(), DuelText.Of(OrderRefusal.Busy));
            Server.Finish(MatchOutcome.BlueWins, 903);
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
        /// The window against the real server, 140 ms there and back, with the rules of <see cref="DuelRules"/>. The hero answers before
        /// the server can, everything starts once, and the two agree so well that nothing jumps.
        /// </summary>
        [Test]
        public void Against_the_real_server()
        {
            var settings = new MatchSettings { StartPlayers = 1 }; // the real kit, as the window without any options
            CollectionAssert.AreEqual(settings.Heroes, DuelRules.Of(false).Heroes);
            CollectionAssert.AreEqual(new MatchSettings { PracticeKit = true }.Heroes, DuelRules.Of(true).Heroes);
            Assert.AreSame(settings.Map.Map, DuelRules.Of(false).Map);
            var host = new MatchHost(settings);
            screen.Join(() =>
            {
                var (near, far) = MemoryChannel.CreatePair(new LinkConditions(delayMs: 70, jitterMs: 5), 3);
                host.Add(far);
                return near;
            }, 0);
            Play(120);
            OwnHero own = screen.Session.Client.Own;
            Assert.IsTrue(own.IsKnown && own.Tick > 10);

            // Walk east. It moves within three frames, long before an answer can be here.
            float from = Mine().Position.X;
            Mouse.current.position.Value = new Vector2(1_700f, 540f);
            Mouse.current.rightButton.wasPressedThisFrame = true;
            Play(5);
            Assert.Greater(Mine().Position.X, from + 0.05f);
            Assert.Less(host.World.Heroes[0].Position.X, -67_999, "The server does not even know yet.");
            Play(60);

            // Q while walking: one cone from the first moment to the last, and it never begins again.
            Keyboard.current.qKey.wasPressedThisFrame = true;
            Play(3);
            CastShow first = screen.Session.Casts.Casts.Single();
            for (int i = 0; i < 90; i++)
            {
                Play(1);
                Assert.AreSame(first, screen.Session.Casts.Casts.Single(), $"frame {i}");
                Assert.AreEqual(1, Engine.Shapes.Count(s => s.Mesh == "Cone"));
            }
            Play(40);
            Assert.IsEmpty(screen.Session.Casts.Casts);
            Assert.AreEqual(5, first.Releases);

            // His block goes up toward the cursor before the server knows, stays there while he walks on, and never begins again (rulings R101 and R109).
            Mouse.current.position.Value = new Vector2(960f, 1_000f);
            Keyboard.current.wKey.wasPressedThisFrame = true;
            Play(3);
            Assert.IsFalse(host.World.Heroes[0].IsBlocking, "The server does not even know yet.");
            CastShow block = screen.Session.Casts.Casts.Single();
            Assert.AreEqual(AbilitySlot.W, block.Slot);
            MapPoint aim = block.Facing;
            for (int i = 0; i < 130; i++)
            {
                Play(1);
                Assert.AreSame(block, screen.Session.Casts.Casts.Single(), $"frame {i}");
                Assert.AreEqual(1, Engine.Shapes.Count(s => s.Mesh == "Guard"));
                Assert.AreEqual((aim.X, aim.Y), (block.Facing.X, block.Facing.Y));
            }
            Assert.IsTrue(host.World.Heroes[0].IsBlocking);
            Assert.AreEqual(aim.X, host.World.Heroes[0].Facing.X / (float)Direction.Scale, 0.01f);
            Assert.IsFalse(Engine.Shapes.Any(s => s.Mesh == "Asked Guard"));

            Assert.AreEqual(0, own.Snaps, DuelText.Corrections(screen.Session));
            CollectionAssert.DoesNotContain(Words(), DuelText.Corrections(screen.Session), "that is for us");
            screen.IsTesting = true;
            Play(1);
            CollectionAssert.Contains(Words(), DuelText.Corrections(screen.Session));

            void Play(int frames)
            {
                for (; frames > 0; frames--)
                {
                    Engine.Frame();
                    host.Advance((long)(Engine.Seconds * 1000));
                }
            }

            HeroPose Mine() => screen.Poses.Single(p => p.EntityId == Me);
        }
    }
}
