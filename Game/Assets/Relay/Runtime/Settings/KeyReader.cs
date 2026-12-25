using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

namespace Relay.Game
{
    /// <summary>
    /// Reads the actions of a match by the keys the player has chosen. <see cref="Read"/> once a frame, then ask. It asks every key on every frame, also
    /// without the focus: the Input System only notices a press that is over within one frame when the button has been asked before.
    /// </summary>
    public sealed class KeyReader
    {
        private static readonly GameKey[] All = (GameKey[])Enum.GetValues(typeof(GameKey));
        private static readonly Key[] OfUnity = Array.ConvertAll(All, key => Enum.TryParse(key.ToString(), out Key found) ? found : Key.None);

        private readonly bool[] pressed = new bool[ActionInfo.All.Count], held = new bool[ActionInfo.All.Count], released = new bool[ActionInfo.All.Count], byMouse = new bool[ActionInfo.All.Count];

        public bool IsPressed(GameAction action) => pressed[(int)action];
        public bool IsHeld(GameAction action) => held[(int)action];
        public bool IsReleased(GameAction action) => released[(int)action];

        /// <summary>Whether it was a button of the mouse that pressed it. Over a window that click means something else.</summary>
        public bool IsPressedByMouse(GameAction action) => byMouse[(int)action];

        /// <param name="isTyping">Then letters and signs are no keys.</param>
        public void Read(KeySet keys, bool isTyping = false)
        {
            bool hasFocus = Application.isFocused;
            for (int i = 0; i < pressed.Length; i++)
            {
                pressed[i] = held[i] = released[i] = byMouse[i] = false;
                for (int place = 0; place < KeySet.Places; place++)
                {
                    GameKey key = keys.Of((GameAction)i, place);
                    if (!(ButtonOf(key) is ButtonControl button)) continue;
                    bool down = button.wasPressedThisFrame, up = button.wasReleasedThisFrame, isDown = button.isPressed;
                    if (isTyping && KeyNames.Writes(key)) continue; // but it was asked
                    pressed[i] |= down && hasFocus;
                    byMouse[i] |= down && hasFocus && key >= GameKey.MouseLeft && key <= GameKey.MouseForward;
                    released[i] |= up && hasFocus;
                    held[i] |= isDown && hasFocus;
                }
            }
        }

        /// <summary>Whether one of its keys is down now. For whoever asks between two <see cref="Read"/>.</summary>
        public static bool IsDown(KeySet keys, GameAction action, bool isTyping)
        {
            for (int place = 0; place < KeySet.Places; place++)
                if (ButtonOf(keys.Of(action, place)) is ButtonControl button && button.isPressed && !(isTyping && KeyNames.Writes(keys.Of(action, place)))) return Application.isFocused;
            return false;
        }

        /// <summary>Any key or button that went down in this frame. For the window that asks for one.</summary>
        internal static GameKey Caught()
        {
            var caught = GameKey.None;
            for (int i = 1; i < All.Length; i++)
                if (ButtonOf(All[i]) is ButtonControl button && button.wasPressedThisFrame && caught == GameKey.None) caught = All[i];
            // Windows may send a left Ctrl together with the AltGr of a German keyboard. He pressed only the one on the right.
            bool isAltGr = caught == GameKey.LeftCtrl && ButtonOf(GameKey.RightAlt) is ButtonControl right && right.wasPressedThisFrame;
            return isAltGr ? GameKey.RightAlt : caught;
        }

        /// <summary>What stands on that key on this keyboard: Z on a German one where an English one has Y.</summary>
        public static string NameOn(GameKey key)
        {
            if (!KeyNames.IsLetterOrSign(key) || !(ButtonOf(key) is ButtonControl button)) return KeyNames.Of(key);
            string name = button.displayName;
            return string.IsNullOrWhiteSpace(name) || name.Length > 3 ? KeyNames.Of(key) : name.ToUpperInvariant();
        }

        /// <summary>Null if this PC has no such button.</summary>
        public static ButtonControl ButtonOf(GameKey key)
        {
            Mouse mouse = Mouse.current;
            switch (key)
            {
                case GameKey.None: return null;
                case GameKey.MouseLeft: return mouse?.leftButton;
                case GameKey.MouseRight: return mouse?.rightButton;
                case GameKey.MouseMiddle: return mouse?.middleButton;
                case GameKey.MouseBack: return mouse?.backButton;
                case GameKey.MouseForward: return mouse?.forwardButton;
            }
            Key found = OfUnity[(int)key];
            return found == Key.None || Keyboard.current == null ? null : Keyboard.current[found];
        }
    }

    /// <summary>What the player pressed for the settings in this frame.</summary>
    public struct SettingsButtons
    {
        public bool Click, IsMouseHeld, Enter, Escape, Up, Down, Left, Right, NextPage, LastPage, Clear;

        /// <summary>Any key at all, while the window waits for one.</summary>
        public GameKey Caught;

        /// <summary>In the window, from its lower left corner.</summary>
        public Vector2 Mouse;
    }

    /// <summary>Reads mouse and keyboard for the settings. Its own keys never change, or a wrong choice could lock somebody out.</summary>
    public sealed class SettingsControls
    {
        private const float FirstWait = 0.35f, NextWait = 0.06f;

        private float nextAt;

        /// <param name="isCatching">The window waits for a key: every one counts for that, and only Escape and the left button keep their meaning.</param>
        public SettingsButtons Read(bool isCatching)
        {
            GameKey caught = KeyReader.Caught(); // on every frame: see KeyReader
            var read = new SettingsButtons { Mouse = Mouse.current?.position.ReadValue() ?? default };
            bool left = Repeats(GameKey.LeftArrow, GameKey.RightArrow, out bool right);
            if (!Application.isFocused) return read;
            read.Click = caught == GameKey.MouseLeft;
            read.IsMouseHeld = KeyReader.ButtonOf(GameKey.MouseLeft)?.isPressed ?? false;
            // By itself: in a fight another key often goes down in the same frame, and only one is caught.
            read.Escape = KeyReader.ButtonOf(GameKey.Escape)?.wasPressedThisFrame ?? false;
            if (isCatching)
            {
                read.Caught = caught;
                return read;
            }
            read.Enter = caught == GameKey.Enter || caught == GameKey.NumpadEnter || caught == GameKey.Space;
            read.Up = caught == GameKey.UpArrow;
            read.Down = caught == GameKey.DownArrow;
            read.Left = left;
            read.Right = right;
            read.NextPage = caught == GameKey.Tab || caught == GameKey.PageDown;
            read.LastPage = caught == GameKey.PageUp;
            read.Clear = caught == GameKey.Delete || caught == GameKey.Backspace;
            return read;
        }

        // A slider has up to thirty steps, so a key that stays down goes on.
        private bool Repeats(GameKey one, GameKey other, out bool isOther)
        {
            bool first = Now(one, out bool isFirstDown), second = Now(other, out bool isSecondDown);
            isOther = second;
            if (first || second) nextAt = Time.unscaledTime + FirstWait;
            else if ((isFirstDown || isSecondDown) && Time.unscaledTime >= nextAt)
            {
                nextAt = Time.unscaledTime + NextWait;
                isOther = isSecondDown;
                return isFirstDown && !isSecondDown;
            }
            return first;
        }

        private static bool Now(GameKey key, out bool isDown)
        {
            ButtonControl button = KeyReader.ButtonOf(key);
            isDown = button != null && button.isPressed;
            return button != null && button.wasPressedThisFrame;
        }
    }
}
