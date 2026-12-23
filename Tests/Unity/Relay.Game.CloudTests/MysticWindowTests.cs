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
    /// <summary>T-138, only in the cloud: what a player sees of Mira.</summary>
    public class MysticWindowTests
    {
        private const int Me = 1, Foe = 4;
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
            server = new FakeServer();
            screen.Join(() => server, 0);
            Engine.Frame();
            server.GiveSeat(0, new LineUp(Enumerable.Repeat(new SeatEntry(HeroKind.Mira), 6).ToArray(), true));
        }

        [TearDown]
        public void CloseGame() => Engine.Clear();

        private void Show(int tick, params BeaconSnapshot[] beacons) => Show(tick, Array.Empty<ResonanceSnapshot>(), beacons);

        private void Show(int tick, ResonanceSnapshot[] fields, params BeaconSnapshot[] beacons)
        {
            server.Mystic = new MysticSnapshot(beacons, fields);
            server.Show(tick, FakeServer.Six(FakeServer.Hero(Me, 0, 0, hp: 700), FakeServer.Hero(Foe, 4_000, 0)));
            for (int i = 0; i < 4; i++) Engine.Frame();
        }

        private static DrawnShape[] Shapes(string mesh) => Engine.Shapes.Where(s => s.Mesh == mesh).ToArray();
        private static Vector3 At(DrawnShape shape) => shape.Place.MultiplyPoint3x4(default);
        private static float Size(DrawnShape shape) => (shape.Place.MultiplyPoint3x4(new Vector3(1f, 0f, 0f)) - At(shape)).magnitude;

        [Test]
        public void She_has_her_own_shape_and_names()
        {
            Show(100);
            Assert.AreEqual(6, Shapes("Mira Body").Length);
            foreach (string name in new[] { "Pulse", "Mend", "Beacon", "Resonance" }) Assert.IsTrue(Engine.Writing.Any(w => w.Text == name), name);
        }

        /// <summary>Its ring runs out, the own one is gold, and one that was used flashes once.</summary>
        [Test]
        public void A_beacon()
        {
            var mine = new BeaconSnapshot(Team.Blue, true, new Vec2(2_000, 1_000), 96, 216);
            Show(100, mine, new BeaconSnapshot(Team.Red, false, new Vec2(-3_000, 0), 96, 216));
            Assert.AreEqual(2, Shapes("Beacon").Length);
            DrawnShape[] rings = Shapes("Beacon Ring");
            Assert.AreEqual(Palette.Gold.g, rings[0].Color.g, 0.001f);
            Assert.AreNotEqual(Palette.Gold.g, rings[1].Color.g);
            Assert.AreEqual(2f, At(rings[0]).x, 0.001f);
            Assert.AreEqual(1f, At(rings[0]).z, 0.001f);
            float full = Size(rings[0]);
            for (int tick = 102; tick <= 180; tick += 2) Show(tick, mine);
            Assert.Less(Size(Shapes("Beacon Ring").Single()), 0.7f * full);

            Show(182);
            Assert.IsEmpty(Shapes("Beacon"));
            Assert.AreEqual(1, Shapes("Beacon Ring").Length, "it was used");
            for (int tick = 184; tick <= 210; tick += 2) Show(tick);
            Assert.IsEmpty(Shapes("Beacon Ring"));
        }

        /// <summary>As large as what it hurts. A wave runs outward and is at the edge on the beat.</summary>
        [Test]
        public void A_field()
        {
            var field = new[] { new ResonanceSnapshot(Team.Red, new Vec2(1_000, 0), 3_000, 104, 30, 195) };
            Show(98, field);
            Assert.AreEqual((1, 0), (Shapes("Field Edge").Length, Shapes("Field Wave").Length), "announced");
            float last = 0f, most = 0f;
            int beats = 0;
            for (int tick = 100; tick < 194; tick += 2)
            {
                Show(tick, field);
                Assert.AreEqual(3f, Size(Shapes("Field Edge").Single()), 0.001f);
                float now = Shapes("Field Wave").Select(Size).DefaultIfEmpty(0f).Max();
                if (now < last - 1f) beats++;
                most = Mathf.Max(most, last = now);
            }
            Assert.That(most, Is.InRange(2.5f, 3f));
            Assert.That(beats, Is.InRange(2, 3));
            Show(196);
            Assert.IsEmpty(Shapes("Field"));
        }

        /// <summary>On its cooldown the button lights up as long as the own beacon stands.</summary>
        [Test]
        public void The_button_says_that_she_can_jump()
        {
            server.Mine = FakeServer.Own(h => h.Abilities[2] = new AbilityState(0, 440, 80));
            Show(100);
            Assert.IsFalse(screen.Session.Own.Buttons[2].IsReady);
            Show(102, new BeaconSnapshot(Team.Blue, false, default, 86, 206));
            Assert.IsFalse(screen.Session.Own.Buttons[2].IsReady, "of a friend");
            Show(104, new BeaconSnapshot(Team.Blue, true, default, 86, 206));
            Assert.IsTrue(screen.Session.Own.Buttons[2].IsReady);
            Mouse.current.position.Value = new Vector2(700f, 500f);
            Keyboard.current.eKey.wasPressedThisFrame = true;
            for (int i = 0; i < 6; i++) Engine.Frame();
            Assert.IsTrue(server.Orders.Any(o => o.Verb == Verb.CastE));
        }

        [Test]
        public void A_heal_is_a_green_number_and_no_cast_of_hers_breaks_the_picture()
        {
            Show(100);
            server.Happen(100, 5, Foe, Me, SimEventKind.HealthGained, 45);
            int number = 6;
            foreach (AbilitySlot slot in Enum.GetValues(typeof(AbilitySlot)))
            {
                server.Happen(100, number, Foe, 0, SimEventKind.CastStarted, (int)slot);
                if (slot != AbilitySlot.W) server.Happen(106, number, Foe, 0, SimEventKind.CastReleased, (int)slot);
                number++;
            }
            Show(108);
            Assert.AreEqual(Palette.Heal.g, Engine.Writing.Last(w => w.Text == "+45").Color.g, 0.001f);
            for (int tick = 110; tick < 160; tick += 2) Show(tick);
            Assert.AreEqual(6, Shapes("Mira Body").Length);
        }
    }
}
