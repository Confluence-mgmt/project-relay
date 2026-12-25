using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityStandIns;

namespace UnityEngine
{
    public class Object
    {
        internal bool IsDestroyed;
        public string name { get; set; } = "";

        public static void Destroy(Object obj)
        {
            if (obj != null) Engine.Bury(obj);
        }

        public static void DestroyImmediate(Object obj) => Destroy(obj);

        public static T FindAnyObjectByType<T>() where T : Object => Engine.Objects.SelectMany(o => o.Parts).OfType<T>().FirstOrDefault();

        // As in Unity: one that was destroyed is equal to null.
        public static bool operator ==(Object a, Object b) => ReferenceEquals(a, b) || (IsGone(a) && IsGone(b));
        public static bool operator !=(Object a, Object b) => !(a == b);
        public override bool Equals(object other) => ReferenceEquals(this, other);
        public override int GetHashCode() => base.GetHashCode();
        private static bool IsGone(Object o) => o is null || o.IsDestroyed;
    }

    public sealed class GameObject : Object
    {
        internal readonly List<Component> Parts = new List<Component>();

        public GameObject(string name)
        {
            this.name = name;
            transform = new Transform();
            Add(transform);
            Engine.Objects.Add(this);
        }

        public Transform transform { get; }
        public bool activeSelf { get; private set; } = true;

        /// <summary>Here only for things without a script: those would have to stop.</summary>
        public void SetActive(bool value) => activeSelf = value;

        public T AddComponent<T>() where T : Component
        {
            foreach (RequireComponent needed in typeof(T).GetCustomAttributes(typeof(RequireComponent), true))
                if (!Parts.Any(p => needed.Needed.IsInstanceOfType(p))) Add((Component)Activator.CreateInstance(needed.Needed));
            var part = (T)Activator.CreateInstance(typeof(T));
            Add(part);
            Engine.Call(part, "Awake");
            return part;
        }

        public T GetComponent<T>()
        {
            for (int i = 0; i < Parts.Count; i++)
                if (Parts[i] is T part) return part;
            return default;
        }

        private void Add(Component part)
        {
            part.gameObject = this;
            Parts.Add(part);
        }
    }

    public class Component : Object
    {
        public GameObject gameObject { get; internal set; }
        public string tag { get; set; }
        public Transform transform => gameObject.transform;
        public T GetComponent<T>() => gameObject.GetComponent<T>();
    }

    public class Behaviour : Component { }

    public class MonoBehaviour : Behaviour
    {
        internal bool HasStarted;

        public Coroutine StartCoroutine(IEnumerator routine)
        {
            Engine.Begin(routine);
            return new Coroutine();
        }
    }

    public sealed class Transform : Component
    {
        private readonly List<Transform> children = new List<Transform>();

        public Vector3 position { get; set; }
        public Quaternion rotation { get; set; } = new Quaternion(0f, 0f, 0f, 1f);
        public Vector3 forward => rotation * new Vector3(0f, 0f, 1f);
        public void SetParent(Transform parent, bool worldPositionStays) => parent.children.Add(this);
        public Vector3 localPosition { get; private set; }
        public Quaternion localRotation { get; private set; } = new Quaternion(0f, 0f, 0f, 1f);

        public void SetPositionAndRotation(Vector3 position, Quaternion rotation)
        {
            this.position = position;
            this.rotation = rotation;
        }

        /// <summary>Here the world place does not follow.</summary>
        public void SetLocalPositionAndRotation(Vector3 localPosition, Quaternion localRotation)
        {
            this.localPosition = localPosition;
            this.localRotation = localRotation;
        }

        public Transform Find(string n) => children.FirstOrDefault(c => c.gameObject.name == n);
    }

    public enum LightType { Spot, Directional, Point }
    public enum LightShadows { None, Hard, Soft }
    public enum CameraClearFlags { Skybox = 1, SolidColor = 2 }

    public sealed class Light : Behaviour
    {
        public LightType type { get; set; }
        public LightShadows shadows { get; set; }
    }

    public sealed class Camera : Behaviour
    {
        public float depth { get; set; }
        public int cullingMask { get; set; }
        public CameraClearFlags clearFlags { get; set; }
        public Color backgroundColor { get; set; }
        public static Camera main => Engine.Objects.Where(o => o.name == "Main Camera").Select(o => o.GetComponent<Camera>()).LastOrDefault();

