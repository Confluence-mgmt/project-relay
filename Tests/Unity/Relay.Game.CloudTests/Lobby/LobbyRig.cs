using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Relay.Game.TestKit;
using Relay.Protocol;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityStandIns;

namespace Relay.Game.Tests
{
    /// <summary>The whole window with the screens around the match, a made-up room service and a made-up match server. A player sees words and clicks on them.</summary>
    internal sealed class LobbyRig
    {
        /// <param name="connect">Null: a made-up service and made-up match servers.</param>
        public LobbyRig(Func<IRooms> connect = null)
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
            Duel = UnityEngine.Object.FindAnyObjectByType<DuelScreen>();
            Duel.ShowBodiesOf(_ => false);
            Settings = Duel.SettingsWindow; // as in LobbyBoot
            Window = new LobbyWindow(connect ?? (() =>
            {
                Services.Add(new MadeUpRooms());
                return Services.Last();
            }), new DuelScreenDoor(Duel, connect != null ? null : (host, port) =>
            {
                if (HasNoWay) return null;
                Servers.Add(new FakeServer { Match = FakeServer.Units() });
                return Servers.Last();
            }), Settings, () => HasQuit = true);
            Duel.PutAround(Window.Below, Window);
            Frames();
        }

        public DuelScreen Duel { get; }
        public LobbyWindow Window { get; }
        public SettingsWindow Settings { get; }
        public List<MadeUpRooms> Services { get; } = new List<MadeUpRooms>();
        public List<FakeServer> Servers { get; } = new List<FakeServer>();
        public MadeUpRooms Rooms => Services.Last();
        public FakeServer Server => Servers.Last();
        public bool HasQuit { get; private set; }
        public bool HasNoWay { get; set; }

        /// <summary>Called after each frame, with all that is written on it.</summary>
        public Action<IReadOnlyList<string>> Watch { get; set; }

        public string[] Words => Engine.Writing.Where(w => !string.IsNullOrEmpty(w.Text)).Select(w => w.Text).ToArray();
        public string All => string.Join(" | ", Words);

        public void Frames(int count = 3)
        {
            for (int i = 0; i < count; i++)
            {
                Engine.Frame();
                Watch?.Invoke(Words);
            }
        }

        /// <summary>On these words, wherever they are.</summary>
        /// <param name="which">Of those with the same words, from the top left.</param>
        public void Click(string words, int which = 0)
        {
            DrawnBox[] found = Engine.Writing.Where(w => w.Text == words).OrderBy(w => w.Place.y).ThenBy(w => w.Place.x).ToArray();
            Assert.Greater(found.Length, which, $"There is no \"{words}\" on: {All}");
            Click(found[which].Place.center);
        }

        /// <summary>Twice on the same place, a sixth of a second apart.</summary>
        public void DoubleClick(string words)
        {
            Click(words);
            Vector2 at = Mouse.current.position.Value;
            Frames(7);
            ClickAtOnce(new Vector2(at.x, Screen.height - at.y));
        }

        /// <summary>Half a second after the last thing he did: quicker than that is a double click, see <see cref="ClickAtOnce"/>.</summary>
        public void Click(Vector2 at)
        {
            Frames(35);
            ClickAtOnce(at);
        }

        public void ClickAtOnce(Vector2 at)
        {
            Mouse.current.position.Value = new Vector2(at.x, Screen.height - at.y);
            Mouse.current.leftButton.wasPressedThisFrame = true;
            Frames();
        }

        public void Press(Key key)
        {
            Keyboard.current[key].wasPressedThisFrame = true;
            Frames();
        }

        public void Close()
        {
            Window.Dispose();
            Engine.Clear();
            if (System.IO.Directory.Exists(Application.persistentDataPath)) System.IO.Directory.Delete(Application.persistentDataPath, recursive: true);
            Mouse.current.position.Value = default;
            Screen.SetResolution(1920, 1080, FullScreenMode.Windowed);
        }
    }
}
