using System;
using System.Runtime.InteropServices;
using UnityEngine;
using UnityEngine.Rendering;

namespace Relay.Game
{
    /// <summary>What happens to a picture on its way to the screen. The default does nothing.</summary>
    public struct IconLook
    {
        /// <summary>Corners cut off by so much. As much as half its size makes it round.</summary>
        public float Cut;

        public bool IsRound;

        /// <summary>0 all colours, 1 none.</summary>
        public float Grey;

        /// <summary>0 as it is, 1 black.</summary>
        public float Dark;

        /// <summary>The share of the time that is still to run. That part, clockwise up to the top, is darker.</summary>
        public float Wait;

        /// <summary>A dark edge and a little light from above, as if it lay in its frame.</summary>
        public bool IsInlaid;
    }

    /// <summary>
    /// Draws the interface as one mesh: the pieces of the atlas, plain shapes and letters, all in the order in which they were asked for, with one draw. It makes no
    /// new object on a frame. All places are pixels of the window from its top left, as <see cref="HudPen"/> has them.
    /// <para>In OnGUI, when Unity repaints: <see cref="Begin"/>, whatever there is to draw, <see cref="End"/>. What HudPen draws before and after lies below and above.
    /// Why like this: docs/design/SCREEN-IN-UNITY.md.</para>
    /// </summary>
    public sealed class PartPen
    {
        /// <summary>As many as 16 bits can count, four corners each. The fullest picture of the plan has about 1,700.</summary>
        public const int MostQuads = 16_383;

        private const int SmallestPixels = 10; // still to be read, as in HudPen

        // What the shader does with a quad, see RelayPen.shader.
        private const float Plain = 0f, Picture = 1f, Letter = 2f, RingOf = 5f, GlowOf = 6f;

        [StructLayout(LayoutKind.Sequential)]
        public struct Corner
        {
            public Vector3 At;
            public Color32 Ink;

            /// <summary>Where in the picture, which kind, and how grey.</summary>
            public Vector4 From;

            /// <summary>From the middle of the shape, and half its size. Of a letter: its place in the picture of letters.</summary>
            public Vector4 Shape;

            /// <summary>Corner, line, share of the time, dark. Of a letter: how wide its edge is.</summary>
            public Vector4 How;
        }

        private struct Written
        {
            public string Text;
            public Face Face;
            public int Pixels, FirstQuad, Quads;

            // All that decides where its corners are and what is in them.
            public Rect Where;
            public Color Above, Below;
            public TextAnchor Side;
            public float Edge, Scale;

            public bool IsSame(in Written other) => FirstQuad == other.FirstQuad && Pixels == other.Pixels && Face == other.Face && Side == other.Side && Edge == other.Edge && Scale == other.Scale
                && Where.x == other.Where.x && Where.y == other.Where.y && Where.width == other.Where.width && Where.height == other.Where.height && Above == other.Above && Below == other.Below && Text == other.Text;
        }

        private static readonly VertexAttributeDescriptor[] Layout =
        {
            new VertexAttributeDescriptor(VertexAttribute.Position, VertexAttributeFormat.Float32, 3), new VertexAttributeDescriptor(VertexAttribute.Color, VertexAttributeFormat.UNorm8, 4),
            new VertexAttributeDescriptor(VertexAttribute.TexCoord0, VertexAttributeFormat.Float32, 4), new VertexAttributeDescriptor(VertexAttribute.TexCoord1, VertexAttributeFormat.Float32, 4),
            new VertexAttributeDescriptor(VertexAttribute.TexCoord2, VertexAttributeFormat.Float32, 4),
        };

        private const MeshUpdateFlags Quietly = MeshUpdateFlags.DontValidateIndices | MeshUpdateFlags.DontRecalculateBounds | MeshUpdateFlags.DontNotifyMeshUsers | MeshUpdateFlags.DontResetBoneBounds;

        private static readonly string[] Names = { "_Text", "_Strong", "_Show" };

        private readonly Mesh mesh;
        private readonly Material material;
        private readonly PartBook book;
        private Corner[] corners = new Corner[4 * 512];
        private Written[] texts = new Written[64];
        private int quads, textCount, lastTexts, room;
        private bool areLettersOld;

        /// <param name="shader">Relay/Pen.</param>
        public PartPen(PartBook book, Shader shader)
        {
            this.book = book;
            material = new Material(shader);
            if (book.Picture != null) material.SetTexture("_Atlas", book.Picture);
            mesh = new Mesh { name = "Interface" };
            mesh.MarkDynamic();
            Font.textureRebuilt += Rebuilt;
        }