        public bool orthographic { get; set; }
        public float orthographicSize { get; set; } = 5f;
        public float nearClipPlane { get; set; }
        public float farClipPlane { get; set; }
        public float aspect { get; set; } = 1f;
        public Rect rect { get; set; } = new Rect(0f, 0f, 1f, 1f);
        public RenderTexture targetTexture { get; set; }

        public Rect pixelRect
        {
            get
            {
                float width = targetTexture != null ? targetTexture.width : Screen.width, height = targetTexture != null ? targetTexture.height : Screen.height;
                return new Rect(rect.x * width, rect.y * height, rect.width * width, rect.height * height);
            }
        }

        public Ray ViewportPointToRay(Vector3 pos)
        {
            var near = new Vector3((pos.x * 2f - 1f) * orthographicSize * aspect, (pos.y * 2f - 1f) * orthographicSize, nearClipPlane);
            return new Ray(transform.position + transform.rotation * near, transform.forward);
        }

        public Ray ScreenPointToRay(Vector3 pos)
        {
            Rect area = pixelRect;
            return ViewportPointToRay(new Vector3((pos.x - area.x) / area.width, (pos.y - area.y) / area.height, 0f));
        }

        public Vector3 WorldToScreenPoint(Vector3 position)
        {
            Vector3 seen = Quaternion.Inverse(transform.rotation) * (position - transform.position);
            Rect area = pixelRect;
            return new Vector3(area.x + (seen.x / (orthographicSize * aspect) + 1f) / 2f * area.width, area.y + (seen.y / orthographicSize + 1f) / 2f * area.height, seen.z);
        }
    }

    public sealed class MeshFilter : Component { public Mesh sharedMesh { get; set; } }

    public class Renderer : Component
    {
        internal readonly Dictionary<int, MaterialPropertyBlock> Blocks = new Dictionary<int, MaterialPropertyBlock>();
        public Material sharedMaterial { get; set; }
        public Material[] sharedMaterials { get; set; }
        public Rendering.ShadowCastingMode shadowCastingMode { get; set; }
        public Bounds localBounds { get; set; }

        public void SetPropertyBlock(MaterialPropertyBlock properties, int materialIndex)
        {
            if (materialIndex < 0 || materialIndex >= sharedMaterials.Length) throw new ArgumentOutOfRangeException(nameof(materialIndex));
            if (!Blocks.TryGetValue(materialIndex, out MaterialPropertyBlock own)) Blocks.Add(materialIndex, own = new MaterialPropertyBlock());
            own.Copy(properties);
        }

        /// <summary>For tests: a number that was given to one of its materials.</summary>
        public float NumberOf(int materialIndex, string name) => Blocks.TryGetValue(materialIndex, out var block) && block.Numbers.TryGetValue(Shader.PropertyToID(name), out float value) ? value : 0f;
    }

    public enum SkinQuality { Auto, Bone1 = 1, Bone2 = 2, Bone4 = 4 }

    public sealed class SkinnedMeshRenderer : Renderer
    {
        public Mesh sharedMesh { get; set; }
        public Transform[] bones { get; set; }
        public Transform rootBone { get; set; }
        public SkinQuality quality { get; set; }

        /// <summary>Not here: nothing is bent without Unity.</summary>
        public void BakeMesh(Mesh mesh) => throw new NotSupportedException();
    }

    public struct BoneWeight
    {
        public int boneIndex0 { get; set; }
        public int boneIndex1 { get; set; }
        public int boneIndex2 { get; set; }
        public int boneIndex3 { get; set; }
        public float weight0 { get; set; }
        public float weight1 { get; set; }
        public float weight2 { get; set; }
        public float weight3 { get; set; }
    }

    /// <summary>A file of the project's Resources folder that ends in .bytes. Here it is read from where it lies.</summary>
    public sealed class TextAsset : Object
    {
        public byte[] bytes => System.IO.File.ReadAllBytes(System.IO.Path.Combine(Resources.Folder(), name + ".bytes"));
    }

    public sealed class MeshRenderer : Renderer { }

