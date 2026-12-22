using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Relay.Sim;
using UnityEditor;
using UnityEditor.Analytics;
using UnityEditor.Build;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Object = UnityEngine.Object;

namespace Relay.Game.Editor
{
    /// <summary>
    /// Makes the project settings, the render pipeline and the Boot scene through Unity's own API.
    /// scripts/unity-setup.ps1 runs it. A second run changes nothing: what exists is kept, never rebuilt.
    /// To get a fresh Boot scene, delete the old one and run it again.
    /// </summary>
    public static class RelaySetup
    {
        /// <summary>Same as ProjectSettings/ProjectVersion.txt. Another editor rewrites that file on opening, not this.</summary>
        public const string PinnedEditor = "6000.3.31f1";

        /// <summary>Turns on Relay.DevNet, the local-only network. Never in a release build, see WindowsBuild.</summary>
        public const string DevSymbol = "RELAY_DEV";

        public const string BootScenePath = "Assets/Relay/Scenes/Boot.unity";

        private const string RendererPath = "Assets/Relay/Settings/RelayRenderer.asset";
        private const string PipelinePath = "Assets/Relay/Settings/RelayPipeline.asset";
        private const string GroundMaterialPath = "Assets/Relay/Placeholder/Ground.mat";

        /// <summary>The number Unity stores for "Input System Package (New)". 0 is the old one, 2 is both.</summary>
        public const int NewInputSystemOnly = 1;

        public static void Run()
        {
            RequirePinnedEditor();
            SetTextFormats();
            SetPlayerSettings();
            TurnOffAnalytics();
            SetRenderPipeline();
            AddBootScene();
            AssetDatabase.SaveAssets();
            Debug.Log("Relay setup: OK");
        }

        public static void RequirePinnedEditor()
        {
            if (Application.unityVersion != PinnedEditor)
                throw new InvalidOperationException($"This project needs Unity {PinnedEditor}, not {Application.unityVersion}.");
        }

        public static int ActiveInputHandler() => InputHandlerProperty().intValue;

        public static string[] DevelopmentSymbols()
        {
            PlayerSettings.GetScriptingDefineSymbols(NamedBuildTarget.Standalone, out string[] symbols);
            return symbols;
        }

        private static void SetTextFormats()
        {
            EditorSettings.serializationMode = SerializationMode.ForceText;
            EditorSettings.lineEndingsForNewScripts = LineEndingsMode.Unix;
            VersionControlSettings.mode = "Visible Meta Files";
        }

        private static void SetPlayerSettings()
        {
            PlayerSettings.companyName = "Project Relay";
            PlayerSettings.productName = "Project Relay";
            PlayerSettings.bundleVersion = "0.1.0";
            PlayerSettings.colorSpace = ColorSpace.Linear;
            PlayerSettings.defaultScreenWidth = 1920;
            PlayerSettings.defaultScreenHeight = 1080;
            PlayerSettings.resizableWindow = true;
            // An online match goes on while the player looks at another window.
            PlayerSettings.runInBackground = true;
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Standalone, ScriptingImplementation.Mono2x);
            // .NET Standard 2.1, the same as the shared code (docs/decisions/0002).
            PlayerSettings.SetApiCompatibilityLevel(NamedBuildTarget.Standalone, ApiCompatibilityLevel.NET_Standard);

            SerializedProperty input = InputHandlerProperty();
            if (input.intValue != NewInputSystemOnly)
            {
                input.intValue = NewInputSystemOnly;
                input.serializedObject.ApplyModifiedPropertiesWithoutUndo();
            }

            string[] symbols = DevelopmentSymbols();
            if (!symbols.Contains(DevSymbol))
                PlayerSettings.SetScriptingDefineSymbols(NamedBuildTarget.Standalone, symbols.Append(DevSymbol).ToArray());
        }

        /// <summary>
        /// Unity Analytics stays out of the game. The older hardware statistics switch (submitAnalytics) has no public
        /// setting in this Unity version, so it is left as Unity has it.
        /// </summary>
        private static void TurnOffAnalytics()
        {
            AnalyticsSettings.enabled = false;
            AnalyticsSettings.initializeOnStartup = false;
        }

        /// <summary>Unity has no public setting for this, so it is read and written by its stored name.</summary>
        private static SerializedProperty InputHandlerProperty()
        {
            // The live settings, not the file: on the very first run the file may not be there yet.
            PlayerSettings settings = Resources.FindObjectsOfTypeAll<PlayerSettings>().First();
            return new SerializedObject(settings).FindProperty("activeInputHandler")
                ?? throw new InvalidOperationException("The player settings have no activeInputHandler in this Unity version.");
        }

