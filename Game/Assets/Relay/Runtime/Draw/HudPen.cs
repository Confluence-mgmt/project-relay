using UnityEngine;

namespace Relay.Game
{
    /// <summary>Writes and fills on top of the picture. All sizes are for 1080 lines, times <see cref="Scale"/>.</summary>
    public sealed class HudPen
    {
        private const int SmallestPixels = 10; // still to be read

        private GUIStyle text;

        public float Scale { get; private set; } = 1f;

        /// <summary>How large the player wants bars, numbers and windows. 1 is as they were drawn.</summary>
        public static float Size { get; set; } = 1f;

        /// <summary>Unity calls OnGUI for more than drawing. False for all the rest.</summary>
        public bool Prepare(Camera view)
        {
            if (Event.current.type != EventType.Repaint) return false;
            text ??= new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, wordWrap = false, clipping = TextClipping.Overflow, richText = false };
            Scale = ScaleOf(view);
            return true;
        }

        /// <summary>The same for what lies on the fight itself, see <see cref="FightScaleOf"/>.</summary>
        public bool PrepareFight(Camera view)
        {
            if (!Prepare(view)) return false;
            Scale = FightScaleOf(view);
            return true;
        }

        /// <summary>For a window of the interface, which has the picture to itself. In a small one it is not so small that it cannot be read.</summary>
        public static float ScaleOf(Camera view) => UsualScaleOf(view) * Size;

        /// <summary>The same, whatever size the player wants. For the window in which he sets it.</summary>
        public static float UsualScaleOf(Camera view) => Mathf.Max(0.62f, PageScaleOf(view));

        /// <summary>For a page that fills the whole picture: there is no room for a larger one.</summary>
        public static float PageScaleOf(Camera view) => view.pixelRect.height / 1080f;

        /// <summary>
        /// For all that lies side by side on the fight. The picture is always 16 to 9, so with this scale everything keeps its place, and what does not
        /// meet at 1920 never does. When the player wants it larger, the console moves aside for the small map and the news get shorter. Only the letters stop getting smaller, at <see cref="SmallestPixels"/>.
        /// </summary>
        public static float FightScaleOf(Camera view) => PageScaleOf(view) * Size;

        /// <summary>On the picture itself, where the ground may be anything: with a shadow.</summary>
        /// <param name="how">One of the ways to write that <see cref="Look"/> has.</param>
        public void Write(Rect where, string what, Lettering how, Color color, TextAnchor side = TextAnchor.MiddleCenter)
        {
            var below = new Rect(where.x + 1f, where.y + 1f, where.width, where.height);
            Put(below, what, how, new Color(0f, 0f, 0f, color.a * 0.8f), side);
            Put(where, what, how, color, side);
        }

        /// <summary>On a ground of our own.</summary>
        public void Put(Rect where, string what, Lettering how, Color color, TextAnchor side = TextAnchor.MiddleCenter)
        {
            text.font = Look.FontOf(how.Face);
            text.alignment = side;
            text.fontSize = PixelsOf(how);
            text.normal.textColor = color;
            text.Draw(where, what, false, false, false, false);
        }

        /// <summary>How wide this text is, for 1080 lines.</summary>
        public float Wide(string what, Lettering how)
        {
            text.font = Look.FontOf(how.Face);
            text.fontSize = PixelsOf(how);
            return text.CalcSize(new GUIContent(what)).x / Scale;
        }

        /// <summary>The text, or as much of its beginning as fits in this width, with an ellipsis. It makes new ones, so keep the answer.</summary>
        /// <param name="wide">For 1080 lines.</param>
        public string Shorten(string what, Lettering how, float wide)
        {
            text.font = Look.FontOf(how.Face);
            text.fontSize = PixelsOf(how);
            string shown = what;
            for (int length = what.Length - 1; length > 0 && text.CalcSize(new GUIContent(shown)).x > wide * Scale; length--) shown = what.Substring(0, length).TrimEnd() + "…";
            return shown;
        }

        private int PixelsOf(Lettering how) => Mathf.Max(SmallestPixels, Mathf.RoundToInt(how.Size * Scale));

        /// <summary>Makes everything smaller until so much fits in the width. Give the answer to <see cref="Resize"/> afterwards.</summary>
        /// <param name="wide">For 1080 lines.</param>
        public float Fit(float wide, Rect area)
        {
            float before = Scale;
            Scale = Mathf.Min(Scale, area.width / wide);
            return before;
        }

        public void Resize(float scale) => Scale = scale;

        /// <summary>A place inside another one, both counted from its top left, for 1080 lines.</summary>
        public Rect Place(Rect inside, float x, float y, float width, float height) =>
            new Rect(inside.x + x * Scale, inside.y + y * Scale, width * Scale, height * Scale);

        /// <param name="line">The thickness of a mere outline. 0 fills it.</param>
        public void Round(Rect where, Color color, float corner, float line = 0f) =>
            GUI.DrawTexture(where, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0f, color, line == 0f ? 0f : Mathf.Max(1f, line * Scale), corner * Scale);

        public void Fill(Rect where, Color color) => Picture(where, Texture2D.whiteTexture, color);

        public void Picture(Rect where, Texture image, Color color) =>
            GUI.DrawTexture(where, image, ScaleMode.StretchToFill, true, 0f, color, 0f, 0f);

        /// <summary>The part of the window that shows the game. GUI counts from the top of the window, the camera from the bottom.</summary>
        public static Rect Area(Camera view)
        {
            Rect area = view.pixelRect;
            return new Rect(area.x, Screen.height - area.yMax, area.width, area.height);
        }

        public static Vector2 OnScreen(Camera view, MapPoint map, float height)
        {
            Vector3 at = view.WorldToScreenPoint(new Vector3(map.X, height, map.Y));
            return new Vector2(at.x, Screen.height - at.y);
        }
    }
}
