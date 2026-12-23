using System;
using System.IO;
using System.Linq;
using NUnit.Framework;
using Relay.Game.Editor;
using UnityEditor;
using UnityEditor.Analytics;
using UnityEditor.Build;
using UnityEditor.Compilation;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Relay.Game.Tests
{
    /// <summary>Checks what RelaySetup saved, read back by a new run of the editor.</summary>
    public class ProjectSetupTests
    {
        private static readonly string[] SharedAssemblies =
        {
            "Relay.Sim", "Relay.Content", "Relay.Protocol", "Relay.DevNet", "Relay.Client",
        };

        [Test]
        public void Editor_is_the_pinned_one()
        {
            Assert.AreEqual(RelaySetup.PinnedEditor, Application.unityVersion);
            StringAssert.Contains($"m_EditorVersion: {RelaySetup.PinnedEditor}\n",
                File.ReadAllText("ProjectSettings/ProjectVersion.txt").Replace("\r\n", "\n"));
        }

        [Test]
        public void Urp_is_used_at_every_quality_level()
        {
            RenderPipelineAsset pipeline = GraphicsSettings.defaultRenderPipeline;
            Assert.IsInstanceOf<UniversalRenderPipelineAsset>(pipeline);
            for (int i = 0; i < QualitySettings.names.Length; i++)
                Assert.AreSame(pipeline, QualitySettings.GetRenderPipelineAssetAt(i), QualitySettings.names[i]);
        }

        [Test]
        public void Player_settings_are_saved()
        {
            Assert.AreEqual(RelaySetup.NewInputSystemOnly, RelaySetup.ActiveInputHandler());
            Assert.AreEqual(ColorSpace.Linear, PlayerSettings.colorSpace);
            Assert.IsTrue(PlayerSettings.runInBackground);
            Assert.IsFalse(AnalyticsSettings.enabled);
            Assert.IsFalse(AnalyticsSettings.initializeOnStartup);
        }

        [Test]
        public void Boot_is_the_first_scene_in_the_build()
        {
            Assert.IsNotEmpty(EditorBuildSettings.scenes);
            Assert.AreEqual(RelaySetup.BootScenePath, EditorBuildSettings.scenes[0].path);
            Assert.IsTrue(EditorBuildSettings.scenes[0].enabled);
        }

        [Test]
        public void Setup_can_run_twice()
        {
            string scene = File.ReadAllText(RelaySetup.BootScenePath);
            int scenes = EditorBuildSettings.scenes.Length;
            string[] symbols = RelaySetup.DevelopmentSymbols();

            RelaySetup.Run();

            Assert.AreEqual(scene, File.ReadAllText(RelaySetup.BootScenePath));
            Assert.AreEqual(scenes, EditorBuildSettings.scenes.Length);
            CollectionAssert.AreEqual(symbols, RelaySetup.DevelopmentSymbols());
        }

        [TestCaseSource(nameof(SharedAssemblies))]
        public void Shared_assembly_is_compiled_with_its_own_csc_rsp(string name)
        {
            string asmdef = CompilationPipeline.GetAssemblyDefinitionFilePathFromAssemblyName(name);
            Assert.IsNotNull(asmdef, $"Unity does not know {name}.");
            string folder = Path.GetDirectoryName(asmdef);
            string options = Path.Combine(folder, "csc.rsp");
            string[] lines = File.ReadAllLines(options);
            CollectionAssert.Contains(lines, "-checked+");
            CollectionAssert.Contains(lines, "-nullable:enable");

            // Unity makes no assembly from a folder without code, and says so with a warning.
            if (!Directory.EnumerateFiles(folder, "*.cs", SearchOption.AllDirectories).Any()) return;
            var assembly = CompilationPipeline.GetAssemblies().SingleOrDefault(a => a.name == name);
            Assert.IsNotNull(assembly, $"{name} has code but was not compiled.");
            Assert.IsTrue(assembly.compilerOptions.ResponseFiles.Any(f => Path.GetFullPath(f) == Path.GetFullPath(options)),
                $"{name} was compiled with: {string.Join(", ", assembly.compilerOptions.ResponseFiles)}");
        }

        [Test]
        public void A_release_build_refuses_the_local_only_network()
        {
            string[] dev = { RelaySetup.DevSymbol };
            Assert.Throws<BuildFailedException>(() => ReleaseGuard.Check(BuildOptions.None, dev));
            Assert.DoesNotThrow(() => ReleaseGuard.Check(BuildOptions.Development, dev));
            Assert.DoesNotThrow(() => ReleaseGuard.Check(BuildOptions.None, Array.Empty<string>()));
        }

        [Test]
        public void Build_needs_an_output_path()
        {
            Assert.Throws<ArgumentException>(() => WindowsBuild.OutputPath(new[] { "Unity.exe", "-relayOutput" }));
            Assert.AreEqual(Path.GetFullPath("a b/Relay.exe"),
                WindowsBuild.OutputPath(new[] { "Unity.exe", "-relayOutput", "a b/Relay.exe" }));
        }
    }
}