        /// <summary>Throws when the graphics card cannot do it. Then the old look is there.</summary>
        public static PartPen Load()
        {
            var shader = Resources.Load<Shader>("Interface/RelayPen");
            if (shader == null || !shader.isSupported) throw new NotSupportedException("This graphics card cannot draw the new look.");
            return new PartPen(PartBook.Load(), shader);
        }

        /// <summary>For tests: every text with its place, size in pixels, colour, letters and side.</summary>
        public static Action<Rect, string, int, Color, Face, TextAnchor> Watch { get; set; }

        public PartBook Book => book;

        /// <summary>Pixels for one at 1080 lines.</summary>
        public float Scale { get; set; } = 1f;

        /// <summary>How many quads there are since <see cref="Begin"/>.</summary>
        public int Quads => quads;

        public void Begin(float scale)
        {
            Scale = scale;
            lastTexts = textCount;
            quads = textCount = 0;
        }

        /// <summary>A place inside another one, as <see cref="HudPen.Place"/>.</summary>
        public Rect Place(Rect inside, float x, float y, float width, float height) => new Rect(inside.x + x * Scale, inside.y + y * Scale, width * Scale, height * Scale);

        // ---- pieces of the atlas ---------------------------------------------------------------------------------------------------------

        /// <param name="where">The thing itself. Its shadow comes on top of that.</param>
        /// <param name="ink">Its colours are multiplied with this. White leaves them.</param>
        public void Draw(Part part, Rect where, Color ink)
        {
            if (!part.Stretches)
            {
                float pad = part.Pad, wide = where.width / part.Width, high = where.height / part.Height;
                Quad(Outside(where, pad * wide, pad * high), part.Uv, ink, ink, Picture, default, default);
                return;
            }
            // In a place that is smaller than its two corners together, the corners become smaller.
            float fit = Mathf.Min(1f, Mathf.Min(where.width / ((part.Left + part.Right) * Scale + 0.01f), where.height / ((part.Top + part.Bottom) * Scale + 0.01f))), one = Scale * fit;
            float wideAll = part.Width + 2f * part.Pad, highAll = part.Height + 2f * part.Pad;
            float x0 = where.x - part.Pad * one, x1 = where.x + part.Left * one, x2 = where.xMax - part.Right * one, x3 = where.xMax + part.Pad * one;
            float y0 = where.y - part.Pad * one, y1 = where.y + part.Top * one, y2 = where.yMax - part.Bottom * one, y3 = where.yMax + part.Pad * one;
            float u1 = (part.Pad + part.Left) / wideAll, u2 = 1f - (part.Pad + part.Right) / wideAll, v1 = (part.Pad + part.Top) / highAll, v2 = 1f - (part.Pad + part.Bottom) / highAll;
            Row(part.Uv, x0, x1, x2, x3, y0, y1, u1, u2, 0f, v1, ink);
            Row(part.Uv, x0, x1, x2, x3, y1, y2, u1, u2, v1, v2, ink);
            Row(part.Uv, x0, x1, x2, x3, y2, y3, u1, u2, v2, 1f, ink);
        }

        private void Row(Rect uv, float x0, float x1, float x2, float x3, float top, float bottom, float u1, float u2, float v0, float v1, Color ink)
        {
            if (bottom - top < 0.01f) return;
            Cell(uv, x0, x1, top, bottom, 0f, u1, v0, v1, ink);
            Cell(uv, x1, x2, top, bottom, u1, u2, v0, v1, ink);
            Cell(uv, x2, x3, top, bottom, u2, 1f, v0, v1, ink);
        }

        // From above, as the window counts. The picture counts from below.
        private void Cell(Rect uv, float left, float right, float top, float bottom, float u0, float u1, float v0, float v1, Color ink)
        {
            if (right - left < 0.01f) return;
            Quad(new Rect(left, top, right - left, bottom - top), new Rect(uv.x + u0 * uv.width, uv.y + (1f - v1) * uv.height, (u1 - u0) * uv.width, (v1 - v0) * uv.height), ink, ink, Picture, default, default);
        }

        /// <summary>A picture that is masked, greyed or waits. Its frame is another piece, and comes after it.</summary>
        public void Icon(Part part, Rect where, in IconLook look, Color ink)
        {
            float corner = look.IsRound ? where.width / 2f : -look.Cut * Scale;
            Quad(where, part.Uv, ink, ink, Picture, new Vector4(0f, 0f, where.width / 2f, where.height / 2f), new Vector4(corner, look.IsInlaid ? Scale : 0f, look.Wait, look.Dark), look.Grey);
        }

