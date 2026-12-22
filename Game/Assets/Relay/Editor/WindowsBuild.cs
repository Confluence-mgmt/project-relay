using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Relay.Game.Editor
{
    /// <summary>Builds the Windows release player. scripts/package-win.ps1 runs it.</summary>
    public static class WindowsBuild
    {
        private const string OutputArgument = "-relayOutput";
        private const string DevNetFile = "Relay.DevNet.dll";

        /// <summary>Reads the path of the .exe to write from <c>-relayOutput</c>.</summary>
        public static void BuildRelease()
        {
            RelaySetup.RequirePinnedEditor();
            string exe = OutputPath(Environment.GetCommandLineArgs());

            string[] symbols = RelaySetup.DevelopmentSymbols();
            BuildReport report;
            try
            {
                // Player code is compiled during the build with the symbols set at that moment.
                PlayerSettings.SetScriptingDefineSymbols(
                    NamedBuildTarget.Standalone, symbols.Where(s => s != RelaySetup.DevSymbol).ToArray());
                report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
                {
                    scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray(),
                    locationPathName = exe,
                    targetGroup = BuildTargetGroup.Standalone,
                    target = BuildTarget.StandaloneWindows64,
                    subtarget = (int)StandaloneBuildSubtarget.Player,
                    options = BuildOptions.None, // A release build.
                });
            }
            finally
            {
                PlayerSettings.SetScriptingDefineSymbols(NamedBuildTarget.Standalone, symbols);
                AssetDatabase.SaveAssets();
            }

            if (report.summary.result != BuildResult.Succeeded)
                throw new BuildFailedException($"Windows build: {report.summary.result}, {report.summary.totalErrors} errors.");
            if (Directory.EnumerateFiles(Path.GetDirectoryName(exe), DevNetFile, SearchOption.AllDirectories).Any())
                throw new BuildFailedException($"{DevNetFile} is in the release build. It must never be.");
            Debug.Log("Relay build: OK");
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
