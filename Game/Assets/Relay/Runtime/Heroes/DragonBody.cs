using System;
using UnityEngine;

namespace Relay.Game
{
    /// <summary>The skin of the dragon, stretched out. Tools/unity/bake.py makes the file. RelayDragon.shader bends it along a <see cref="DragonShape"/>.</summary>
    public sealed class DragonBody
    {
        private readonly Vector3[] corners; // to the right, up and ahead of the middle of its slice
        private readonly Vector2[] down;    // 0 at the neck, 1 at the end of the tail, -1 for the head, which does not bend
        private readonly Color32[] colors;  // finished, light and all
        private readonly int[] triangles;

        public DragonBody(byte[] file)
        {
            var read = new ByteReader(file, "RDR1");
            corners = new Vector3[read.Int()];
            triangles = new int[read.Int()];
            Length = read.Float();
            down = new Vector2[corners.Length];
            colors = new Color32[corners.Length];
            for (int i = 0; i < corners.Length; i++)
            {
                corners[i] = read.Vector();
                down[i] = new Vector2(read.Float(), 0f);
            }
            for (int i = 0; i < colors.Length; i++) colors[i] = new Color32(read.Byte(), read.Byte(), read.Byte(), read.Byte());
            for (int i = 0; i < triangles.Length; i++) triangles[i] = (ushort)read.Short();
            read.End();
        }

        /// <summary>Of its body behind the neck, in metres.</summary>
        public float Length { get; }

        public int CornerCount => corners.Length;
        public int[] Triangles => triangles;
        public bool IsHead(int corner) => down[corner].x < 0f;
        public Color32 ColorOf(int corner) => colors[corner];

        public Mesh ToMesh()
        {
            var mesh = new Mesh { name = "Dragon" };
            mesh.SetVertices(corners);
            mesh.SetUVs(0, down);
            mesh.SetColors(colors, 0, colors.Length);
            mesh.SetTriangles(triangles, 0);
            // The shader puts it somewhere else, so Unity must never think that it is out of the picture.
            mesh.bounds = new Bounds(default, new Vector3(400f, 40f, 400f));
            return mesh;
        }

        /// <summary>Where a corner is in the world. What the shader does.</summary>
        public Vector3 Corner(int i, DragonShape shape)
        {
            Vector3 way = corners[i] * shape.Grown;
            if (down[i].x < 0f) return shape.HeadPlace + shape.HeadRight * way.x + shape.HeadUp * way.y + Vector3.Cross(shape.HeadRight, shape.HeadUp) * way.z;
            float at = down[i].x * (DragonShape.Slices - 1);
            int slice = Math.Min(DragonShape.Slices - 2, (int)at);
            float share = at - slice;
            Vector3 right = Between(shape.Right), up = Between(shape.Up);
            return Between(shape.Middle) + right * way.x + up * way.y + Vector3.Cross(right, up) * way.z;

            Vector3 Between(Vector4[] all) => new Vector3(all[slice].x + (all[slice + 1].x - all[slice].x) * share, all[slice].y + (all[slice + 1].y - all[slice].y) * share, all[slice].z + (all[slice + 1].z - all[slice].z) * share);
        }
    }
}