    public sealed class Mesh : Object
    {
        private int corners;
        public Rendering.IndexFormat indexFormat { get; set; }
        public int vertexCount { get; private set; }

        public int subMeshCount { get; set; } = 1;
        public Vector3[] vertices => throw new NotSupportedException();
        public Matrix4x4[] bindposes { get; set; }

        public BoneWeight[] boneWeights
        {
            set
            {
                Same(value.Length);
                if (value.Any(w => Math.Abs(w.weight0 + w.weight1 + w.weight2 + w.weight3 - 1f) > 0.01f)) throw new ArgumentException("The weights of a corner are not 1 together.");
            }
        }

        public Bounds bounds { get; set; }
        public void MarkDynamic() { }

        public void Clear(bool keepVertexLayout)
        {
            vertexCount = 0;
            corners = 0;
        }

        public void SetVertices(List<Vector3> inVertices) => vertexCount = inVertices.Count;
        public void SetVertices(Vector3[] inVertices) => vertexCount = inVertices.Length;

        public void SetVertices(Vector3[] inVertices, int start, int length)
        {
            if (start < 0 || start + length > inVertices.Length) throw new ArgumentOutOfRangeException(nameof(length));
            vertexCount = length;
        }

        public void SetNormals(Vector3[] inNormals) => Same(inNormals.Length);
        public void SetTangents(Vector4[] inTangents) => Same(inTangents.Length);
        public void SetUVs(int channel, Vector2[] uvs) => Same(uvs.Length);
        public void SetUVs(int channel, Vector2[] uvs, int start, int length) => Same(length);
        public void SetColors(Color32[] inColors, int start, int length) => Same(length);

        public void SetTriangles(int[] triangles, int submesh) => SetTriangles(triangles, 0, triangles.Length, submesh);

        public void SetTriangles(int[] triangles, int trianglesStart, int trianglesLength, int submesh, bool calculateBounds = true)
        {
            if (submesh >= subMeshCount) throw new ArgumentOutOfRangeException(nameof(submesh));
            corners = trianglesLength;
            if (corners % 3 != 0) throw new ArgumentException("A triangle has three corners.");
            for (int i = trianglesStart; i < trianglesStart + trianglesLength; i++)
                if (triangles[i] < 0 || triangles[i] >= vertexCount) throw new ArgumentException("A triangle has a corner that is not there.");
        }

        private void Same(int count)
        {
            if (count != vertexCount) throw new ArgumentException("As many as there are corners are needed.");
        }

        /// <summary>For tests: what was last given for its corners, and how many of its indices are drawn.</summary>
        public Array Corners { get; private set; }
        public int Drawn { get; private set; }
        private int cornerRoom, indexRoom;

        public void SetVertexBufferParams(int vertexCount, params Rendering.VertexAttributeDescriptor[] attributes) => cornerRoom = vertexCount;

        public void SetVertexBufferData<T>(T[] data, int dataStart, int meshBufferStart, int count, int stream = 0, Rendering.MeshUpdateFlags flags = 0) where T : struct
        {
            if (dataStart + count > data.Length || meshBufferStart + count > cornerRoom) throw new ArgumentOutOfRangeException(nameof(count));
            Corners = data;
        }

        public void SetIndexBufferParams(int indexCount, Rendering.IndexFormat format) => indexRoom = indexCount;

        public void SetIndexBufferData<T>(T[] data, int dataStart, int meshBufferStart, int count, Rendering.MeshUpdateFlags flags = 0) where T : struct
        {
            if (dataStart + count > data.Length || meshBufferStart + count > indexRoom) throw new ArgumentOutOfRangeException(nameof(count));
        }

        public void SetSubMesh(int index, Rendering.SubMeshDescriptor desc, Rendering.MeshUpdateFlags flags = 0)
        {
            if (desc.indexStart + desc.indexCount > indexRoom) throw new ArgumentOutOfRangeException(nameof(desc));
            Drawn = desc.indexCount;
        }

        public void SetNormals(List<Vector3> inNormals)
        {
            if (inNormals.Count != vertexCount) throw new ArgumentException("As many normals as corners are needed.");
        }

        public void SetTriangles(List<int> triangles, int submesh)
        {
            corners = triangles.Count;
            if (corners % 3 != 0 || triangles.Any(i => i < 0 || i >= vertexCount)) throw new ArgumentException("A triangle has a corner that is not there.");
        }

