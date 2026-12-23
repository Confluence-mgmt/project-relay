using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Relay.Game.Tests
{
    public class CameraTests
    {
        private const float ToleranceMetres = 0.05f;

        private RenderTexture target;

        [UnityTearDown]
        public IEnumerator CleanUp()
        {
            if (Camera.main != null) Camera.main.targetTexture = null;
            if (target != null) Object.Destroy(target);
            yield return null;
        }

        /// <summary>SPEC section 26, T23, measured on the real camera in the Boot scene.</summary>
        [UnityTest]
        public IEnumerator T23_wide_view()
        {
            yield return SceneManager.LoadSceneAsync("Boot");
            Camera cam = Camera.main;
            Assert.IsNotNull(cam.GetComponent<RelayCamera>());

            // 16:9, 4:3, 21:9, and a size that does not divide evenly.
            foreach (var size in new[] { (1920, 1080), (1024, 768), (2560, 1080), (1366, 768) })
            {
                var old = target;
                target = new RenderTexture(size.Item1, size.Item2, 24);
                cam.targetTexture = target;
                if (old != null) Object.Destroy(old);
                yield return null; // The camera notices the new size at the end of a frame.
                yield return null;

                Vector3 bottomLeft = Ground(cam, 0f, 0f);
                Vector3 topRight = Ground(cam, 1f, 1f);
                Assert.AreEqual(34f, topRight.x - bottomLeft.x, ToleranceMetres, $"width at {size}");
                Assert.AreEqual(23.35f, topRight.z - bottomLeft.z, ToleranceMetres, $"depth at {size}");
                Assert.AreEqual(0f, Ground(cam, 0.5f, 0.5f).magnitude, ToleranceMetres, $"middle at {size}");

                // The picture itself is a centered 16:9 area, give or take one pixel.
                Rect area = cam.pixelRect;
                Assert.AreEqual(area.width, area.height * 16f / 9f, 2f, $"shape at {size}");
                Assert.AreEqual(size.Item1 / 2f, area.center.x, 1f, $"center at {size}");
                Assert.AreEqual(size.Item2 / 2f, area.center.y, 1f, $"center at {size}");
            }
        }

        private static Vector3 Ground(Camera cam, float x, float y)
        {
            Ray ray = cam.ViewportPointToRay(new Vector3(x, y, 0f));
            return ray.origin - ray.direction * (ray.origin.y / ray.direction.y);
        }
    }
}
