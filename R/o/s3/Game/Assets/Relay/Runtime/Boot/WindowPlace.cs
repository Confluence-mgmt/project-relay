using System;
using System.Collections;
using UnityEngine;

namespace Relay.Game
{
    /// <summary>Puts the game window on one half of the screen, so that two of them fit side by side.</summary>
    public static class WindowPlace
    {
        // Room for the title bar and the frame that Windows draws around the picture.
        private const int TitlePixels = 40, FramePixels = 16;

        /// <param name="place">"left", "right" or "middle".</param>
        public static IEnumerator Move(string place)
        {
            if (Application.isEditor) yield break;
            DisplayInfo screen = Screen.mainWindowDisplayInfo;
            // Without the taskbar.
            var (size, position) = Fit(place, screen.workArea);
            Screen.SetResolution(size.x, size.y, FullScreenMode.Windowed);
            // The new size counts from the end of this frame.
            yield return null;
            yield return null;
            yield return Screen.MoveMainWindowTo(screen, position);
        }

        /// <summary>The largest 16:9 picture that fits, and where the corner of its window goes.</summary>
        public static (Vector2Int Size, Vector2Int Position) Fit(string place, RectInt area)
        {
            int room = place == "middle" ? area.width * 4 / 5 : area.width / 2;
            int width = Math.Min(room - FramePixels, (area.height - TitlePixels - FramePixels) * 16 / 9);
            int height = width * 9 / 16;
            int x = area.x + (place == "right" ? area.width - room : place == "middle" ? (area.width - room) / 2 : 0);
            int y = area.y + (area.height - height - TitlePixels) / 2;
            return (new Vector2Int(width, height), new Vector2Int(x, y));
        }
    }
}