        public void RecalculateBounds() { }
    }

    public sealed class Shader : Object
    {
        /// <summary>For tests: the names of shaders that do not work.</summary>
        public static readonly HashSet<string> Broken = new HashSet<string>();
        public bool isSupported => !Broken.Contains(name);
        public static int PropertyToID(string name) => name.GetHashCode();
    }

    public sealed class Material : Object
    {
        internal Material() { }
        public Shader shader => new Shader { name = "Shader of " + name };
        public Material(Shader shader) { if (shader == null) throw new ArgumentNullException(nameof(shader)); }
        public Material(Material source) { if (source == null) throw new ArgumentNullException(nameof(source)); }
        internal Color Color;
        public void SetColor(int nameID, Color value) => Color = value;
        public void SetColor(string name, Color value) => Color = value;
        private readonly Dictionary<int, float> numbers = new Dictionary<int, float>();
        public void SetFloat(string name, float value) => SetFloat(Shader.PropertyToID(name), value);
        public void SetFloat(int nameID, float value) => numbers[nameID] = value;
        public void SetTexture(string name, Texture value) => SetTexture(Shader.PropertyToID(name), value);
        private Texture main;
        public Texture mainTexture => main ??= new Texture2D(256, 256) { name = name };
        public bool SetPass(int pass)
        {
            Graphics.Current = this;
            return true;
        }

        public void SetTexture(int nameID, Texture value) { if (value == null) throw new ArgumentNullException(nameof(value)); }
        public int renderQueue { get; set; }
        public Texture GetTexture(string name) => null;
        public float GetFloat(string name) => numbers.TryGetValue(Shader.PropertyToID(name), out float value) ? value : 0f;
        public bool IsKeywordEnabled(string keyword) => false;
    }

    public class ScriptableObject : Object
    {
        public static T CreateInstance<T>() where T : ScriptableObject => (T)Activator.CreateInstance(typeof(T));
    }

    public static class RenderSettings
    {
        public static Material skybox { get; set; }
        public static Rendering.AmbientMode ambientMode { get; set; }
        public static Color ambientLight { get; set; }
    }

    public enum ColorSpace { Uninitialized = -1, Gamma, Linear }

    public static class QualitySettings
    {
        public static string[] names => new string[0];
        public static Rendering.RenderPipelineAsset renderPipeline { get; set; }
        public static int GetQualityLevel() => 0;
        public static void SetQualityLevel(int index, bool applyExpensiveChanges) { }
        public static Rendering.RenderPipelineAsset GetRenderPipelineAssetAt(int index) => null;
    }

    public static class JsonUtility { public static T FromJson<T>(string json) => throw new NotSupportedException(); }

    public sealed class MaterialPropertyBlock
    {
        internal Color Color;
        internal readonly Dictionary<int, float> Numbers = new Dictionary<int, float>();
        public void SetColor(int nameID, Color value) => Color = value;
        public void SetFloat(int nameID, float value) => Numbers[nameID] = value;
        public void SetVector(int nameID, Vector4 value) { }

        public void SetVectorArray(int nameID, Vector4[] values)
        {
            if (values.Length == 0) throw new ArgumentException("Unity takes no empty list.");
        }

        internal void Copy(MaterialPropertyBlock other)
        {
            Color = other.Color;
            foreach (var number in other.Numbers) Numbers[number.Key] = number.Value;
        }
    }

    public class Texture : Object
    {
        public int width { get; protected set; }
        public int height { get; protected set; }
    }

    public sealed class Texture2D : Texture
    {
        internal Texture2D() { }
        public Texture2D(int width, int height) { this.width = width; this.height = height; }
        public static Texture2D whiteTexture { get; } = new Texture2D(4, 4);

        public void SetPixels(Color[] colors)
        {
            if (colors.Length != width * height) throw new ArgumentException("One colour for each pixel is needed.");
        }

        public void Apply() { }
    }

    public enum FontStyle { Normal, Bold, Italic, BoldAndItalic }

