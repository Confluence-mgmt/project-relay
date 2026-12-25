using System;

namespace Relay.Game
{
    /// <summary>
    /// Every key and button of the mouse that an action can have. A key is meant by its place on the keyboard, named as on an English one, so that
    /// Q W E R lie side by side on every PC. The names go into the settings file and are those of Unity's Key: never change one.
    /// </summary>
    public enum GameKey
    {
        None,
        A, B, C, D, E, F, G, H, I, J, K, L, M, N, O, P, Q, R, S, T, U, V, W, X, Y, Z,
        Digit1, Digit2, Digit3, Digit4, Digit5, Digit6, Digit7, Digit8, Digit9, Digit0,
        F1, F2, F3, F4, F5, F6, F7, F8, F9, F10, F11, F12,
        Space, Tab, Enter, Backspace, CapsLock, LeftShift, RightShift, LeftCtrl, RightCtrl, LeftAlt, RightAlt,
        Backquote, Minus, Equals, LeftBracket, RightBracket, Backslash, Semicolon, Quote, Comma, Period, Slash,
        UpArrow, DownArrow, LeftArrow, RightArrow, Insert, Delete, Home, End, PageUp, PageDown,
        Numpad0, Numpad1, Numpad2, Numpad3, Numpad4, Numpad5, Numpad6, Numpad7, Numpad8, Numpad9,
        NumpadPlus, NumpadMinus, NumpadMultiply, NumpadDivide, NumpadPeriod, NumpadEnter,
        MouseLeft, MouseRight, MouseMiddle, MouseBack, MouseForward,

        // Can be pressed, but never be given to an action.
        Escape, LeftMeta, RightMeta, ContextMenu, PrintScreen, ScrollLock, Pause, NumLock,
        F13, F14, F15, F16, F17, F18, F19, F20, F21, F22, F23, F24, OEM1, OEM2, OEM3, OEM4, OEM5, NumpadEquals, MediaPlayPause, MediaRewind, MediaForward,
    }

    /// <summary>What stands on a key, for the player.</summary>
    public static class KeyNames
    {
        private static readonly GameKey[] Keys = (GameKey[])Enum.GetValues(typeof(GameKey));
        private static readonly string[] Names = Array.ConvertAll(Keys, NameOf);

        /// <summary>The name on an English keyboard, short enough for a small box.</summary>
        public static string Of(GameKey key) => Names[(int)key];

        /// <summary>At most three letters, for a box in a fight.</summary>
        public static string ShortOf(GameKey key)
        {
            if (key >= GameKey.Numpad0 && key <= GameKey.Numpad9) return "N" + key.ToString().Substring(6);
            switch (key)
            {
                case GameKey.Space: return "Spc";
                case GameKey.Backspace: return "Bks";
                case GameKey.LeftShift: return "Shf";
                case GameKey.RightShift: return "RSh";
                case GameKey.LeftCtrl: return "Ctl";
                case GameKey.RightCtrl: return "RCt";
                case GameKey.RightAlt: return "RAl";
                case GameKey.PageUp: return "PgU";
                case GameKey.PageDown: return "PgD";
                case GameKey.NumpadPlus: return "N+";
                case GameKey.NumpadMinus: return "N-";
                case GameKey.NumpadMultiply: return "N*";
                case GameKey.NumpadDivide: return "N/";
                case GameKey.NumpadPeriod: return "N.";
                case GameKey.MouseRight: return "M2";
                case GameKey.MouseMiddle: return "M3";
                case GameKey.MouseBack: return "M4";
                case GameKey.MouseForward: return "M5";
            }
            string name = Of(key);
            return name.Length > 3 ? name.Substring(0, 3) : name;
        }

        /// <summary>Whether another keyboard may have another letter there. Then the name comes from it.</summary>
        public static bool IsLetterOrSign(GameKey key) => key >= GameKey.A && key <= GameKey.Z || key >= GameKey.Backquote && key <= GameKey.Slash;

        /// <summary>Whether it writes something. While he types, such a key is a letter and nothing else.</summary>
        public static bool Writes(GameKey key) =>
            key >= GameKey.A && key <= GameKey.Digit0 || key == GameKey.Space || key >= GameKey.Backquote && key <= GameKey.Slash || key >= GameKey.Numpad0 && key <= GameKey.NumpadPeriod;

        /// <summary>Why no action can have this key. Null if one can.</summary>
        public static string WhyNot(GameKey key)
        {
            if (key >= GameKey.ScrollLock) return "That key cannot be used";
            switch (key)
            {
                case GameKey.MouseLeft: return "The left button is for choosing, in every window";
                case GameKey.Enter: case GameKey.NumpadEnter: return "Enter always confirms";
                case GameKey.Escape: return "Escape always closes and cancels";
                case GameKey.LeftMeta: case GameKey.RightMeta: case GameKey.ContextMenu: case GameKey.PrintScreen: return "Windows keeps that key for itself";
                default: return null;
            }
        }

        /// <summary>From a settings file. Never a number, and never a key that no action can have.</summary>
        public static bool TryRead(string name, out GameKey key)
        {
            foreach (GameKey one in Keys)
                if (string.Equals(one.ToString(), name, StringComparison.OrdinalIgnoreCase))
                {
                    key = one;
                    return key != GameKey.None && WhyNot(key) == null;
                }
            key = GameKey.None;
            return false;
        }

        private static string NameOf(GameKey key)
        {
            if (key >= GameKey.Digit1 && key <= GameKey.Digit0) return key.ToString().Substring(5);
            if (key >= GameKey.Numpad0 && key <= GameKey.Numpad9) return "Num " + key.ToString().Substring(6);
            switch (key)
            {
                case GameKey.None: return "–";
                case GameKey.LeftShift: return "Shift";
                case GameKey.RightShift: return "R Shift";
                case GameKey.LeftCtrl: return "Ctrl";
                case GameKey.RightCtrl: return "R Ctrl";
                case GameKey.LeftAlt: return "Alt";
                case GameKey.RightAlt: return "R Alt";
                case GameKey.CapsLock: return "Caps";
                case GameKey.Backspace: return "Back";
                case GameKey.PageUp: return "Page up";
                case GameKey.PageDown: return "Page down";
                case GameKey.UpArrow: return "Up";
                case GameKey.DownArrow: return "Down";
                case GameKey.LeftArrow: return "Left";
                case GameKey.RightArrow: return "Right";
                case GameKey.Backquote: return "`";
                case GameKey.Minus: return "-";
                case GameKey.Equals: return "=";
                case GameKey.LeftBracket: return "[";
                case GameKey.RightBracket: return "]";
                case GameKey.Backslash: return "\\";
                case GameKey.Semicolon: return ";";
                case GameKey.Quote: return "'";
                case GameKey.Comma: return ",";
                case GameKey.Period: return ".";
                case GameKey.Slash: return "/";
                case GameKey.NumpadPlus: return "Num +";
                case GameKey.NumpadMinus: return "Num -";
                case GameKey.NumpadMultiply: return "Num *";
                case GameKey.NumpadDivide: return "Num /";
                case GameKey.NumpadPeriod: return "Num .";
                case GameKey.NumpadEnter: return "Num Enter";
                case GameKey.MouseLeft: return "Left click";
                case GameKey.MouseRight: return "Right click";
                case GameKey.MouseMiddle: return "Wheel click";
                case GameKey.MouseBack: return "Mouse back";
                case GameKey.MouseForward: return "Mouse fwd";
                default: return key.ToString();
            }
        }
    }
}
