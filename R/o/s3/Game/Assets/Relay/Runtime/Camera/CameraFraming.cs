using System;

namespace Relay.Game
{
    /// <summary>
    /// The numbers behind the section 04 camera: how much ground it shows and which part of the window it fills.
    /// No Unity types, so it can be checked without the editor.
    /// </summary>
    public static class CameraFraming
    {
        public const float PitchDegrees = 55f;
        public const float WidestMetres = 34f;
        public const float NarrowestMetres = 26f;
        public const float Aspect = 16f / 9f;

        public static float ClampWidth(float metres) => Math.Min(WidestMetres, Math.Max(NarrowestMetres, metres));

        /// <summary>The orthographic half height that shows this much world width. 9.5625 m at 34 m.</summary>
        public static float HalfHeight(float widthMetres) => widthMetres / Aspect / 2f;

        /// <summary>Level ground covered from the bottom to the top of the picture. About 23.35 m at 34 m.</summary>
        public static float GroundDepth(float widthMetres) =>
            2f * HalfHeight(widthMetres) / (float)Math.Sin(PitchDegrees * Math.PI / 180.0);

        /// <summary>
        /// The largest centered 16:9 area of a window, as fractions of that window. What is left over is bars,
        /// so a wider or taller window never shows more of the map.
        /// </summary>
        public static (float X, float Y, float Width, float Height) Viewport(int windowWidth, int windowHeight)
        {
            if (windowWidth <= 0) throw new ArgumentOutOfRangeException(nameof(windowWidth));
            if (windowHeight <= 0) throw new ArgumentOutOfRangeException(nameof(windowHeight));

            float relative = (float)windowWidth / windowHeight / Aspect;
            float width = relative > 1f ? 1f / relative : 1f;
            float height = relative < 1f ? relative : 1f;
            return ((1f - width) / 2f, (1f - height) / 2f, width, height);
        }
    }
}
