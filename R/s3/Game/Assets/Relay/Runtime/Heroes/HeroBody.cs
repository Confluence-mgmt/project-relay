using System;
using UnityEngine;

namespace Relay.Game
{
    /// <summary>
    /// The body of a hero: its bones and its skin. Every bone rests straight, so the place of a corner is the place of the bone and
    /// the turned way from the joint to the corner. Tools/unity/bake.py makes the file.
    /// </summary>
    public sealed class HeroBody
    {
        private const float Whole = 32767f, WholeByte = 255f;

        private readonly Vector3[] corners;
        private readonly short[] normals, tangents;
        private readonly Vector2[] uvs;
        private readonly BoneWeight[] weights;
        private readonly int[][] parts; // skin, hair

        public HeroBody(byte[] file)
        {
            var read = new ByteReader(file, "RBD1");
            int bones = read.Int(), count = read.Int();
            Names = new string[bones];
            Parents = new int[bones];
            Joints = new Vector3[bones];
            for (int i = 0; i < bones; i++)
            {
                Names[i] = read.Text();
                Parents[i] = read.Short();
                Joints[i] = read.Vector();
                // The places are worked out in this order, a parent before what hangs on it.
                if (Parents[i] >= i) throw new ArgumentException($"{Names[i]} comes before its parent.");
            }
            for (int side = 0; side < 2; side++)
            {
                Hands[side] = read.Short();
                Knuckles[side] = read.Vector();
            }
            Pelvis = Bone("pelvis");

            corners = read.Vectors(count);
            normals = read.Shorts(count * 3);
            tangents = read.Shorts(count * 4);
            uvs = new Vector2[count];
            for (int i = 0; i < count; i++) uvs[i] = new Vector2(read.Float(), read.Float());
            weights = new BoneWeight[count];
            for (int i = 0; i < count; i++)
            {
                weights[i].boneIndex0 = read.Byte();
                weights[i].boneIndex1 = read.Byte();
                weights[i].boneIndex2 = read.Byte();
                weights[i].boneIndex3 = read.Byte();
            }
            for (int i = 0; i < count; i++)
            {
                weights[i].weight0 = read.Byte() / WholeByte;
                weights[i].weight1 = read.Byte() / WholeByte;
                weights[i].weight2 = read.Byte() / WholeByte;
                weights[i].weight3 = read.Byte() / WholeByte;
            }
            parts = new int[2][];
            for (int part = 0; part < parts.Length; part++)
            {
                parts[part] = new int[read.Int()];
                for (int i = 0; i < parts[part].Length; i++) parts[part][i] = (ushort)read.Short();
            }
            read.End();
        }

        public string[] Names { get; }

        /// <summary>The bone each one hangs on. -1 for the root. A parent comes before its children.</summary>
        public int[] Parents { get; }

        /// <summary>Where each bone begins when he stands at rest.</summary>
        public Vector3[] Joints { get; }

        public int Pelvis { get; }

        /// <summary>The bones of the left and the right hand.</summary>
        public int[] Hands { get; } = new int[2];

        /// <summary>From the wrist to the point of the fist that hits, left and right.</summary>
        public Vector3[] Knuckles { get; } = new Vector3[2];

        public int Bone(string name)
        {
            int at = Array.IndexOf(Names, name);
            return at >= 0 ? at : throw new ArgumentException($"The body has no {name}.");
        }

        /// <summary>For each bone whether it is this one or hangs on it.</summary>
        public bool[] From(int bone)
        {
            var under = new bool[Names.Length];
            for (int i = 0; i < under.Length; i++) under[i] = i == bone || Parents[i] >= 0 && under[Parents[i]];
            return under;
        }

        /// <summary>For each bone whether this one hangs on it, or is it. To know where one bone is, only those are needed.</summary>
        public bool[] To(int bone)
        {
            var over = new bool[Names.Length];
            for (int i = bone; i >= 0; i = Parents[i]) over[i] = true;
            return over;
        }

        /// <summary>
        /// The skin for a SkinnedMeshRenderer: part 0 is he, part 1 his hair. Parts 2 and 3 are both once more, for the light
        /// around him, and part 4 he without the hair, for the light on him.
        /// </summary>
        /// <param name="hasLight">Without it there are only the first two parts.</param>
        public Mesh ToMesh(bool hasLight = true)
        {
            int count = corners.Length;
            var normal = new Vector3[count];
            var tangent = new Vector4[count];
            for (int i = 0; i < count; i++)
            {
                normal[i] = new Vector3(normals[i * 3] / Whole, normals[i * 3 + 1] / Whole, normals[i * 3 + 2] / Whole);
                tangent[i] = new Vector4(tangents[i * 4] / Whole, tangents[i * 4 + 1] / Whole, tangents[i * 4 + 2] / Whole, tangents[i * 4 + 3] < 0 ? -1f : 1f);
            }
            var rest = new Matrix4x4[Joints.Length];
            for (int i = 0; i < rest.Length; i++) rest[i] = Matrix4x4.TRS(Joints[i] * -1f, new Quaternion(0f, 0f, 0f, 1f), Vector3.one);
            var whole = new int[parts[0].Length + parts[1].Length];
            parts[0].CopyTo(whole, 0);
            parts[1].CopyTo(whole, parts[0].Length);

            var mesh = new Mesh { name = "Hero Body" };
            mesh.SetVertices(corners);
            mesh.SetNormals(normal);
            mesh.SetTangents(tangent);
            mesh.SetUVs(0, uvs);
            mesh.boneWeights = weights;
            mesh.bindposes = rest;
            mesh.subMeshCount = hasLight ? 5 : 2;
            mesh.SetTriangles(parts[0], 0);
            mesh.SetTriangles(parts[1], 1);
            if (hasLight)
            {
                mesh.SetTriangles(whole, 2);
                mesh.SetTriangles(whole, 3);
                mesh.SetTriangles(parts[0], 4);
            }
            mesh.RecalculateBounds();
            return mesh;
        }

        public int CornerCount => corners.Length;

        /// <summary>Where a corner of the skin is in this pose, seen from the hero. What Unity's skinning does.</summary>
        public Vector3 Corner(int i, BonePlaces at)
        {
            BoneWeight w = weights[i];
            return On(w.boneIndex0) * w.weight0 + On(w.boneIndex1) * w.weight1 + On(w.boneIndex2) * w.weight2 + On(w.boneIndex3) * w.weight3;

            Vector3 On(int bone) => at.Places[bone] + at.Turns[bone] * (corners[i] - Joints[bone]);
        }

        public Vector2 PictureOf(int i) => uvs[i];
        public int[] Part(int i) => parts[i];
    }
}