    public struct CharacterInfo
    {
        public int advance { get; set; }
        public int minX { get; set; }
        public int maxX { get; set; }
        public int minY { get; set; }
        public int maxY { get; set; }
        public Vector2 uvBottomLeft { get; set; }
        public Vector2 uvBottomRight { get; set; }
        public Vector2 uvTopLeft { get; set; }
        public Vector2 uvTopRight { get; set; }
    }

    public sealed class Font : Object
    {
        private readonly HashSet<(char, int)> known = new HashSet<(char, int)>();
        private Material letters;
        private int turn;
        internal Font() { }
        public static event Action<Font> textureRebuilt;

        /// <summary>For tests: how many letters its picture holds before it has to be laid out anew.</summary>
        public int Room { get; set; } = int.MaxValue;

        public int fontSize => 16;
        public int ascent => 15;
        public int lineHeight => 19;
        public Material material => letters ??= new Material { name = "Letters of " + name };

        public void RequestCharactersInTexture(string characters, int size)
        {
            bool isFull = false;
            foreach (char c in characters)
            {
                if (known.Contains((c, size))) continue;
                if (known.Count >= Room)
                {
                    known.Clear();
                    isFull = true;
                }
                known.Add((c, size));
            }
            if (!isFull) return;
            turn++;
            foreach (char c in characters) known.Add((c, size));
            textureRebuilt?.Invoke(this);
        }

        /// <summary>About as wide as Inter, as GUIStyle.CalcSize has it. Its place in the picture tells which letter it is, and changes when they are laid out anew.</summary>
        public bool GetCharacterInfo(char ch, out CharacterInfo info, int size)
        {
            info = default;
            if (!known.Contains((ch, size))) return false;
            int wide = (int)((ch == 'W' || ch == 'M' || ch > '\u2E80' ? 1.01f : 0.62f) * size + 0.5f);
            info.advance = wide;
            if (ch == ' ') return true;
            (info.minX, info.maxX, info.minY, info.maxY) = (0, wide, 0, (int)(size * 0.73f));
            float x = (ch % 64 + turn * 0.25f) / 65f, y = size % 64 / 65f;
            (info.uvBottomLeft, info.uvBottomRight, info.uvTopLeft, info.uvTopRight) = (new Vector2(x, y), new Vector2(x + 0.01f, y), new Vector2(x, y + 0.01f), new Vector2(x + 0.01f, y + 0.01f));
            return true;
        }
    }

    public sealed class RenderTexture : Texture
    {
        public RenderTexture(int width, int height, int depth) { this.width = width; this.height = height; }
    }

    public struct RenderParams
    {
        public RenderParams(Material mat) : this()
        {
            if (mat == null) throw new ArgumentNullException(nameof(mat));
            material = mat;
        }

        public Material material { get; set; }
        public MaterialPropertyBlock matProps { get; set; }
        public Rendering.ShadowCastingMode shadowCastingMode { get; set; }
        public bool receiveShadows { get; set; }
    }

    public static class GL
    {
        public static void PushMatrix() { }
        public static void PopMatrix() { }
        public static void LoadPixelMatrix(float left, float right, float bottom, float top) { }
    }

    public static class Graphics
    {
        internal static Material Current;

        public static void DrawMeshNow(Mesh mesh, Matrix4x4 matrix)
        {
            if (Event.current?.type != EventType.Repaint) throw new InvalidOperationException("Only while Unity repaints: at any other time nobody knows where it lands.");
            if (Current == null) throw new InvalidOperationException("Which material? SetPass first.");
            Engine.Meshes.Add(mesh);
        }

        public static void RenderMesh(in RenderParams rparams, Mesh mesh, int submeshIndex, Matrix4x4 objectToWorld) =>
            Engine.Shapes.Add(new DrawnShape(mesh.name, objectToWorld, rparams.matProps?.Color ?? rparams.material.Color, rparams.material));
    }

    public static class Resources
    {
        public static T[] FindObjectsOfTypeAll<T>() => new T[0];

