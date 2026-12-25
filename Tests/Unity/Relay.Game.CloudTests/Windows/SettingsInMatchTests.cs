using System;
using System.IO;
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
            if (Directory.Exists(Application.persistentDataPath)) Directory.Delete(Application.persistentDataPath, recursive: true);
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
    }
}
