using UnityEngine.InputSystem.Controls;
using UnityStandIns;

namespace UnityEngine.InputSystem
{
    namespace Controls
    {
        public class ButtonControl
        {
            private int pressedIn = -1;

            /// <summary>A test sets it before a frame, and it is over with that frame.</summary>
            public bool wasPressedThisFrame
            {
                get => pressedIn == Engine.FrameNumber;
                set => pressedIn = value ? Engine.FrameNumber : -1;
            }

            /// <summary>A test sets it, and takes it back.</summary>
            public bool isPressed { get; set; }
        }

        public sealed class KeyControl : ButtonControl { }

        public sealed class Vector2Control
        {
            /// <summary>For tests.</summary>
            public Vector2 Value { get; set; }

            public Vector2 ReadValue() => Value;
        }
    }

    public sealed class Keyboard
    {
        public static Keyboard current { get; } = new Keyboard();
        public KeyControl qKey { get; } = new KeyControl();
        public KeyControl wKey { get; } = new KeyControl();
        public KeyControl eKey { get; } = new KeyControl();
        public KeyControl rKey { get; } = new KeyControl();
        public KeyControl sKey { get; } = new KeyControl();
        public KeyControl hKey { get; } = new KeyControl();
        public KeyControl bKey { get; } = new KeyControl();
        public KeyControl tabKey { get; } = new KeyControl();
        public KeyControl enterKey { get; } = new KeyControl();
        public KeyControl numpadEnterKey { get; } = new KeyControl();
        public KeyControl digit1Key { get; } = new KeyControl();
        public KeyControl digit2Key { get; } = new KeyControl();
    }

    public sealed class Mouse
    {
        public static Mouse current { get; } = new Mouse();
        public Vector2Control position { get; } = new Vector2Control();
        public ButtonControl rightButton { get; } = new ButtonControl();
    }
}
