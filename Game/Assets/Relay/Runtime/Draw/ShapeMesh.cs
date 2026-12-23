using System;
using System.Collections.Generic;
using UnityEngine;

namespace Relay.Game
{
    /// <summary>Collects simple shapes into one mesh. Everything is in metres, with Y up. No Unity primitives, so nothing gets a collider.</summary>
    public sealed class ShapeMesh
    {
        public readonly List<Vector3> Vertices = new List<Vector3>();
        public readonly List<Vector3> Normals = new List<Vector3>();
        public readonly List<int> Triangles = new List<int>();

        /// <summary>A block between two corners, without its underside.</summary>
        public ShapeMesh Box(Vector3 low, Vector3 high)
        {
            var a = new Vector3(low.x, low.y, low.z);
            var b = new Vector3(high.x, low.y, low.z);
            var c = new Vector3(high.x, low.y, high.z);
            var d = new Vector3(low.x, low.y, high.z);
            var up = new Vector3(0f, high.y - low.y, 0f);
            Quad(a + up, b + up, c + up, d + up, new Vector3(0f, 1f, 0f));
            Quad(a, b, b + up, a + up, new Vector3(0f, 0f, -1f));
            Quad(b, c, c + up, b + up, new Vector3(1f, 0f, 0f));
            Quad(c, d, d + up, c + up, new Vector3(0f, 0f, 1f));
            Quad(d, a, a + up, d + up, new Vector3(-1f, 0f, 0f));
            return this;
        }

        /// <summary>A round body standing on the origin: a line of (radius, height), from the bottom to the top, turned around the middle.</summary>
        public ShapeMesh Turned(int sides, params (float Radius, float Height)[] line)
        {
            for (int part = 0; part + 1 < line.Length; part++)
            {
                var (radius, height) = line[part];
                var (nextRadius, nextHeight) = line[part + 1];
                for (int side = 0; side < sides; side++)
                {
                    double from = 2 * Math.PI * side / sides, to = 2 * Math.PI * (side + 1) / sides, middle = (from + to) / 2;
                    // At a right angle to the line, outward. Also for a flat top.
                    double rise = nextHeight - height, inward = radius - nextRadius;
                    double length = Math.Sqrt(rise * rise + inward * inward);
                    var normal = new Vector3((float)(Math.Cos(middle) * rise / length), (float)(inward / length), (float)(Math.Sin(middle) * rise / length));
                    Quad(On(radius, from, height), On(radius, to, height), On(nextRadius, to, nextHeight), On(nextRadius, from, nextHeight), normal);
                }
            }
            return this;
        }

        /// <summary>
        /// A flat piece of a ring on the ground, seen from above. It opens toward +Z, to this many degrees on either side.
        /// 180 makes it whole, and an inner radius of 0 makes it a slice.
        /// </summary>
        public ShapeMesh Arc(float inner, float outer, float halfAngleDegrees, int parts)
        {
            double half = halfAngleDegrees * Math.PI / 180, north = Math.PI / 2;
            for (int part = 0; part < parts; part++)
            {
                double from = north - half + 2 * half * part / parts, to = north - half + 2 * half * (part + 1) / parts;
                Quad(On(inner, from, 0f), On(outer, from, 0f), On(outer, to, 0f), On(inner, to, 0f), new Vector3(0f, 1f, 0f));
            }
            return this;
        }

        /// <summary>A flat strip on the ground that begins at the origin and runs 1 m toward +Z, 1 m wide. Scale it to its size.</summary>
        public ShapeMesh Strip() => Quad(
            new Vector3(-0.5f, 0f, 0f), new Vector3(0.5f, 0f, 0f), new Vector3(0.5f, 0f, 1f), new Vector3(-0.5f, 0f, 1f), new Vector3(0f, 1f, 0f));

        /// <summary>A flat bar on the ground from one place to another.</summary>
        public ShapeMesh Bar(Vector3 from, Vector3 to, float thick)
        {
            float x = to.x - from.x, z = to.z - from.z, half = thick / 2f / (float)Math.Sqrt(x * x + z * z);
            var side = new Vector3(z * half, 0f, -x * half);
            return Quad(from - side, from + side, to + side, to - side, new Vector3(0f, 1f, 0f));
        }

        /// <summary>A flat square of 1 m on the ground, with one corner on the origin, toward +X and +Z. For bars, which grow to one side.</summary>
        public ShapeMesh Patch() => Quad(new Vector3(0f, 0f, 0f), new Vector3(1f, 0f, 0f), new Vector3(1f, 0f, 1f), new Vector3(0f, 0f, 1f), new Vector3(0f, 1f, 0f));

        public Mesh ToMesh(string name)
        {
            // The format first: the map has more corners than 16 bits can count.
            var mesh = new Mesh { name = name, indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
            mesh.SetVertices(Vertices);
            mesh.SetNormals(Normals);
            mesh.SetTriangles(Triangles, 0);
            mesh.RecalculateBounds();
            return mesh;
        }

        /// <summary>Four corners in order around the edge, either way. It is seen from the side the normal points to.</summary>
        private ShapeMesh Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 normal)
        {
            int first = Vertices.Count;
            Vertices.Add(a);
            Vertices.Add(b);
            Vertices.Add(c);
            Vertices.Add(d);
            for (int i = 0; i < 4; i++) Normals.Add(normal);
            // Unity shows the side from which the corners go clockwise. The diagonals tell, also when two corners are the same.
            bool isClockwise = Vector3.Dot(Vector3.Cross(c - a, d - b), normal) > 0f;
            Triangles.AddRange(isClockwise
                ? new[] { first, first + 1, first + 2, first, first + 2, first + 3 }
                : new[] { first, first + 2, first + 1, first, first + 3, first + 2 });
            return this;
        }

        private static Vector3 On(float radius, double angle, float height) =>
            new Vector3((float)(Math.Cos(angle) * radius), height, (float)(Math.Sin(angle) * radius));
    }
}
