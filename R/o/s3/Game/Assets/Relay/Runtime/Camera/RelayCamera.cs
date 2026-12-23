using Relay.Sim;
using UnityEngine;

namespace Relay.Game
{
    /// <summary>
    /// The section 04 view: orthographic, 55 degrees down, north up, never turned, 34 m wide in a centered 16:9 area.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public sealed class RelayCamera : MonoBehaviour
    {
        /// <summary>An orthographic picture does not change with distance. This only has to clear tall scenery.</summary>
        private const float DistanceMetres = 50f;

        private const float FarMetres = 100f;

        [SerializeField] private float worldWidth = CameraFraming.WidestMetres;

        private Vector3 focus;
        private Vector2Int fittedTo;

        /// <summary>Metres of world shown across the picture, kept between 26 and 34.</summary>
        public float WorldWidth
        {
            get => worldWidth;
            set
            {
                worldWidth = CameraFraming.ClampWidth(value);
                Apply();
            }
        }

        /// <summary>Puts this map position in the middle of the picture.</summary>
        public void LookAt(Vec2 map)
        {
            focus = MapSpace.ToUnity(map);
            Apply();
        }

        /// <summary>Sets everything the picture depends on. Safe to call at any time.</summary>
        public void Apply()
        {
            var cam = GetComponent<Camera>();
            fittedTo = TargetSize(cam);
            var (x, y, width, height) = CameraFraming.Viewport(fittedTo.x, fittedTo.y);

            cam.orthographic = true;
            cam.orthographicSize = CameraFraming.HalfHeight(CameraFraming.ClampWidth(worldWidth));
            cam.nearClipPlane = 0.1f;
            cam.farClipPlane = FarMetres;
            cam.rect = new Rect(x, y, width, height);
            // Set last and by hand. Otherwise Unity uses the whole-pixel size of the area and the width drifts a little.
            cam.aspect = CameraFraming.Aspect;

            transform.rotation = Quaternion.Euler(CameraFraming.PitchDegrees, 0f, 0f);
            transform.position = focus - transform.forward * DistanceMetres;
        }

        private void Awake() => Apply();

        private void LateUpdate()
        {
            if (TargetSize(GetComponent<Camera>()) != fittedTo) Apply();
        }

        private static Vector2Int TargetSize(Camera cam)
        {
            RenderTexture target = cam.targetTexture;
            int width = target != null ? target.width : Screen.width;
            int height = target != null ? target.height : Screen.height;
            // A minimized window can report zero.
            return new Vector2Int(Mathf.Max(1, width), Mathf.Max(1, height));
        }
    }
}