        // ---- plain shapes ----------------------------------------------------------------------------------------------------------------

        public void Fill(Rect where, Color ink) => Quad(where, default, ink, ink, Plain, default, default);

        /// <summary>From one colour at the top to another one at the bottom.</summary>
        public void Fill(Rect where, Color above, Color below) => Quad(where, default, above, below, Plain, default, default);

        /// <param name="corner">Above 0 it is round, below 0 it is cut off.</param>
        /// <param name="line">The thickness of a mere outline. 0 fills it.</param>
        public void Round(Rect where, Color ink, float corner, float line = 0f) =>
            Quad(Outside(where, 1f, 1f), default, ink, ink, Plain, new Vector4(0f, 0f, where.width / 2f, where.height / 2f), new Vector4(corner * Scale, line == 0f ? 0f : Mathf.Max(1f, line * Scale), 0f, 0f));

        /// <summary>Light around a shape, for a button that is ready. Nothing of it is inside.</summary>
        public void Glow(Rect where, Color ink, float corner, float wide)
        {
            float far = 3f * wide * Scale;
            Quad(Outside(where, far, far), default, ink, ink, GlowOf, new Vector4(0f, 0f, where.width / 2f, where.height / 2f), new Vector4(corner * Scale, wide * Scale, 0f, 0f));
        }

        /// <summary>A piece of a ring, from the top and clockwise.</summary>
        /// <param name="share">1 for all of it.</param>
        public void Ring(Vector2 middle, float outer, float inner, float share, Color ink)
        {
            if (share <= 0f) return;
            float half = outer * Scale + 1f;
            Quad(new Rect(middle.x - half, middle.y - half, 2f * half, 2f * half), default, ink, ink, RingOf, new Vector4(0f, 0f, outer * Scale, inner * Scale), new Vector4(0f, 0f, share, 0f));
        }

        /// <summary>
        /// A bar of life: light above and darker below, white for what a hit just took, pale for the shield, a mark at every <paramref name="each"/> and a heavy one at
        /// every tenth of them.
        /// </summary>
        /// <param name="now">What is there, of <paramref name="whole"/>.</param>
        /// <param name="was">What was there before the last hit. Less than <paramref name="now"/> for no hit.</param>
        public void Bar(Rect where, float now, float was, float shield, float whole, float each, Color ink)
        {
            Fill(where, new Color(0.047f, 0.051f, 0.067f), new Color(0.070f, 0.076f, 0.1f));
            float one = where.width / Mathf.Max(1f, Mathf.Max(whole, now + shield)), at = now * one;
            float light = where.height * 0.46f;
            var full = new Rect(where.x, where.y, at, where.height);
            Fill(new Rect(full.x, full.y, full.width, light), Times(ink, 1.32f), Times(ink, 1.02f));
            Fill(new Rect(full.x, full.y + light, full.width, full.height - light), Times(ink, 0.9f), Times(ink, 0.6f));
            if (was > now) Fill(new Rect(where.x + at, where.y, (was - now) * one, where.height), new Color(1f, 0.957f, 0.886f), new Color(0.75f, 0.72f, 0.67f));
            if (shield > 0f) Fill(new Rect(where.x + at, where.y, shield * one, where.height), new Color(0.87f, 0.93f, 1f), new Color(0.59f, 0.63f, 0.68f));
            if (each <= 0f || each * one < 3f) return;
            int marks = Mathf.Min(60, (int)(Mathf.Max(whole, now + shield) / each));
            for (int i = 1; i <= marks; i++)
            {
                bool isHeavy = i % 10 == 0;
                float x = where.x + i * each * one;
                if (x < where.xMax - 1f) Fill(new Rect(Mathf.Round(x), where.y, isHeavy ? 2f : 1f, where.height * (isHeavy ? 1f : 0.55f)), new Color(0f, 0f, 0f, isHeavy ? 0.9f : 0.66f));
            }
        }

        private static Color Times(Color ink, float much) => new Color(Mathf.Min(1f, ink.r * much), Mathf.Min(1f, ink.g * much), Mathf.Min(1f, ink.b * much), ink.a);

        // ---- letters ---------------------------------------------------------------------------------------------------------------------