        /// <summary>Null when the project has no such file, as in Unity. What is in it only a <see cref="TextAsset"/> knows here.</summary>
        public static T Load<T>(string path) where T : Object
        {
            string end = typeof(T) == typeof(TextAsset) ? ".bytes" : typeof(T) == typeof(Shader) ? ".shader" : typeof(T) == typeof(Material) ? ".mat" : typeof(T) == typeof(AudioClip) ? ".wav" : ".png";
            if (typeof(T) == typeof(Font)) end = System.IO.File.Exists(System.IO.Path.Combine(Folder(), path + ".ttf")) ? ".ttf" : ".otf";
            return System.IO.File.Exists(System.IO.Path.Combine(Folder(), path + end)) ? Made<T>(path) : null;
        }

        // Not every kind of thing can be made with new in Unity, so nothing here may ask for that.
        private static T Made<T>(string path) where T : Object
        {
            var made = (T)Activator.CreateInstance(typeof(T), true);
            made.name = path;
            return made;
        }

        internal static string Folder()
        {
            string folder = AppContext.BaseDirectory;
            while (!System.IO.File.Exists(System.IO.Path.Combine(folder, "Relay.slnx"))) folder = System.IO.Path.GetDirectoryName(folder);
            return System.IO.Path.Combine(folder, "Game", "Assets", "Relay", "Resources");
        }
    }

    [AttributeUsage(AttributeTargets.Field)]
    public sealed class SerializeField : Attribute { }

    [AttributeUsage(AttributeTargets.Class, AllowMultiple = true)]
    public sealed class RequireComponent : Attribute
    {
        internal readonly Type Needed;
        public RequireComponent(Type requiredComponent) => Needed = requiredComponent;
    }

    public enum RuntimeInitializeLoadType { AfterSceneLoad, BeforeSceneLoad }

    [AttributeUsage(AttributeTargets.Method)]
    public sealed class RuntimeInitializeOnLoadMethodAttribute : Attribute
    {
        public RuntimeInitializeOnLoadMethodAttribute(RuntimeInitializeLoadType loadType) { }
    }

    public class YieldInstruction { }
    public sealed class Coroutine : YieldInstruction { }
    public class AsyncOperation : YieldInstruction { }

    public sealed class WaitForSecondsRealtime
    {
        internal readonly double Until;
        public WaitForSecondsRealtime(float time) => Until = Time.realtimeSinceStartupAsDouble + time;
    }
}

namespace UnityEngine.Rendering
{
    public enum IndexFormat { UInt16, UInt32 }
    public enum VertexAttribute { Position, Normal, Tangent, Color, TexCoord0, TexCoord1, TexCoord2 }
    public enum VertexAttributeFormat { Float32, Float16, UNorm8 }
    [Flags] public enum MeshUpdateFlags { Default = 0, DontValidateIndices = 1, DontResetBoneBounds = 2, DontNotifyMeshUsers = 4, DontRecalculateBounds = 8 }

    public struct VertexAttributeDescriptor
    {
        public VertexAttributeDescriptor(VertexAttribute attribute = VertexAttribute.Position, VertexAttributeFormat format = VertexAttributeFormat.Float32, int dimension = 3, int stream = 0) { }
    }

    public struct SubMeshDescriptor
    {
        public SubMeshDescriptor(int indexStart, int indexCount) => (this.indexStart, this.indexCount) = (indexStart, indexCount);
        public int indexStart { get; set; }
        public int indexCount { get; set; }
    }

    public enum ShadowCastingMode { Off, On }
    public enum CompareFunction { Disabled, Never, Less, Equal, LessEqual, Greater, NotEqual, GreaterEqual, Always }
    public enum StencilOp { Keep, Zero, Replace, IncrementSaturate, DecrementSaturate, Invert, IncrementWrap, DecrementWrap }
    public enum BlendOp { Add, Subtract, ReverseSubtract, Min, Max }
    public enum AmbientMode { Skybox, Trilight, Flat = 3 }
    public abstract class RenderPipelineAsset : ScriptableObject { }
    public static class GraphicsSettings { public static RenderPipelineAsset defaultRenderPipeline { get; set; } }
}

namespace UnityEngine.Scripting
{
    [AttributeUsage(AttributeTargets.Assembly)]
    public sealed class AlwaysLinkAssemblyAttribute : Attribute { }
}

namespace UnityEngine.SceneManagement
{
    public struct Scene { }

    public static class SceneManager
    {
        public static AsyncOperation LoadSceneAsync(string sceneName)
        {
            Engine.Load(sceneName);
            return new AsyncOperation();
        }
    }
}
