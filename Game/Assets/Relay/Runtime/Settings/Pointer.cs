using UnityEngine;

namespace Relay.Game
{
    /// <summary>
    /// The arrow under the hand. In its usual size it is the one of the PC. Larger ones are our own and drawn by Unity, because Windows limits how large
    /// its own can be.
    /// </summary>
    public sealed class Pointer
    {
        private const int Usual = 32; // pixels of a side at 100

        // The outline of an arrow whose tip is at the top left, as parts of a side.
        private static readonly Vector2[] Outline =
        {
            new Vector2(0.03f, 0.02f), new Vector2(0.03f, 0.80f), new Vector2(0.22f, 0.62f), new Vector2(0.35f, 0.93f), new Vector2(0.48f, 0.87f), new Vector2(0.35f, 0.58f), new Vector2(0.60f, 0.58f),
        };

        private Texture2D image;
        private int shown = 100;

        public void Show(int percent)
        {
            if (percent == shown) return;
            Destroy();
            shown = percent;
            if (percent == 100) return;
            image = Draw(Usual * percent / 100);
            Cursor.SetCursor(image, default, CursorMode.ForceSoftware);
        }

        /// <summary>The one of the PC again.</summary>
        public void Destroy()
        {
            if (image == null) return;
            Cursor.SetCursor(null, default, CursorMode.Auto);
            Object.Destroy(image);
            image = null;
            shown = 100;
        }

        private static Texture2D Draw(int side)
        {
            var pixels = new Color[side * side];
            float rim = Mathf.Max(1.5f, side * 0.05f);
            for (int y = 0; y < side; y++)
                for (int x = 0; x < side; x++)
                {
                    float inside = Inside(new Vector2(x + 0.5f, y + 0.5f), side);
                    Color color = Color.Lerp(Color.black, Color.white, Mathf.Clamp01(inside - rim + 0.5f));
                    color.a = Mathf.Clamp01(inside + 0.5f);
                    pixels[(side - 1 - y) * side + x] = color; // a texture begins at the bottom
                }
            var made = new Texture2D(side, side, TextureFormat.RGBA32, false) { name = "Pointer" };
            made.SetPixels(pixels);
            made.Apply();
            return made;
        }

        /// <summary>How far inside the arrow this is, in pixels. Less than 0 outside.</summary>
        private static float Inside(Vector2 at, int side)
        {
            float nearest = float.MaxValue;
            bool isInside = false;
            for (int i = 0, last = Outline.Length - 1; i < Outline.Length; last = i++)
            {
                Vector2 a = Outline[last] * side, b = Outline[i] * side, way = b - a;
                if (a.y > at.y != b.y > at.y && at.x < a.x + (at.y - a.y) / (b.y - a.y) * (b.x - a.x)) isInside = !isInside;
                float part = Mathf.Clamp01(((at.x - a.x) * way.x + (at.y - a.y) * way.y) / (way.x * way.x + way.y * way.y));
                nearest = Mathf.Min(nearest, (at - a - way * part).magnitude);
            }
            return isInside ? nearest : -nearest;
        }
    }
}
