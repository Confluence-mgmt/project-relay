namespace UnityEngine.Rendering.Universal
{
    public abstract class ScriptableRendererData : ScriptableObject { }
    public sealed class PostProcessData : ScriptableObject { }
    public sealed class UniversalRendererData : ScriptableRendererData { public PostProcessData postProcessData { get; set; } }
    public sealed class UniversalAdditionalCameraData : MonoBehaviour { }

    public sealed class UniversalRenderPipelineAsset : RenderPipelineAsset
    {
        public static readonly string packagePath = "Packages/com.unity.render-pipelines.universal";
        public float shadowDistance { get; set; }
        public static UniversalRenderPipelineAsset Create(ScriptableRendererData rendererData = null) => CreateInstance<UniversalRenderPipelineAsset>();
    }

    public static class CameraExtensions
    {
        public static UniversalAdditionalCameraData GetUniversalAdditionalCameraData(this Camera camera) => camera.gameObject.AddComponent<UniversalAdditionalCameraData>();
    }
}