        private static void SetRenderPipeline()
        {
            var renderer = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(RendererPath);
            if (renderer == null)
            {
                // The same steps as Unity's own menu item, UniversalRenderPipelineAsset.CreateRendererAsset in URP 17.3.
                renderer = ScriptableObject.CreateInstance<UniversalRendererData>();
                renderer.postProcessData = Load<PostProcessData>(
                    UniversalRenderPipelineAsset.packagePath + "/Runtime/Data/PostProcessData.asset");
                Create(renderer, RendererPath);
                ResourceReloader.ReloadAllNullIn(renderer, UniversalRenderPipelineAsset.packagePath);
                EditorUtility.SetDirty(renderer);
            }

            var pipeline = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(PipelinePath);
            if (pipeline == null)
            {
                pipeline = UniversalRenderPipelineAsset.Create(renderer);
                // The camera sits 50 m from the ground it shows. The usual 50 m would cut shadows off mid-screen.
                pipeline.shadowDistance = 80f;
                Create(pipeline, PipelinePath);
            }

            GraphicsSettings.defaultRenderPipeline = pipeline;
            int level = QualitySettings.GetQualityLevel();
            for (int i = 0; i < QualitySettings.names.Length; i++)
            {
                QualitySettings.SetQualityLevel(i, false);
                QualitySettings.renderPipeline = pipeline;
            }
            QualitySettings.SetQualityLevel(level, false);
        }

        private static void AddBootScene()
        {
            if (!File.Exists(BootScenePath)) CreateBootScene();

            List<EditorBuildSettingsScene> scenes = EditorBuildSettings.scenes.ToList();
            if (scenes.Count > 0 && scenes[0].path == BootScenePath && scenes[0].enabled) return;
            scenes.RemoveAll(s => s.path == BootScenePath);
            scenes.Insert(0, new EditorBuildSettingsScene(BootScenePath, true));
            EditorBuildSettings.scenes = scenes.ToArray();
        }

        private static void CreateBootScene()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            RenderSettings.skybox = null;
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.45f, 0.48f, 0.5f);

            AddGround();

            var sun = new GameObject("Sun").AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.shadows = LightShadows.Soft;
            sun.transform.rotation = Quaternion.Euler(50f, -30f, 0f);

            // Draws nothing but black over the whole window, first. The game picture then covers all but the bars.
            Camera bars = AddCamera("Bars Camera", Color.black);
            bars.depth = -10f;
            bars.cullingMask = 0;
            bars.orthographic = true;

            Camera main = AddCamera("Main Camera", new Color(0.05f, 0.12f, 0.09f));
            main.tag = "MainCamera";
            var view = main.gameObject.AddComponent<RelayCamera>();
            view.LookAt(default);

            new GameObject("Boot").AddComponent<BootScene>().View = view;

            EnsureFolder(BootScenePath);
            if (!EditorSceneManager.SaveScene(scene, BootScenePath))
                throw new InvalidOperationException($"{BootScenePath} could not be saved.");
        }

        private static void AddGround()
        {
            var material = AssetDatabase.LoadAssetAtPath<Material>(GroundMaterialPath);
            if (material == null)
            {
                material = new Material(Load<Shader>(UniversalRenderPipelineAsset.packagePath + "/Shaders/Lit.shader"));
                material.SetColor("_BaseColor", new Color(0.42f, 0.44f, 0.4f));
                material.SetFloat("_Smoothness", 0f);
                Create(material, GroundMaterialPath);
            }

            const float planeMetres = 10f; // Unity's plane is 10 by 10 m at scale 1.
            GameObject ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.name = "Crossroads Placeholder";
            // The server and the shared code decide where a hero can walk. Unity physics has no say.
            Object.DestroyImmediate(ground.GetComponent<Collider>());
            Vector3 corner = MapSpace.ToUnity(new Vec2(Crossroads.HalfWidthMm, Crossroads.HalfHeightMm));
            ground.transform.localScale = new Vector3(2f * corner.x / planeMetres, 1f, 2f * corner.z / planeMetres);
            ground.GetComponent<MeshRenderer>().sharedMaterial = material;
        }

        private static Camera AddCamera(string name, Color background)
        {
            var camera = new GameObject(name).AddComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = background;
            camera.GetUniversalAdditionalCameraData(); // Adds the part URP keeps its own camera settings in.
            return camera;
        }

        private static T Load<T>(string path) where T : Object
        {
            T asset = AssetDatabase.LoadAssetAtPath<T>(path);
            return asset != null ? asset : throw new InvalidOperationException($"{path} is missing or did not import.");
        }

        private static void Create(Object asset, string path)
        {
            EnsureFolder(path);
            AssetDatabase.CreateAsset(asset, path);
        }

        private static void EnsureFolder(string assetPath)
        {
            string folder = "Assets";
            string[] parts = assetPath.Split('/');
            for (int i = 1; i < parts.Length - 1; i++)
            {
                string child = folder + "/" + parts[i];
                if (!AssetDatabase.IsValidFolder(child)) AssetDatabase.CreateFolder(folder, parts[i]);
                folder = child;
            }
        }
    }
}
