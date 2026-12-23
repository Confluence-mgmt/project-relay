using System;
using System.Collections;
using UnityEngine;

namespace Relay.Game
{
    /// <summary>The first thing the game runs. It opens the duel, see <see cref="DuelScreen"/>.</summary>
    public sealed class BootScene : MonoBehaviour
    {
        /// <summary>
        /// Started with this, the game draws a few frames and closes: exit code 0 if nothing went wrong, else 1.
        /// scripts/package-win.ps1 uses it to prove that the built game starts.
        /// </summary>
        public const string SmokeTestArgument = "-relay-smoke-test";

        private const int SmokeTestFrames = 30;

        [SerializeField] private RelayCamera view;
        [SerializeField] private Material plain;

        private bool smokeTest;
        private bool failed;
        private LobbyWindow lobby;

        public RelayCamera View
        {
            get => view;
            set => view = value;
        }

        /// <summary>The material that every solid shape is a coloured copy of.</summary>
        public Material Plain
        {
            get => plain;
            set => plain = value;
        }

        private void Awake()
        {
            smokeTest = Array.IndexOf(Environment.GetCommandLineArgs(), SmokeTestArgument) >= 0;
            if (smokeTest) Application.logMessageReceived += NoteFailure;
        }

        private IEnumerator Start()
        {
            view.LookAt(default);
            LaunchOptions options = LaunchOptions.Read(Environment.GetCommandLineArgs());
            var duel = new GameObject("Duel").AddComponent<DuelScreen>();
            duel.Open(view, plain, options);
            if (options.Service != null) lobby = LobbyBoot.Open(duel, options);

            if (!smokeTest) yield break;
            for (int i = 0; i < SmokeTestFrames; i++) yield return null;
            Application.logMessageReceived -= NoteFailure;
            Debug.Log(failed ? "Relay smoke test: FAILED" : "Relay smoke test: OK");
            Application.Quit(failed ? 1 : 0);
        }

        private void OnDestroy() => lobby?.Dispose();

        private void NoteFailure(string message, string stackTrace, LogType type)
        {
            if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert) failed = true;
        }
    }
}
