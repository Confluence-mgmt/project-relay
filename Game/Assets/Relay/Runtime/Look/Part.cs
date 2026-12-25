using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using UnityEngine;

namespace Relay.Game
{
    /// <summary>One piece of the atlas: a frame, a sign, an icon. All sizes are for 1080 lines.</summary>
    public sealed class Part
    {
        internal Part(string name, Rect uv, float width, float height, float pad, float left, float top, float right, float bottom)
        {
            (Name, Uv, Width, Height, Pad) = (name, uv, width, height, pad);
            (Left, Top, Right, Bottom) = (left, top, right, bottom);
        }

        public string Name { get; }

        /// <summary>In the atlas, with its shadow, from the lower left as Unity counts.</summary>
        public Rect Uv { get; }

        /// <summary>Of the thing itself, without its shadow.</summary>
        public float Width { get; }
        public float Height { get; }

        /// <summary>How far its shadow or glow hangs out on each side.</summary>
        public float Pad { get; }

        /// <summary>What never stretches, from the edge of the thing itself.</summary>
        public float Left { get; }
        public float Top { get; }
        public float Right { get; }
        public float Bottom { get; }

        public bool Stretches => Left + Top + Right + Bottom > 0f;
    }

    /// <summary>
    /// All pieces and the one picture they lie in. Tools/unity/atlas.py packs both: Resources/Interface/atlas.png, and atlas.bytes with a line for each piece.
    /// </summary>
    public sealed class PartBook
    {
        public const string File = "Interface/atlas";

        private readonly Dictionary<string, Part> parts = new Dictionary<string, Part>(StringComparer.Ordinal);

        /// <summary>First line: the width and height of the picture, and how many of its points are one at 1080 lines.</summary>
        public PartBook(string table, Texture picture)
        {
            Picture = picture;
            string[] lines = table.Split('\n');
            float[] head = Numbers(lines[0].Split(' '), 0, 3);
            for (int i = 1; i < lines.Length; i++)
            {
                if (lines[i].Length == 0) continue;
                string[] words = lines[i].Split(' ');
                float[] n = Numbers(words, 1, 9);
                float one = head[2];
                var uv = new Rect(n[0] / head[0], 1f - (n[1] + n[3]) / head[1], n[2] / head[0], n[3] / head[1]);
                parts.Add(words[0], new Part(words[0], uv, n[2] / one - 2f * n[4], n[3] / one - 2f * n[4], n[4], n[5], n[6], n[7], n[8]));
            }
        }

        public Texture Picture { get; }
        public int Count => parts.Count;
        public IEnumerable<Part> All => parts.Values;

        /// <summary>Null when there is none. Whoever draws asks once and keeps the answer.</summary>
        public Part Find(string name) => parts.TryGetValue(name, out Part part) ? part : null;

        /// <summary>For a name that is written in our own code. A picture that is missing then is a mistake of ours, and it is better seen at once.</summary>
        public Part Of(string name) => Find(name) ?? throw new ArgumentException($"The atlas has no \"{name}\".", nameof(name));

        public static PartBook Load()
        {
            var table = Resources.Load<TextAsset>(File);
            return new PartBook(Encoding.UTF8.GetString(table.bytes), Resources.Load<Texture2D>(File));
        }

        private static float[] Numbers(string[] words, int from, int count)
        {
            var numbers = new float[count];
            for (int i = 0; i < count; i++) numbers[i] = float.Parse(words[from + i], NumberStyles.Float, CultureInfo.InvariantCulture);
            return numbers;
        }
    }
}
