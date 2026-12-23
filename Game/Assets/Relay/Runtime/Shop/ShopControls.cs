using System.Text;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Relay.Game
{
    /// <summary>What the player pressed for the shop in this frame.</summary>
    public struct ShopButtons
    {
        /// <summary>P: open and close. V: the next good thing. Z: take back. X or Delete: sell what he points at.</summary>
        public bool Toggle, BuyNext, Undo, Sell;

        public bool Enter, Escape, Backspace, Click, RightClick;

        /// <summary>Letters for the search. Null for none.</summary>
        public string Typed;

        /// <summary>In the window, from its lower left corner.</summary>
        public Vector2 Mouse;
    }

    /// <summary>Reads mouse and keyboard for the shop, as <see cref="DuelControls"/> does for the fight.</summary>
    public sealed class ShopControls
    {
        private readonly StringBuilder typed = new StringBuilder();
        private Keyboard heard; // whose letters are collected

        /// <param name="isTyping">Whether letters are wanted at all.</param>
        public ShopButtons Read(bool isTyping)
        {
            Keyboard keys = Keyboard.current;
            Mouse mouse = Mouse.current;
            Listen(isTyping ? keys : null);
            var pressed = new ShopButtons
            {
                Toggle = DuelControls.IsPressed(GameAction.Shop), BuyNext = DuelControls.IsPressed(GameAction.BuyNext), Undo = DuelControls.IsPressed(GameAction.TakeBack),
                Sell = DuelControls.IsPressed(GameAction.Sell),
            };
            // Asked on every frame, also without the focus: see DuelControls.
            if (keys != null)
            {
                pressed.Enter = keys.enterKey.wasPressedThisFrame | keys.numpadEnterKey.wasPressedThisFrame;
                pressed.Escape = keys.escapeKey.wasPressedThisFrame;
                pressed.Backspace = keys.backspaceKey.wasPressedThisFrame;
            }
            if (mouse != null)
            {
                pressed.Click = mouse.leftButton.wasPressedThisFrame;
                pressed.RightClick = mouse.rightButton.wasPressedThisFrame;
                pressed.Mouse = mouse.position.ReadValue();
            }
            if (typed.Length > 0)
            {
                pressed.Typed = typed.ToString();
                typed.Clear();
            }
            return Application.isFocused ? pressed : new ShopButtons { Mouse = pressed.Mouse };
        }

        /// <summary>What the windows above the shop have left of it.</summary>
        public static ShopButtons Left(ShopButtons read, in DuelButtons left)
        {
            if (!left.HasKeys) read = new ShopButtons { Click = read.Click, RightClick = read.RightClick };
            read.Enter &= left.Again;
            read.Click &= left.LeftClick;
            // Walking may be on another key. Then nobody but the shop wants this button.
            read.RightClick &= left.RightClick || left.HasKeys && DuelControls.Keys.ActionOf(GameKey.MouseRight) != GameAction.Move;
            read.Mouse = left.Mouse;
            return read;
        }

        /// <summary>Letters come by an event and not by asking, so that they are the ones on the keys of this keyboard. OnGUI gets none (activeInputHandler 1).</summary>
        private void Listen(Keyboard to)
        {
            if (heard == to) return;
            if (heard != null) heard.onTextInput -= Hear;
            heard = to;
            typed.Clear();
            if (heard != null) heard.onTextInput += Hear;
        }

        private void Hear(char letter)
        {
            if (!char.IsControl(letter)) typed.Append(letter);
        }

        public void Stop() => Listen(null);
    }
}