        /// <param name="edge">Dark around the letters, and so much of a shadow. 0 for a ground of our own.</param>
        public void Write(Rect where, string what, Lettering how, Color ink, TextAnchor side = TextAnchor.MiddleCenter, float edge = 2f) => Write(where, what, how, ink, ink, side, edge);

        /// <summary>From one colour at the top of the letters to another one at their feet.</summary>
        public void Write(Rect where, string what, Lettering how, Color above, Color below, TextAnchor side, float edge)
        {
            int pixels = Mathf.Max(SmallestPixels, Mathf.RoundToInt(how.Size * Scale));
            Watch?.Invoke(where, what, pixels, above, how.Face, side);
            if (textCount == texts.Length) Array.Resize(ref texts, 2 * textCount);
            var text = new Written { Text = what, Face = how.Face, Pixels = pixels, FirstQuad = quads, Where = where, Above = above, Below = below, Side = side, Edge = edge, Scale = Scale };
            // Most texts say the same as on the last frame, at the same place in the list. Then their corners still lie there: nothing was written over them yet.
            if (textCount < lastTexts && text.IsSame(texts[textCount]))
            {
                quads += texts[textCount++].Quads;
                return;
            }
            Font font = Look.FontOf(how.Face);
            font.RequestCharactersInTexture(what, pixels);
            float wide = 0f;
            for (int i = 0; i < what.Length; i++)
                if (font.GetCharacterInfo(what[i], out CharacterInfo info, pixels)) wide += info.advance;

            float rise = (float)font.ascent * pixels / Mathf.Max(1, font.fontSize), line = (float)font.lineHeight * pixels / Mathf.Max(1, font.fontSize);
            int column = (int)side % 3, row = (int)side / 3;
            float x = column == 0 ? where.x : column == 1 ? where.x + (where.width - wide) / 2f : where.xMax - wide;
            float top = row == 0 ? where.y : row == 1 ? where.y + (where.height - line) / 2f : where.yMax - line;
            // On whole pixels, or the letters get soft.
            x = Mathf.Round(x);
            float foot = Mathf.Round(top + rise);

            float far = edge > 0f ? edge * Mathf.Max(1f, Scale) + 1f : 0f;
            for (int i = 0; i < what.Length; i++)
            {
                if (!font.GetCharacterInfo(what[i], out CharacterInfo info, pixels)) continue;
                var box = new Rect(x + info.minX, foot - info.maxY, info.maxX - info.minX, info.maxY - info.minY);
                x += info.advance;
                if (box.width <= 0f || box.height <= 0f) continue;
                Quad(Outside(box, far, far), default, above, below, Letter + (int)how.Face, default, new Vector4(edge, far, box.width, box.height));
                Find(info, quads - 1);
            }
            text.Quads = quads - text.FirstQuad;
            texts[textCount++] = text;
        }

        // Where the letter lies in its picture. It may lie on its side there, so every corner is asked for itself. The quad is larger than the letter by its edge.
        private void Find(in CharacterInfo info, int quad)
        {
            Vector2 a = info.uvTopLeft, b = info.uvTopRight, c = info.uvBottomLeft;
            float far = corners[4 * quad].How.y, wide = corners[4 * quad].How.z, high = corners[4 * quad].How.w;
            float rightX = (b.x - a.x) / wide, rightY = (b.y - a.y) / wide, downX = (c.x - a.x) / high, downY = (c.y - a.y) / high;
            var box = new Vector4(Mathf.Min(a.x, info.uvBottomRight.x), Mathf.Min(a.y, info.uvBottomRight.y), Mathf.Max(a.x, info.uvBottomRight.x), Mathf.Max(a.y, info.uvBottomRight.y));
            for (int i = 0; i < 4; i++)
            {
                float x = i == 1 || i == 2 ? wide + far : -far, y = i >= 2 ? high + far : -far;
                ref Corner corner = ref corners[4 * quad + i];
                corner.From.x = a.x + x * rightX + y * downX;
                corner.From.y = a.y + x * rightY + y * downY;
                corner.Shape = box;
            }
        }

        private void Rebuilt(Font font) => areLettersOld = true;

