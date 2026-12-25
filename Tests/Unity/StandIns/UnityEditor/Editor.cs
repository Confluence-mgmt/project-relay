using System;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

// Only for compiling. Nothing here does anything: what sets up the editor and builds the game is tested in Unity alone.
namespace UnityEditor
{
    public static class AssetDatabase
    {
        public static void SaveAssets() { }
        public static T LoadAssetAtPath<T>(string assetPath) where T : Object => null;
        public static void CreateAsset(Object asset, string path) { }
        public static bool IsValidFolder(string path) => false;
        public static string CreateFolder(string parentFolder, string newFolderName) => "";
    }

    public class AssetImporter : Object { public static AssetImporter GetAtPath(string path) => null; }
    public enum TextureImporterType { Default, NormalMap }

    public sealed class TextureImporter : AssetImporter
    {
        public TextureImporterType textureType { get; set; }
        public bool sRGBTexture { get; set; }
        public bool mipmapEnabled { get; set; }
        public bool alphaIsTransparency { get; set; }
        public int maxTextureSize { get; set; }
    }

    public enum AudioClipLoadType { DecompressOnLoad, CompressedInMemory, Streaming }
    public enum AudioCompressionFormat { PCM, Vorbis, ADPCM }

    public struct AudioImporterSampleSettings
    {
        public AudioClipLoadType loadType { get; set; }
        public AudioCompressionFormat compressionFormat { get; set; }
        public bool preloadAudioData { get; set; }
    }

    public sealed class AudioImporter : AssetImporter
    {
        public bool forceToMono { get; set; }
        public bool loadInBackground { get; set; }
        public AudioImporterSampleSettings defaultSampleSettings { get; set; }
    }

    public static class ShaderUtil { public static bool ShaderHasError(Shader s) => false; }

    public enum SerializationMode { Mixed, ForceBinary, ForceText }
    public enum LineEndingsMode { OSNative, Unix, Windows }

    public static class EditorSettings
    {
        public static SerializationMode serializationMode { get; set; }
        public static LineEndingsMode lineEndingsForNewScripts { get; set; }
    }

    public static class VersionControlSettings { public static string mode { get; set; } }
    public static class EditorUtility { public static void SetDirty(Object target) { } }

    public enum ScriptingImplementation { Mono2x, IL2CPP }
    public enum ApiCompatibilityLevel { NET_Unity_4_8 = 3, NET_Standard = 6 }

    public sealed class PlayerSettings : Object
    {
        public static string companyName { get; set; }
        public static string productName { get; set; }
        public static string bundleVersion { get; set; }
        public static ColorSpace colorSpace { get; set; }
        public static int defaultScreenWidth { get; set; }
        public static int defaultScreenHeight { get; set; }
        public static bool resizableWindow { get; set; }
        public static bool runInBackground { get; set; }
        public static void SetScriptingBackend(Build.NamedBuildTarget buildTarget, ScriptingImplementation backend) { }
        public static void SetApiCompatibilityLevel(Build.NamedBuildTarget buildTarget, ApiCompatibilityLevel value) { }
        public static void GetScriptingDefineSymbols(Build.NamedBuildTarget buildTarget, out string[] defines) => defines = new string[0];
        public static void SetScriptingDefineSymbols(Build.NamedBuildTarget buildTarget, string[] defines) { }
    }

    public sealed class SerializedObject
    {
        public SerializedObject(Object obj) { }
        public SerializedProperty FindProperty(string propertyPath) => null;
        public bool ApplyModifiedPropertiesWithoutUndo() => false;
    }

    public sealed class SerializedProperty
    {
        public int intValue { get; set; }
        public SerializedObject serializedObject => null;
    }

    public sealed class EditorBuildSettingsScene
    {
        public EditorBuildSettingsScene(string path, bool enabled) { this.path = path; this.enabled = enabled; }
        public string path { get; set; }
        public bool enabled { get; set; }
    }

    public static class EditorBuildSettings { public static EditorBuildSettingsScene[] scenes { get; set; } = new EditorBuildSettingsScene[0]; }

    [Flags]
    public enum BuildOptions { None = 0, Development = 1 }
    public enum BuildTargetGroup { Standalone = 1 }
    public enum BuildTarget { StandaloneWindows64 = 19 }
    public enum StandaloneBuildSubtarget { Player, Server }

    public struct BuildPlayerOptions
    {
        public string[] scenes { get; set; }
        public string locationPathName { get; set; }
        public BuildTargetGroup targetGroup { get; set; }
        public BuildTarget target { get; set; }
        public int subtarget { get; set; }
        public BuildOptions options { get; set; }
    }

    public static class BuildPipeline { public static Build.Reporting.BuildReport BuildPlayer(BuildPlayerOptions buildPlayerOptions) => null; }
}

namespace UnityEditor.Analytics
{
    public static class AnalyticsSettings
    {
        public static bool enabled { get; set; }
        public static bool initializeOnStartup { get; set; }
    }
}

namespace UnityEditor.Build
{
    public struct NamedBuildTarget { public static readonly NamedBuildTarget Standalone = new NamedBuildTarget(); }
    public class BuildFailedException : Exception { public BuildFailedException(string message) : base(message) { } }
    public interface IOrderedCallback { int callbackOrder { get; } }
    public interface IPreprocessBuildWithReport : IOrderedCallback { void OnPreprocessBuild(Reporting.BuildReport report); }
}

namespace UnityEditor.Build.Reporting
{
    public enum BuildResult { Unknown, Succeeded, Failed, Cancelled }

    public struct BuildSummary
    {
        public BuildResult result => BuildResult.Unknown;
        public int totalErrors => 0;
        public BuildOptions options => BuildOptions.None;
    }

    public sealed class BuildReport : Object { public BuildSummary summary => default; }
}

namespace UnityEditor.SceneManagement
{
    public enum NewSceneSetup { EmptyScene, DefaultGameObjects }
    public enum NewSceneMode { Single, Additive }

    public static class EditorSceneManager
    {
        public static Scene NewScene(NewSceneSetup setup, NewSceneMode mode) => default;
        public static bool SaveScene(Scene scene, string dstScenePath) => false;
    }
}

namespace UnityEditor.Compilation
{
    [Flags]
    public enum AssembliesType { Editor, Player, PlayerWithoutTestAssemblies }

    public class ScriptCompilerOptions { public string[] ResponseFiles { get; set; } }

    public class Assembly
    {
        public string name => "";
        public Assembly[] assemblyReferences => new Assembly[0];
        public ScriptCompilerOptions compilerOptions => new ScriptCompilerOptions();
    }

    public static class CompilationPipeline
    {
        public static Assembly[] GetAssemblies() => new Assembly[0];
        public static Assembly[] GetAssemblies(AssembliesType assembliesType) => new Assembly[0];
        public static string GetAssemblyDefinitionFilePathFromAssemblyName(string assemblyName) => null;
    }
}
