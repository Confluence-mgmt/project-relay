using System;
using UnityStandIns;

namespace UnityEngine
{
    public static class Time
    {
        public static double realtimeSinceStartupAsDouble => Engine.Seconds;
        public static float unscaledTime => (float)Engine.Seconds;
        public static int frameCount => Engine.FrameNumber;
        public static float unscaledDeltaTime => (float)Engine.FrameSeconds;
    }

    public enum LogType { Error, Assert, Warning, Log, Exception }

    public static class Application
    {
        public delegate void LogCallback(string condition, string stackTrace, LogType type);
        public static event LogCallback logMessageReceived;
        public static bool isEditor => true;
        public static string unityVersion => "";

        /// <summary>Where a player's own files are. Here nobody has any.</summary>
        public static string persistentDataPath { get; } = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "relay-nobody-" + System.Guid.NewGuid().ToString("N"));
        public static bool isFocused { get; set; } = true; // a test may take it away
        public static int targetFrameRate { get; set; }
        public static void Quit(int exitCode) { }
        internal static void Hear(string text, LogType type = LogType.Log) => logMessageReceived?.Invoke(text, "", type);
    }

    public static class Debug
    {
        public static void Log(object message) => Application.Hear($"{message}");
        public static void LogError(object message) => Application.Hear($"{message}", LogType.Error);
        public static void LogException(Exception exception) => Application.Hear($"{exception}", LogType.Exception);
    }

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

    public sealed class GUIContent
    {
        public GUIContent(string text) => this.text = text;
        public string text { get; set; }
    }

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
        public Font font { get; set; }
        public GUIStyleState normal { get; } = new GUIStyleState();

        /// <summary>About as wide as Inter: W, M and all big scripts are as wide as high, everything else is narrower.</summary>
        public Vector2 CalcSize(GUIContent content)
        {
            float wide = 0f;
            foreach (char c in content.text) wide += c == 'W' || c == 'M' || c > '\u2E80' ? 1.01f : 0.62f;
            return new Vector2(wide * fontSize, fontSize * 1.21f);
        }

        public void Draw(Rect position, string text, bool isHover, bool isActive, bool on, bool hasKeyboardFocus) =>
            Engine.Writing.Add(new DrawnBox(position, text, fontSize, normal.textColor, font?.name, side: alignment));
    }

    public sealed class GUISkin { public GUIStyle label { get; } = new GUIStyle(); }

    public static class GUI
    {
        private static readonly GUISkin OnlySkin = new GUISkin();
        public static GUISkin skin => Event.current != null ? OnlySkin : throw new ArgumentException("You can only call GUI functions from inside OnGUI.");

        public static void DrawTexture(Rect position, Texture image, ScaleMode scaleMode, bool alphaBlend, float imageAspect, Color color, float borderWidth, float borderRadius) =>
            Engine.Writing.Add(new DrawnBox(position, null, 0, color, null, borderWidth, borderRadius, picture: string.IsNullOrEmpty(image.name) ? null : image.name));
    }
}

namespace Unity.Profiling
{
    public readonly struct ProfilerCategory
    {
        public static ProfilerCategory Memory => default;
        public static ProfilerCategory Render => default;
    }

    /// <summary>Only so that it compiles. It counts nothing here.</summary>
    public struct ProfilerRecorder : System.IDisposable
    {
        public static ProfilerRecorder StartNew(ProfilerCategory category, string statName, int capacity = 1) => default;
        public long LastValue => 0;
        public void Dispose() { }
    }
}
