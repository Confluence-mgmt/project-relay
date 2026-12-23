using System;
using Relay.Sim;
using UnityEngine;

namespace Relay.Game
{
    /// <summary>Map millimetres to Unity metres and back (SPEC section 17): map (x, y) is Unity (x, 0, y).</summary>
    public static class MapSpace
    {
        private const float MmPerMetre = 1000f;

        public static Vector3 ToUnity(Vec2 map) => new Vector3(map.X / MmPerMetre, 0f, map.Y / MmPerMetre);

        /// <summary>The nearest whole millimetre. Height is ignored.</summary>
        public static Vec2 ToMap(Vector3 world) => new Vec2(ToMm(world.x), ToMm(world.z));

        private static int ToMm(float metres) => checked((int)Math.Round((double)metres * MmPerMetre));
    }
}
