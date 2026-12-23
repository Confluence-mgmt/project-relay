using UnityEngine;
using UnityEngine.InputSystem;

namespace Relay.Game
{
    /// <summary>Reads mouse and keyboard. The only file that knows the Input System.</summary>
    public static class DuelControls
    {
        // The last frame with the focus, and the first one after it was gone.
        private static int focusedIn = -2, cameBackIn = -2;

        /// <summary>What was pressed since the last frame. Nothing while another window has the focus.</summary>
        public static DuelButtons Read(Camera view)
        {
            var pressed = new DuelButtons { HasKeys = true };
            bool isLower = false;
            Keyboard keys = Keyboard.current;
            Mouse mouse = Mouse.current;
            if (keys != null)
            {
                pressed.Again = keys.enterKey.wasPressedThisFrame | keys.numpadEnterKey.wasPressedThisFrame;
                isLower = keys.digit2Key.wasPressedThisFrame;
                pressed.Seat = keys.digit1Key.wasPressedThisFrame ? 0 : isLower ? 3 : (int?)null;
            }
            if (mouse == null) return Application.isFocused ? pressed : new DuelButtons();

            // Asked on every frame, also without the focus: the Input System only notices a press that is over within one frame when the button
            // has been asked before.
            pressed.RightClick = mouse.rightButton.wasPressedThisFrame;
            pressed.LeftClick = mouse.leftButton.wasPressedThisFrame;
            if (keys != null)
            {
                pressed.AttackKey = keys.aKey.wasPressedThisFrame;
                pressed.Stop = keys.sKey.wasPressedThisFrame;
                pressed.Hold = keys.hKey.wasPressedThisFrame;
                pressed.Q = keys.qKey.wasPressedThisFrame;
                pressed.W = keys.wKey.wasPressedThisFrame;
                pressed.E = keys.eKey.wasPressedThisFrame;
                pressed.R = keys.rKey.wasPressedThisFrame;
                pressed.Recall = keys.bKey.wasPressedThisFrame;
                pressed.Claim = keys.fKey.wasPressedThisFrame;
                pressed.HoldsClaim = keys.fKey.isPressed;
                pressed.Lane = keys.digit1Key.wasPressedThisFrame ? Relay.Sim.SmithLane.Upper : isLower ? Relay.Sim.SmithLane.Lower : (Relay.Sim.SmithLane?)null;
            }
            if (!Application.isFocused) return new DuelButtons();
            if (Time.frameCount > focusedIn + 1) cameBackIn = Time.frameCount;
            focusedIn = Time.frameCount;
            // The click that brings the window to the front may go down a frame before it has the focus. It is an order all the same.
            pressed.RightClick |= cameBackIn == Time.frameCount && mouse.rightButton.isPressed;

            Vector2 cursor = mouse.position.ReadValue();
            pressed.Cursor = GroundUnder(view, cursor);
            pressed.Mouse = cursor;
            pressed.HasCursor = view.pixelRect.Contains(cursor);
            // A click on the black bars is not a click on the map.
            pressed.RightClick &= pressed.HasCursor;
            pressed.HasShift = keys != null && (keys.leftShiftKey.isPressed || keys.rightShiftKey.isPressed);
            return pressed;
        }

        /// <summary>Where the mouse is, counted from the bottom of the window.</summary>
        public static Vector2 At() => Mouse.current == null ? default : Mouse.current.position.ReadValue();

        /// <summary>The table of all six is there as long as Tab is down.</summary>
        public static bool IsTableHeld() => Keyboard.current != null && Application.isFocused && Keyboard.current.tabKey.isPressed;

        /// <summary>The point of the flat map under this point of the window (SPEC section 04).</summary>
        public static MapPoint GroundUnder(Camera view, Vector2 cursor)
        {
            Ray ray = view.ScreenPointToRay(new Vector3(cursor.x, cursor.y, 0f));
            Vector3 point = ray.origin - ray.direction * (ray.origin.y / ray.direction.y);
            return new MapPoint(point.x, point.z);
        }
    }
}
