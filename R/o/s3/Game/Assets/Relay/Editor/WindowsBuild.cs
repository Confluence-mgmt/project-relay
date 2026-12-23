using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Relay.Game.Editor
{
    /// <summary>Builds the Windows player: the release for scripts/package-win.ps1, the one to try things for scripts/play-duel.ps1.</summary>
    public static class WindowsBuild
    {
        private const string OutputArgument = "-relayOutput";

        /// <summary>The assemblies that must never be in a release build (docs/MUST-HOLD.md, line 5).</summary>
        public static readonly string[] DevAssemblies = { "Relay.DevNet", "Relay.Game.LocalNet" };

        /// <summary>Reads the path of the .exe to write from <c>-relayOutput</c>.</summary>
        public static void BuildRelease()
        {
            RelaySetup.RequirePinnedEditor();
            string exe = OutputPath(Environment.GetCommandLineArgs());
            string[] symbols = RelaySetup.DevelopmentSymbols();
            try
            {
                // Player code is compiled during the build with the symbols set at that moment.
                PlayerSettings.SetScriptingDefineSymbols(
                    NamedBuildTarget.Standalone, symbols.Where(s => s != RelaySetup.DevSymbol).ToArray());
                Build(exe, BuildOptions.None); // A release build.
            }
            finally
            {
                PlayerSettings.SetScriptingDefineSymbols(NamedBuildTarget.Standalone, symbols);
                AssetDatabase.SaveAssets();
            }

            string[] found = DevFilesIn(Path.GetDirectoryName(exe));
            if (found.Length > 0)
                throw new BuildFailedException($"{string.Join(", ", found)} is in the release build. It must never be.");
            Debug.Log("Relay build: OK");
        }

        /// <summary>A development build with the local-only network, to play on this PC. Never to be given to anyone.</summary>
        public static void BuildDuel()
        {
            RelaySetup.RequirePinnedEditor();
            string exe = OutputPath(Environment.GetCommandLineArgs());
            if (!RelaySetup.DevelopmentSymbols().Contains(RelaySetup.DevSymbol))
                throw new BuildFailedException($"{RelaySetup.DevSymbol} is off. Run scripts/unity-setup.ps1 first.");
            Build(exe, BuildOptions.Development);

            string[] found = DevFilesIn(Path.GetDirectoryName(exe));
            if (found.Length < DevAssemblies.Length)
                throw new BuildFailedException($"Only [{string.Join(", ", found)}] of the local network is in the build, so nobody could join.");
            Debug.Log("Relay build: OK");
        }

        /// <summary>The names of the files of the local-only network in this folder and below.</summary>
        public static string[] DevFilesIn(string folder) =>
            DevAssemblies.Select(name => name + ".dll")
                .Where(file => Directory.EnumerateFiles(folder, file, SearchOption.AllDirectories).Any()).ToArray();

        private static void Build(string exe, BuildOptions options)
        {
            BuildReport report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray(),
                locationPathName = exe,
                targetGroup = BuildTargetGroup.Standalone,
                target = BuildTarget.StandaloneWindows64,
                subtarget = (int)StandaloneBuildSubtarget.Player,
                options = options,
            });
            if (report.summary.result != BuildResult.Succeeded)
                throw new BuildFailedException($"Windows build: {report.summary.result}, {report.summary.totalErrors} errors.");
        }

        public static string OutputPath(string[] arguments)
        {
            int at = Array.IndexOf(arguments, OutputArgument);
            if (at < 0 || at + 1 >= arguments.Length)
                throw new ArgumentException($"{OutputArgument} <path of the .exe> is missing.");
            return Path.GetFullPath(arguments[at + 1]);
        }
    }

    /// <summary>Stops any release build, from a script or a menu, that has the local-only network turned on.</summary>
    public sealed class ReleaseGuard : IPreprocessBuildWithReport
    {
        public int callbackOrder => -1000;

        public void OnPreprocessBuild(BuildReport report) =>
            Check(report.summary.options, RelaySetup.DevelopmentSymbols());

        public static void Check(BuildOptions options, string[] symbols)
        {
            bool release = (options & BuildOptions.Development) == 0;
            if (release && symbols.Contains(RelaySetup.DevSymbol))
                throw new BuildFailedException(
                    $"{RelaySetup.DevSymbol} is on, and it is not allowed in a release build. "
                    + "Use scripts/package-win.ps1, or tick Development Build.");
        }
    }
}
