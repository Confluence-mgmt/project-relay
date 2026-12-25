using Relay.Sim;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Relay.Game
{
    /// <summary>Reads mouse and keyboard for the match, by the keys the player has chosen.</summary>
    public static class DuelControls
    {
        private static readonly KeyReader Reader = new KeyReader();

        // The last frame with the focus, and the first one after it was gone.
        private static int focusedIn = -2, cameBackIn = -2;

        /// <summary>The player's own. There is one player and one keyboard, so there is one of these.</summary>
        public static KeySet Keys { get; set; } = new KeySet();

        /// <summary>Whether one of its keys went down in this frame, for a window that has keys of its own. Only after <see cref="Read"/>.</summary>
        public static bool IsPressed(GameAction action) => Reader.IsPressed(action);

        /// <summary>What was pressed since the last frame. Nothing while another window has the focus.</summary>
        public static DuelButtons Read(Camera view)
        {
            var pressed = new DuelButtons { HasKeys = true };
            Keyboard keys = Keyboard.current;
            Mouse mouse = Mouse.current;
            // Asked on every frame, also without the focus: the Input System only notices a press that is over within one frame when the button
            // has been asked before.
            Reader.Read(Keys);
            if (keys != null)
            {
                pressed.Again = keys.enterKey.wasPressedThisFrame | keys.numpadEnterKey.wasPressedThisFrame;
                bool isLower = keys.digit2Key.wasPressedThisFrame;
                pressed.Seat = keys.digit1Key.wasPressedThisFrame ? 0 : isLower ? 3 : (int?)null; // the title says 1 and 2, whatever he has chosen for the match
            }
            if (mouse == null) return Application.isFocused ? pressed : new DuelButtons();

            pressed.RightClick = IsPressed(GameAction.Move);
            pressed.LeftClick = mouse.leftButton.wasPressedThisFrame;
            pressed.Stop = IsPressed(GameAction.Stop);
            pressed.Hold = IsPressed(GameAction.Hold);
            pressed.Q = IsPressed(GameAction.Q);
            pressed.W = IsPressed(GameAction.W);
            pressed.E = IsPressed(GameAction.E);
            pressed.R = IsPressed(GameAction.R);
            pressed.Recall = IsPressed(GameAction.Recall);
            pressed.Claim = IsPressed(GameAction.Interact);
            pressed.HoldsClaim = Reader.IsHeld(GameAction.Interact);
            pressed.TogglesFollow = IsPressed(GameAction.Follow);
            pressed.HoldsCentre = Reader.IsHeld(GameAction.Centre);
            pressed.LookX = (Reader.IsHeld(GameAction.LookRight) ? 1 : 0) - (Reader.IsHeld(GameAction.LookLeft) ? 1 : 0);
            pressed.LookY = (Reader.IsHeld(GameAction.LookUp) ? 1 : 0) - (Reader.IsHeld(GameAction.LookDown) ? 1 : 0);
            pressed.Choice = IsPressed(GameAction.ChooseLeft) ? ChoiceSide.Left : IsPressed(GameAction.ChooseRight) ? ChoiceSide.Right : (ChoiceSide?)null;
            pressed.Lane = pressed.Choice is ChoiceSide side ? side == ChoiceSide.Left ? SmithLane.Upper : SmithLane.Lower : (SmithLane?)null;
            if (!Application.isFocused) return new DuelButtons();
            if (Time.frameCount > focusedIn + 1)
            {
                cameBackIn = Time.frameCount;
                KeyCaps.Forget();
            }
            focusedIn = Time.frameCount;
            // The click that brings the window to the front may go down a frame before it has the focus. It is an order all the same.
            pressed.RightClick |= cameBackIn == Time.frameCount && Reader.IsHeld(GameAction.Move);

            Vector2 cursor = mouse.position.ReadValue();
            pressed.Cursor = GroundUnder(view, cursor);
            pressed.Mouse = cursor;
            pressed.HasCursor = view.pixelRect.Contains(cursor);
            // A click on the black bars is not a click on the map.
            pressed.RightClick &= pressed.HasCursor;
            return pressed;
        }

        /// <summary>Where the mouse is, counted from the bottom of the window.</summary>
        public static Vector2 At() => Mouse.current == null ? default : Mouse.current.position.ReadValue();

        /// <summary>The table of all six is there as long as its key is down.</summary>
        public static bool IsTableHeld() => KeyReader.IsDown(Keys, GameAction.Table);

        /// <summary>The point of the flat map under this point of the window (SPEC section 04).</summary>
        public static MapPoint GroundUnder(Camera view, Vector2 cursor)
        {
            Ray ray = view.ScreenPointToRay(new Vector3(cursor.x, cursor.y, 0f));
            Vector3 point = ray.origin - ray.direction * (ray.origin.y / ray.direction.y);
            return new MapPoint(point.x, point.z);
        }
    }
}
