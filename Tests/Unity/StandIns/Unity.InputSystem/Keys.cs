using System;
using System.Collections.Generic;
using UnityEngine.InputSystem.Controls;
using UnityStandIns;

namespace UnityEngine.InputSystem
{
    /// <summary>The names of the Input System's own list. Its numbers are not kept: nothing of ours may use them.</summary>
    public enum Key
    {
        None, Space, Enter, Tab, Backquote, Quote, Semicolon, Comma, Period, Slash, Backslash, LeftBracket, RightBracket, Minus, Equals,
        A, B, C, D, E, F, G, H, I, J, K, L, M, N, O, P, Q, R, S, T, U, V, W, X, Y, Z,
        Digit1, Digit2, Digit3, Digit4, Digit5, Digit6, Digit7, Digit8, Digit9, Digit0,
        LeftShift, RightShift, LeftAlt, RightAlt, LeftCtrl, RightCtrl, LeftMeta, RightMeta, ContextMenu, Escape,
        LeftArrow, RightArrow, UpArrow, DownArrow, Backspace, PageDown, PageUp, Home, End, Insert, Delete, CapsLock, NumLock, PrintScreen, ScrollLock, Pause,
        NumpadEnter, NumpadDivide, NumpadMultiply, NumpadPlus, NumpadMinus, NumpadPeriod, NumpadEquals,
        Numpad0, Numpad1, Numpad2, Numpad3, Numpad4, Numpad5, Numpad6, Numpad7, Numpad8, Numpad9,
        F1, F2, F3, F4, F5, F6, F7, F8, F9, F10, F11, F12,
        F13, F14, F15, F16, F17, F18, F19, F20, F21, F22, F23, F24, OEM1, OEM2, OEM3, OEM4, OEM5, MediaPlayPause, MediaRewind, MediaForward,
    }

    namespace Controls
    {
        public partial class ButtonControl
        {
            private int releasedIn = -1;

            /// <summary>What the layout of this keyboard has on it. A test may change it.</summary>
            public string displayName { get; set; } = "";

            /// <summary>A test sets it before a frame, and it is over with that frame.</summary>
            public bool wasReleasedThisFrame
            {
                get => releasedIn == Engine.FrameNumber;
                set => releasedIn = value ? Engine.FrameNumber : -1;
            }
        }
    }

    public sealed partial class Keyboard
    {
        private readonly Dictionary<Key, KeyControl> all = new Dictionary<Key, KeyControl>();

        /// <summary>The same button as the property with that name, if there is one.</summary>
        public KeyControl this[Key key]
        {
            get
            {
                if (key == Key.None) throw new ArgumentOutOfRangeException(nameof(key));
                if (all.TryGetValue(key, out KeyControl control)) return control;
                string name = $"{key}Key";
                control = GetType().GetProperty(char.ToLowerInvariant(name[0]) + name.Substring(1))?.GetValue(this) as KeyControl ?? new KeyControl();
                return all[key] = control;
            }
        }
    }

    public sealed partial class Mouse
    {
        public ButtonControl middleButton { get; } = new ButtonControl();
        public ButtonControl backButton { get; } = new ButtonControl();
        public ButtonControl forwardButton { get; } = new ButtonControl();
    }
}
