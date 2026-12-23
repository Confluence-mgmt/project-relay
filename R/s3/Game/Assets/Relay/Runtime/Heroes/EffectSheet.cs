using System;
using UnityEngine;

namespace Relay.Game
{
    /// <summary>
    /// Collects flat pictures out of effects.png and hands them to Unity as one mesh a frame. The arrays are made once. What does not fit is left out.
    /// </summary>
    public sealed class EffectSheet
    {
        public const int Most = 1536;

        private readonly Vector3[] places = new Vector3[Most * 4];
        private readonly Vector2[] pictures = new Vector2[Most * 4];
        private readonly Color32[] colors = new Color32[Most * 4];
        private readonly int[] triangles = new int[Most * 6];
        private readonly Mesh mesh;

        /// <param name="name">Of the mesh.</param>
        /// <param name="isAbove">Whether it is drawn after the heroes.</param>
        public EffectSheet(string name, bool isAbove)
        {
            IsAbove = isAbove;
            for (int i = 0; i < Most; i++)
            {
                int corner = i * 4, at = i * 6;
                triangles[at] = corner;
                triangles[at + 1] = corner + 1;
                triangles[at + 2] = corner + 2;
                triangles[at + 3] = corner;
                triangles[at + 4] = corner + 2;
                triangles[at + 5] = corner + 3;
            }
            mesh = new Mesh { name = name };
            mesh.MarkDynamic();
        }

        public bool IsAbove { get; }

        /// <summary>How many pictures there are in this frame.</summary>
        public int Count { get; private set; }

        public Vector3 Corner(int i) => places[i];
        public Vector2 Picture(int i) => pictures[i];
        public float Strength(int i) => colors[i].a / 255f;

        public void Clear() => Count = 0;

        /// <param name="cell">Which part of the picture.</param>
        /// <param name="middle">Its place in the world.</param>
        /// <param name="along">The whole width as an arrow.</param>
        /// <param name="up">The whole height as an arrow.</param>
        /// <param name="strength">0 is nothing, 1 is all. The shader multiplies colour and cover by it.</param>
        public void Add(in Rect4 cell, Vector3 middle, Vector3 along, Vector3 up, float strength)
        {
            along = along * 0.5f;
            up = up * 0.5f;
            Add(middle - along - up, middle - along + up, middle + along + up, middle + along - up, cell.Left, cell.Right, cell, strength, strength);
        }

        /// <summary>One piece of a ribbon: its two ends, each with a lower and an upper corner.</summary>
        public void Add(Vector3 low, Vector3 high, Vector3 nextHigh, Vector3 nextLow, float from, float to, in Rect4 cell, float strength, float nextStrength)
        {
            if (Count >= Most || strength <= 0.004f && nextStrength <= 0.004f) return;
            int at = Count++ * 4;
            places[at] = low;
            places[at + 1] = high;
            places[at + 2] = nextHigh;
            places[at + 3] = nextLow;
            pictures[at] = new Vector2(from, cell.Bottom);
            pictures[at + 1] = new Vector2(from, cell.Top);
            pictures[at + 2] = new Vector2(to, cell.Top);
            pictures[at + 3] = new Vector2(to, cell.Bottom);
            colors[at] = colors[at + 1] = new Color32(255, 255, 255, (byte)(Mathf.Clamp01(strength) * 255f + 0.5f));
            colors[at + 2] = colors[at + 3] = new Color32(255, 255, 255, (byte)(Mathf.Clamp01(nextStrength) * 255f + 0.5f));
        }

        public void Draw(Material material)
        {
            if (Count == 0) return;
            mesh.Clear(true);
            mesh.SetVertices(places, 0, Count * 4);
            mesh.SetUVs(0, pictures, 0, Count * 4);
            mesh.SetColors(colors, 0, Count * 4);
            mesh.SetTriangles(triangles, 0, Count * 6, 0, true);
            Graphics.RenderMesh(new RenderParams(material), mesh, 0, Matrix4x4.TRS(default, new Quaternion(0f, 0f, 0f, 1f), Vector3.one));
        }

        public void Destroy() => UnityEngine.Object.Destroy(mesh);
    }
}
