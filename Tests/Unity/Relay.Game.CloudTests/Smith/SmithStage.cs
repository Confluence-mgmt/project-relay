using System;
using System.Collections.Generic;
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
    /// <summary>The window of a match in which something stands in the pit, only in the cloud.</summary>
    public abstract class SmithStage
    {
        protected const int Me = 1, Friend = 2, Foe = 4, Spawn = 4_500; // 02:30
        protected DuelScreen screen;
        protected FakeServer server;
        protected HeroSnapshot[] six;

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
            Keyboard.current.fKey.isPressed = false;
            Application.isFocused = true;
            Engine.Clear();
            Mouse.current.position.Value = default;
        }

        protected void Join(int seat = 0)
        {
            server = new FakeServer { Match = FakeServer.Units() };
            screen.Join(() => server, seat);
            Engine.Frame();
            server.GiveSeat(seat, FakeServer.Three((seat, SeatHolder.Player, "Jo"), (3, seat == 3 ? SeatHolder.Player : SeatHolder.Bot, seat == 3 ? "Jo" : ""), (4, SeatHolder.Player, "Li")));
            Put(FakeServer.Hero(Me, 2_000, 0), FakeServer.Hero(Foe + 1, 0, -2_500));
        }

        protected void Put(params HeroSnapshot[] moved) => six = FakeServer.Six(moved);

        /// <summary>Shows a snapshot on every second tick, and frames until the picture has got there.</summary>
        protected void Play(int from, int to, Action<int> before = null)
        {
            for (int tick = from; tick <= to; tick += 2)
            {
                before?.Invoke(tick);
                server.Show(tick, six);
                for (int i = 0; i < 4; i++) Engine.Frame();
            }
        }

        protected static SmithSnapshot Smith(int broken = 0, Vec2? aim = null, SmithReturnSnapshot? back = null, SmithRamsSnapshot? blue = null, SmithRamsSnapshot? red = null, bool isHere = true, params SmithClaimSnapshot[] claims) =>
            new SmithSnapshot(isHere, broken, aim is Vec2 way ? FakeServer.Way(way) : (Vec2?)null, back, claims, blue, red);

        protected static DrawnShape[] All(string mesh) => Engine.Shapes.Where(s => s.Mesh == mesh).ToArray();
        protected static string[] Words() => Engine.Writing.Where(w => w.Text != null).Select(w => w.Text).ToArray();
        protected static bool Says(string part) => Words().Any(w => w.Contains(part));

        protected static Vector3 End(DrawnShape strip) => strip.Place.MultiplyPoint3x4(new Vector3(0f, 0f, 1f));
        protected static Vector3 Begin(DrawnShape strip) => strip.Place.MultiplyPoint3x4(default);
        protected static float Width(DrawnShape strip) => (strip.Place.MultiplyPoint3x4(new Vector3(0.5f, 0f, 0f)) - strip.Place.MultiplyPoint3x4(new Vector3(-0.5f, 0f, 0f))).magnitude;
        protected static float Length(DrawnShape strip) => (End(strip) - Begin(strip)).magnitude;
    }
}
