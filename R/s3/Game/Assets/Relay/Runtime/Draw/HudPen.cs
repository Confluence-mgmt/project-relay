using UnityEngine;

namespace Relay.Game
{
    /// <summary>Writes and fills on top of the picture. All sizes are for 1080 lines, times <see cref="Scale"/>.</summary>
    public sealed class HudPen
    {
        private GUIStyle text;

        public float Scale { get; private set; } = 1f;

        /// <summary>Unity calls OnGUI for more than drawing. False for all the rest.</summary>
        public bool Prepare(Camera view)
        {
            if (Event.current.type != EventType.Repaint) return false;
            text ??= new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, wordWrap = false, clipping = TextClipping.Overflow, richText = false };
            // A half-screen window gets smaller ones, but not so small that they cannot be read.
            Scale = Mathf.Max(0.62f, view.pixelRect.height / 1080f);
            return true;
        }

        public void Write(Rect where, string what, int size, Color color, TextAnchor side = TextAnchor.MiddleCenter)
        {
            text.alignment = side;
            text.fontSize = Mathf.Max(11, Mathf.RoundToInt(size * Scale));
            text.normal.textColor = new Color(0f, 0f, 0f, color.a * 0.8f);
            text.Draw(new Rect(where.x + 1, where.y + 1, where.width, where.height), what, false, false, false, false);
            text.normal.textColor = color;
            text.Draw(where, what, false, false, false, false);
        }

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
