using UnityEngine.InputSystem.Controls;
using UnityStandIns;

namespace UnityEngine.InputSystem
{
    namespace Controls
    {
        public partial class ButtonControl
        {
            private int pressedIn = -1, firstAskedIn = -1;
            private bool isTap;

            /// <summary>
            /// A test sets it before a frame, and it is over with that frame. As in the Input System 1.20: one that goes up again in the same frame
            /// counts too, but not on the frame on which somebody asks for the very first time.
            /// </summary>
            public bool wasPressedThisFrame
            {
                get
                {
                    if (firstAskedIn < 0) firstAskedIn = Engine.FrameNumber;
                    return pressedIn == Engine.FrameNumber && !(isTap && firstAskedIn == Engine.FrameNumber);
                }
                set => (pressedIn, isTap) = (value ? Engine.FrameNumber : -1, false);
            }

            /// <summary>Down and up again before the next frame.</summary>
            public void Tap() => (pressedIn, isTap) = (Engine.FrameNumber, true);

            /// <summary>As a device that has just been plugged in: nobody has asked it anything.</summary>
            public void BeNew() => firstAskedIn = -1;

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

    public sealed partial class Keyboard
    {
        public static Keyboard current { get; } = new Keyboard();
        public KeyControl qKey { get; } = new KeyControl();
        public KeyControl wKey { get; } = new KeyControl();
        public KeyControl eKey { get; } = new KeyControl();
        public KeyControl rKey { get; } = new KeyControl();
        public KeyControl sKey { get; } = new KeyControl();
        public KeyControl aKey { get; } = new KeyControl();
        public KeyControl leftShiftKey { get; } = new KeyControl();
        public KeyControl rightShiftKey { get; } = new KeyControl();
        public KeyControl hKey { get; } = new KeyControl();
        public KeyControl bKey { get; } = new KeyControl();
        public KeyControl tabKey { get; } = new KeyControl();
        public KeyControl enterKey { get; } = new KeyControl();
        public KeyControl numpadEnterKey { get; } = new KeyControl();
        public KeyControl fKey { get; } = new KeyControl();
        public KeyControl digit1Key { get; } = new KeyControl();
        public KeyControl digit2Key { get; } = new KeyControl();
        public KeyControl pKey { get; } = new KeyControl();
        public KeyControl vKey { get; } = new KeyControl();
        public KeyControl xKey { get; } = new KeyControl();
        public KeyControl zKey { get; } = new KeyControl();
        public KeyControl deleteKey { get; } = new KeyControl();
        public KeyControl escapeKey { get; } = new KeyControl();
        public KeyControl backspaceKey { get; } = new KeyControl();

        /// <summary>Each letter that is typed, as the keyboard of this PC has it.</summary>
        public event System.Action<char> onTextInput;

        /// <summary>For tests.</summary>
        public void Type(string letters)
        {
            foreach (char letter in letters) onTextInput?.Invoke(letter);
        }

        /// <summary>For tests: whether anybody still listens.</summary>
        public bool IsHeard => onTextInput != null;
    }

    public sealed partial class Mouse
    {
        public static Mouse current { get; } = new Mouse();
        public Vector2Control position { get; } = new Vector2Control();
        public ButtonControl leftButton { get; } = new ButtonControl();
        public ButtonControl rightButton { get; } = new ButtonControl();
    }
}
