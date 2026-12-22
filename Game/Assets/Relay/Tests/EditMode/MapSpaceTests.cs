using NUnit.Framework;
using Relay.Sim;
using UnityEngine;

namespace Relay.Game.Tests
{
    public class MapSpaceTests
    {
        [Test]
        public void Map_x_y_becomes_unity_x_0_y()
        {
            Vector3 world = MapSpace.ToUnity(new Vec2(-68_000, 2_500));
            Assert.AreEqual(-68f, world.x);
            Assert.AreEqual(0f, world.y);
            Assert.AreEqual(2.5f, world.z);
        }

        [Test]
        public void Every_corner_comes_back_to_the_same_millimetre()
        {
            foreach (int x in new[] { -72_000, -71_999, -1, 0, 1, 33_333, 72_000 })
                foreach (int y in new[] { -40_000, -39_999, -1, 0, 1, 12_345, 40_000 })
                    Assert.AreEqual(new Vec2(x, y), MapSpace.ToMap(MapSpace.ToUnity(new Vec2(x, y))));
        }

        [Test]
        public void Height_is_ignored() =>
            Assert.AreEqual(new Vec2(1_000, 2_000), MapSpace.ToMap(new Vector3(1f, 9f, 2f)));
    }
}
