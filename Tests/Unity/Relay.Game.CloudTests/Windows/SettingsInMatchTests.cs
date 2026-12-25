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
    /// <summary>T-150: whatever the settings offer changes the match that is running. Every setting has its test here.</summary>
    public class SettingsInMatchTests
    {
        private const int Me = 1, Foe = 4;
        private DuelScreen screen;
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
            server = new FakeServer { Match = FakeServer.Units() };
            screen.Join(() => server, 0);
            Engine.Frame();
            server.GiveSeat(0, FakeServer.Three());
            Show(100);
        }

        [TearDown]
        public void CloseGame()
        {
            Engine.Clear();
            Mouse.current.position.Value = default;
            Application.isFocused = true;
            foreach (GameKey key in new[] { GameKey.Space, GameKey.UpArrow, GameKey.LeftArrow }) KeyReader.ButtonOf(key).isPressed = false;
            PlayersFiles.Forget();
            DuelControls.Keys = new KeySet();
        }

        private void Show(int tick, float x = 0f, float y = 0f)
        {
            server.Show(tick, FakeServer.Six(FakeServer.Hero(Me, (int)(x * 1000f), (int)(y * 1000f)), FakeServer.Hero(Foe, (int)(x * 1000f) + 4_000, (int)(y * 1000f))));
            Engine.Frame();
        }

        private void Set(SettingId what, int value)
        {
            screen.Settings.Set(what, value);
            Engine.Frame();
        }

        private static Color[] Shapes(string mesh) => Engine.Shapes.Where(s => s.Mesh == mesh).Select(s => s.Color).ToArray();

        /// <summary>Rings, minions, the map with its gates and the letters: everything that has the colour of a team changes, and changes back.</summary>
        [Test]
        public void Colours_of_the_teams()
        {
            Color gate() => screen.transform.Find("Core 0").GetComponent<MeshRenderer>().sharedMaterial.GetColor(Shader.PropertyToID("_BaseColor"));
            Color ring = Shapes("Blue Ring")[0], before = gate();
            Assert.IsTrue(Engine.Writing.Any(w => w.Color.Equals(Look.Blue)));
            Set(SettingId.Colours, (int)ColourSight.Tritan);
            TeamColours wanted = TeamColours.Of(ColourSight.Tritan);
            Assert.AreEqual(Palette.Faint(wanted.Blue, 0.9f), Shapes("Blue Ring")[0]);
            Assert.AreEqual(Palette.Faint(wanted.Red, 0.9f), Shapes("Red Ring")[0]);
            Assert.AreNotEqual(before, gate());
            Assert.IsTrue(Engine.Writing.Any(w => w.Color.Equals(wanted.BlueInk)) && Engine.Writing.Any(w => w.Color.Equals(wanted.RedInk)));
            Assert.IsFalse(Engine.Writing.Any(w => w.Color.Equals(Look.Blue)));
            Set(SettingId.Colours, (int)ColourSight.Usual);
            Assert.AreEqual((ring, before), (Shapes("Blue Ring")[0], gate()));
        }

        [TestCase(80)]
        [TestCase(130)]
        public void Size_of_the_interface(int percent)
        {
            float map = Minimap.Place(Camera.main).width;
            int letters = Engine.Writing.First(w => w.Text == "Q").Size;
            Set(SettingId.InterfaceSize, percent);
            Assert.AreEqual(map * percent / 100f, Minimap.Place(Camera.main).width, 0.01f);
            Assert.AreEqual(letters * percent / 100f, Engine.Writing.First(w => w.Text == "Q").Size, 1f);
            // The window in which he sets it grows only once.
            var view = Camera.main;
            Assert.AreEqual(percent / 100f, SettingsPlaces.UnitOf(view, percent) / Mathf.Min(1f, SettingsPlaces.UnitOf(view, 100)), 0.2f);
        }

        [Test]
        public void How_much_he_sees()
        {
            float before = Camera.main.orthographicSize;
            Set(SettingId.ViewWidth, 26);
            Assert.AreEqual(before * 26f / 34f, Camera.main.orthographicSize, 0.001f);
        }

        [Test]
        public void Size_of_the_pointer()
        {
            Assert.IsNull(UnityEngine.Cursor.Shown, "the one of the PC");
            Set(SettingId.PointerSize, 250);
            Assert.AreEqual((80, 80), (UnityEngine.Cursor.Shown.width, UnityEngine.Cursor.Shown.height));
            Set(SettingId.PointerSize, 100);
            Assert.IsNull(UnityEngine.Cursor.Shown);
            Set(SettingId.PointerSize, 150);
            Engine.Clear();
            Assert.IsNull(UnityEngine.Cursor.Shown, "after the game too");
        }

        // ---- the picture -----------------------------------------------------------------------------------------------------------------

        // What is in its middle.
        private static Vector2 Middle()
        {
            MapPoint at = DuelControls.GroundUnder(Camera.main, Camera.main.pixelRect.center);
            return new Vector2(at.X, at.Y);
        }

        private static void AssertAt(float x, float y, string why = null)
        {
            Assert.AreEqual(x, Middle().x, 0.05f, why);
            Assert.AreEqual(y, Middle().y, 0.05f, why);
        }

        private static void Play(float seconds)
        {
            for (int i = 0; i < Mathf.RoundToInt(seconds * 60f); i++) Engine.Frame();
        }

        private void Press(GameKey key)
        {
            KeyReader.ButtonOf(key).wasPressedThisFrame = true;
            Engine.Frame();
        }

        // Long enough that he is drawn there.
        private void Walk(int from, float x)
        {
            for (int tick = from; tick < from + 20; tick += 2)
            {
                Show(tick, x);
                Play(0.05f);
            }
        }

        /// <summary>Y sets the picture free and binds it again, Space looks at him for as long as it is held.</summary>
        [Test]
        public void Follow_or_free()
        {
            Walk(102, 5f);
            AssertAt(5f, 0f, "it follows from the start");
            Press(GameKey.Y);
            Walk(130, 12f);
            AssertAt(5f, 0f, "free, it stays");
            KeyReader.ButtonOf(GameKey.Space).isPressed = true;
            Engine.Frame();
            AssertAt(12f, 0f);
            Walk(160, 14f);
            AssertAt(14f, 0f);
            KeyReader.ButtonOf(GameKey.Space).isPressed = false;
            Walk(190, 18f);
            AssertAt(14f, 0f, "and stays where it was then");
            Press(GameKey.Y);
            AssertAt(18f, 0f);
        }

        [Test]
        public void Follow_at_the_start()
        {
            Set(SettingId.FollowAtStart, 0);
            Assert.IsTrue(screen.Viewing.IsFollowing, "this match has begun already");
            server = new FakeServer { Match = FakeServer.Units() };
            screen.Join(() => server, 0);
            Engine.Frame();
            server.GiveSeat(0, FakeServer.Three());
            Show(100, 3f);
            AssertAt(3f, 0f, "it begins at him");
            Walk(102, 9f);
            AssertAt(3f, 0f);
        }

        /// <summary>The mouse at the edge and four keys, as fast as he wants it, never beside the map, and not while he is in a window or following.</summary>
        [Test]
        public void The_edge_the_keys_and_the_speed()
        {
            Rect area = Camera.main.pixelRect;
            Mouse.current.position.Value = new Vector2(area.xMax - 1f, area.center.y);
            Play(0.5f);
            AssertAt(0f, 0f, "it follows");
            Press(GameKey.Y);
            Vector2 from = Middle();
            Play(1f);
            Assert.AreEqual(18f, Middle().x - from.x, 0.7f);
            Set(SettingId.CameraSpeed, 6);
            from = Middle();
            Play(1f);
            Assert.AreEqual(6f, Middle().x - from.x, 0.3f);

            Press(GameKey.Escape);
            from = Middle();
            Play(0.5f);
            AssertAt(from.x, from.y, "he is in the settings");
            Press(GameKey.Escape);
            Set(SettingId.EdgeScroll, 0);
            from = Middle();
            Play(0.5f);
            AssertAt(from.x, from.y, "not at the edge");

            KeyReader.ButtonOf(GameKey.UpArrow).isPressed = KeyReader.ButtonOf(GameKey.LeftArrow).isPressed = true;
            Play(1f);
            Assert.AreEqual(6f, (Middle() - from).magnitude, 0.3f, "not faster in a corner");
            Assert.IsTrue(Middle().x < from.x && Middle().y > from.y);
            Set(SettingId.CameraSpeed, 30);
            Play(10f);
            KeyReader.ButtonOf(GameKey.UpArrow).isPressed = KeyReader.ButtonOf(GameKey.LeftArrow).isPressed = false;
            AssertAt(-Crossroads.HalfWidthMm / 1000f, Crossroads.HalfHeightMm / 1000f, "the corner of the map");
        }
    }
}