        // A letter that is new can make Unity lay all of them out anew, and then every one that was written before lies elsewhere.
        private void FindAgain()
        {
            for (int turn = 0; areLettersOld && turn < 3; turn++)
            {
                areLettersOld = false;
                for (int t = 0; t < textCount; t++) Look.FontOf(texts[t].Face).RequestCharactersInTexture(texts[t].Text, texts[t].Pixels);
                for (int t = 0; t < textCount; t++)
                {
                    Font font = Look.FontOf(texts[t].Face);
                    int quad = texts[t].FirstQuad;
                    for (int i = 0; i < texts[t].Text.Length && quad < texts[t].FirstQuad + texts[t].Quads; i++)
                        if (font.GetCharacterInfo(texts[t].Text[i], out CharacterInfo info, texts[t].Pixels) && info.maxX > info.minX && info.maxY > info.minY) Find(info, quad++);
                }
            }
        }

        // ---- to the screen ---------------------------------------------------------------------------------------------------------------

        private static Rect Outside(Rect where, float x, float y) => new Rect(where.x - x, where.y - y, where.width + 2f * x, where.height + 2f * y);

        private void Quad(Rect where, Rect uv, Color above, Color below, float kind, Vector4 shape, Vector4 how, float grey = 0f)
        {
            if (quads == MostQuads) return;
            if (4 * quads == corners.Length) Array.Resize(ref corners, Mathf.Min(4 * MostQuads, 2 * corners.Length));
            float left = where.x, top = where.y, x = where.width / 2f, y = where.height / 2f, right = left + 2f * x, bottom = top + 2f * y;
            float u0 = uv.x, v0 = uv.y, u1 = u0 + uv.width, v1 = v0 + uv.height;
            Color32 high = Of(above), low = above == below ? high : Of(below);
            int at = 4 * quads++;
            // One after the other and not in a loop: this runs thousands of times on a frame.
            Set(ref corners[at], left, top, high, u0, v1, -x, -y);
            Set(ref corners[at + 1], right, top, high, u1, v1, x, -y);
            Set(ref corners[at + 2], right, bottom, low, u1, v0, x, y);
            Set(ref corners[at + 3], left, bottom, low, u0, v0, -x, y);

            void Set(ref Corner corner, float atX, float atY, Color32 ink, float u, float v, float fromX, float fromY)
            {
                corner.At.x = atX;
                corner.At.y = atY;
                corner.Ink = ink;
                corner.From.x = u;
                corner.From.y = v;
                corner.From.z = kind;
                corner.From.w = grey;
                corner.Shape.x = fromX;
                corner.Shape.y = fromY;
                corner.Shape.z = shape.z;
                corner.Shape.w = shape.w;
                corner.How = how;
            }
        }

        private static Color32 Of(Color ink) => new Color32(Byte(ink.r), Byte(ink.g), Byte(ink.b), Byte(ink.a));
        private static byte Byte(float share) => (byte)(Mathf.Clamp01(share) * 255f + 0.5f);

        /// <summary>Everything since <see cref="Begin"/>, in one draw.</summary>
        /// <param name="width">Of the window, in pixels.</param>
        public void End(int width, int height)
        {
            if (quads == 0) return;
            FindAgain();
            if (quads > room) Grow();
            mesh.SetVertexBufferData(corners, 0, 0, 4 * quads, 0, Quietly);
            mesh.SetSubMesh(0, new SubMeshDescriptor(0, 6 * quads), Quietly);
            // The picture of the letters is another one after Unity has made it larger.
            for (int i = 0; i < Names.Length; i++) material.SetTexture(Names[i], Look.FontOf((Face)i).material.mainTexture);
            material.SetPass(0);
            GL.PushMatrix();
            GL.LoadPixelMatrix(0f, width, height, 0f);
            Graphics.DrawMeshNow(mesh, Matrix4x4.identity);
            GL.PopMatrix();
        }

        // Only when there is more to draw than ever before.
        private void Grow()
        {
            room = Mathf.Min(MostQuads, Mathf.Max(512, 2 * quads));
            var order = new ushort[6 * room];
            for (int quad = 0; quad < room; quad++)
                for (int i = 0; i < 6; i++) order[6 * quad + i] = (ushort)(4 * quad + (i < 3 ? i : i == 3 ? 0 : i - 2));
            mesh.SetVertexBufferParams(4 * room, Layout);
            mesh.SetIndexBufferParams(order.Length, IndexFormat.UInt16);
            mesh.SetIndexBufferData(order, 0, 0, order.Length, Quietly);
            mesh.bounds = new Bounds(default, new Vector3(1e6f, 1e6f, 1f));
        }

        public void Destroy()
        {
            Font.textureRebuilt -= Rebuilt;
            UnityEngine.Object.Destroy(mesh);
            UnityEngine.Object.Destroy(material);
        }
    }
}
