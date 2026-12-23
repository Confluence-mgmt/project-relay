using System;
using NUnit.Framework;

namespace Relay.Game.Tests
{
    public class CameraFramingTests
    {
        [Test]
        public void Numbers_match_section_04()
        {
            Assert.AreEqual(9.5625f, CameraFraming.HalfHeight(34f), 0.0001f);
            Assert.AreEqual(23.35f, CameraFraming.GroundDepth(34f), 0.05f);
        }

        [TestCase(1920, 1080, 0f, 0f, 1f, 1f)]
        [TestCase(1024, 768, 0f, 0.125f, 1f, 0.75f)] // 4:3, bars above and below
        [TestCase(2520, 1080, 0.119048f, 0f, 0.761905f, 1f)] // 21:9, bars left and right
        public void Picture_is_16_by_9_and_centered(int width, int height, float x, float y, float w, float h)
        {
            var area = CameraFraming.Viewport(width, height);
            Assert.AreEqual(x, area.X, 0.0001f);
            Assert.AreEqual(y, area.Y, 0.0001f);
            Assert.AreEqual(w, area.Width, 0.0001f);
            Assert.AreEqual(h, area.Height, 0.0001f);
            Assert.AreEqual(CameraFraming.Aspect, area.Width * width / (area.Height * height), 0.0001f);
        }

        [Test]
        public void Zoom_only_goes_inward()
        {
            Assert.AreEqual(34f, CameraFraming.ClampWidth(50f));
            Assert.AreEqual(30f, CameraFraming.ClampWidth(30f));
            Assert.AreEqual(26f, CameraFraming.ClampWidth(1f));
        }

        [Test]
        public void An_empty_window_is_refused()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => CameraFraming.Viewport(0, 1080));
            Assert.Throws<ArgumentOutOfRangeException>(() => CameraFraming.Viewport(1920, 0));
        }
    }
}
