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
            var pressed = new DuelButtons();
            Keyboard keys = Keyboard.current;
            Mouse mouse = Mouse.current;
            if (mouse == null) return pressed;

            // Asked on every frame, also without the focus: the Input System only notices a press that is over within one frame when the button
            // has been asked before.
            pressed.RightClick = mouse.rightButton.wasPressedThisFrame;
            if (keys != null)
            {
                pressed.Stop = keys.sKey.wasPressedThisFrame;
                pressed.Hold = keys.hKey.wasPressedThisFrame;
                pressed.Q = keys.qKey.wasPressedThisFrame;
                pressed.W = keys.wKey.wasPressedThisFrame;
                pressed.E = keys.eKey.wasPressedThisFrame;
                pressed.R = keys.rKey.wasPressedThisFrame;
                pressed.Recall = keys.bKey.wasPressedThisFrame;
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
            return pressed;
        }

        /// <summary>The left button, which only the windows of the interface use.</summary>
        public static bool IsClicked() => Mouse.current != null && Application.isFocused && Mouse.current.leftButton.wasPressedThisFrame;

        /// <summary>Where the mouse is, counted from the bottom of the window.</summary>
        public static Vector2 At() => Mouse.current == null ? default : Mouse.current.position.ReadValue();

        public static bool IsAgainPressed()
        {
            Keyboard keys = Keyboard.current;
            return keys != null && Application.isFocused && (keys.enterKey.wasPressedThisFrame || keys.numpadEnterKey.wasPressedThisFrame);
        }

        /// <summary>The table of all six is there as long as Tab is down.</summary>
        public static bool IsTableHeld() => Keyboard.current != null && Application.isFocused && Keyboard.current.tabKey.isPressed;

        /// <summary>The first seat of the side the player picks, 1 for blue and 2 for red. Null while he has not.</summary>
        public static int? ChosenSeat()
        {
            Keyboard keys = Keyboard.current;
            if (keys == null || !Application.isFocused) return null;
            if (keys.digit1Key.wasPressedThisFrame) return 0;
            if (keys.digit2Key.wasPressedThisFrame) return 3;
            return null;
        }

        /// <summary>The point of the flat map under this point of the window (SPEC section 04).</summary>
        public static MapPoint GroundUnder(Camera view, Vector2 cursor)
        {
            Ray ray = view.ScreenPointToRay(new Vector3(cursor.x, cursor.y, 0f));
            Vector3 point = ray.origin - ray.direction * (ray.origin.y / ray.direction.y);
            return new MapPoint(point.x, point.z);
        }
    }
}
