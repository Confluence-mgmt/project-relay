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

        public T AddComponent<T>() where T : Component
        {
            foreach (RequireComponent needed in typeof(T).GetCustomAttributes(typeof(RequireComponent), true))
                if (!Parts.Any(p => needed.Needed.IsInstanceOfType(p))) Add((Component)Activator.CreateInstance(needed.Needed));
            var part = (T)Activator.CreateInstance(typeof(T));
            Add(part);
            Engine.Call(part, "Awake");
            return part;
        }

        public T GetComponent<T>() => Parts.OfType<T>().FirstOrDefault();

        private void Add(Component part)
        {
            part.gameObject = this;
            Parts.Add(part);
        }
    }

    public class Component : Object
    {
        public GameObject gameObject { get; internal set; }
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
        public Transform Find(string n) => children.FirstOrDefault(c => c.gameObject.name == n);
    }

    public sealed class Camera : Behaviour
    {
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

    public class Renderer : Component { public Material sharedMaterial { get; set; } }

    public sealed class MeshRenderer : Renderer { }

    public sealed class Mesh : Object
    {
        private int corners;
        public Rendering.IndexFormat indexFormat { get; set; }
        public int vertexCount { get; private set; }

        public void SetVertices(List<Vector3> inVertices) => vertexCount = inVertices.Count;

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
        public bool isSupported => true;
        public static int PropertyToID(string name) => name.GetHashCode();
    }

    public sealed class Material : Object
    {
        public Material(Shader shader) { if (shader == null) throw new ArgumentNullException(nameof(shader)); }
        public Material(Material source) { if (source == null) throw new ArgumentNullException(nameof(source)); }
        internal Color Color;
        public void SetColor(int nameID, Color value) => Color = value;
    }

    public sealed class MaterialPropertyBlock
    {
        internal Color Color;
        public void SetColor(int nameID, Color value) => Color = value;
    }

    public class Texture : Object
    {
        public int width { get; protected set; }
        public int height { get; protected set; }
    }

    public sealed class Texture2D : Texture { public static Texture2D whiteTexture { get; } = new Texture2D(); }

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

    public static class Graphics
    {
        public static void RenderMesh(in RenderParams rparams, Mesh mesh, int submeshIndex, Matrix4x4 objectToWorld) =>
            Engine.Shapes.Add(new DrawnShape(mesh.name, objectToWorld, rparams.matProps?.Color ?? rparams.material.Color));
    }

    public static class Resources
    {
        /// <summary>Any file in the Resources folder may be asked for. Whether it is there is only known in Unity.</summary>
        public static T Load<T>(string path) where T : Object, new() => new T { name = path };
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
    public enum ShadowCastingMode { Off, On }
}

namespace UnityEngine.Scripting
{
    [AttributeUsage(AttributeTargets.Assembly)]
    public sealed class AlwaysLinkAssemblyAttribute : Attribute { }
}

namespace UnityEngine.SceneManagement
{
    public static class SceneManager
    {
        public static AsyncOperation LoadSceneAsync(string sceneName)
        {
            Engine.Load(sceneName);
            return new AsyncOperation();
        }
    }
}

namespace UnityEngine.TestTools
{
    [AttributeUsage(AttributeTargets.Method)]
    public sealed class UnityTestAttribute : Attribute { }

    [AttributeUsage(AttributeTargets.Method)]
    public sealed class UnityTearDownAttribute : Attribute { }

    public static class LogAssert
    {
        /// <summary>Here an error is thrown at once, so nothing is left to look at.</summary>
        public static void NoUnexpectedReceived() { }
    }
}
