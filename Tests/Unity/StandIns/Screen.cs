using System;
using UnityStandIns;

namespace UnityEngine
{
    public static class Time
    {
        public static double realtimeSinceStartupAsDouble => Engine.Seconds;
        public static float unscaledTime => (float)Engine.Seconds;
        public static float unscaledDeltaTime => (float)Engine.FrameSeconds;
    }

    public enum LogType { Error, Assert, Warning, Log, Exception }

    public static class Application
    {
        public delegate void LogCallback(string condition, string stackTrace, LogType type);
        public static event LogCallback logMessageReceived;
        public static bool isEditor => true;
        public static bool isFocused => true;
        public static int targetFrameRate { get; set; }
        public static void Quit(int exitCode) { }
        internal static void Hear(string text) => logMessageReceived?.Invoke(text, "", LogType.Log);
    }

    public static class Debug { public static void Log(object message) => Application.Hear($"{message}"); }

    public enum FullScreenMode { ExclusiveFullScreen, FullScreenWindow, MaximizedWindow, Windowed }

    public struct DisplayInfo { public RectInt workArea; }

    public static class Screen
    {
        public static int width { get; private set; } = 1920;
        public static int height { get; private set; } = 1080;
        public static DisplayInfo mainWindowDisplayInfo => new DisplayInfo { workArea = new RectInt(0, 0, 1920, 1040) };

        public static void SetResolution(int width, int height, FullScreenMode fullscreenMode)
        {
            Screen.width = width;
            Screen.height = height;
        }

        public static AsyncOperation MoveMainWindowTo(in DisplayInfo display, Vector2Int position) => new AsyncOperation();
    }

    public enum EventType { MouseDown = 0, Repaint = 7, Layout = 8 }

    public sealed class Event
    {
        public static Event current { get; internal set; }
        public EventType type { get; set; }
    }

    public enum TextAnchor { UpperLeft, UpperCenter, UpperRight, MiddleLeft, MiddleCenter, MiddleRight }
    public enum TextClipping { Overflow, Clip }
    public enum ScaleMode { StretchToFill, ScaleAndCrop, ScaleToFit }

    public sealed class GUIStyleState { public Color textColor { get; set; } }

    public sealed class GUIStyle
    {
        public GUIStyle(GUIStyle other) { }
        internal GUIStyle() { }
        public TextAnchor alignment { get; set; }
        public bool wordWrap { get; set; }
        public TextClipping clipping { get; set; }
        public bool richText { get; set; }
        public int fontSize { get; set; }
        public GUIStyleState normal { get; } = new GUIStyleState();

        public void Draw(Rect position, string text, bool isHover, bool isActive, bool on, bool hasKeyboardFocus) =>
            Engine.Writing.Add(new DrawnBox(position, text, fontSize, normal.textColor));
    }

    public sealed class GUISkin { public GUIStyle label { get; } = new GUIStyle(); }

    public static class GUI
    {
        private static readonly GUISkin OnlySkin = new GUISkin();
        public static GUISkin skin => Event.current != null ? OnlySkin : throw new ArgumentException("You can only call GUI functions from inside OnGUI.");

        public static void DrawTexture(Rect position, Texture image, ScaleMode scaleMode, bool alphaBlend, float imageAspect, Color color, float borderWidth, float borderRadius) =>
            Engine.Writing.Add(new DrawnBox(position, null, 0, color));
    }
}

namespace UnityEngine.InputSystem
{
    namespace Controls
    {
        public class ButtonControl
        {
            /// <summary>A test sets it. The next frame clears it.</summary>
            public bool wasPressedThisFrame { get; set; }
        }

        public sealed class KeyControl : ButtonControl { }

        public sealed class Vector2Control
        {
            internal Vector2 Value;
            public Vector2 ReadValue() => Value;
        }
    }

    public sealed class Keyboard
    {
        public static Keyboard current { get; internal set; } = new Keyboard();
        public Controls.KeyControl qKey { get; } = new Controls.KeyControl();
        public Controls.KeyControl wKey { get; } = new Controls.KeyControl();
        public Controls.KeyControl eKey { get; } = new Controls.KeyControl();
        public Controls.KeyControl rKey { get; } = new Controls.KeyControl();
        public Controls.KeyControl sKey { get; } = new Controls.KeyControl();
        public Controls.KeyControl hKey { get; } = new Controls.KeyControl();
        public Controls.KeyControl enterKey { get; } = new Controls.KeyControl();
        public Controls.KeyControl numpadEnterKey { get; } = new Controls.KeyControl();
        public Controls.KeyControl digit1Key { get; } = new Controls.KeyControl();
        public Controls.KeyControl digit2Key { get; } = new Controls.KeyControl();
    }

    public sealed class Mouse
    {
        public static Mouse current { get; internal set; } = new Mouse();
        public Controls.Vector2Control position { get; } = new Controls.Vector2Control();
        public Controls.ButtonControl rightButton { get; } = new Controls.ButtonControl();
    }
}
