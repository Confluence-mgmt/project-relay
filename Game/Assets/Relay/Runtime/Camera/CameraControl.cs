using System;
using Relay.Sim;

namespace Relay.Game
{
    /// <summary>
    /// What the picture looks at (SPEC section 04). It goes along with the own hero, or it is free: then the edge of the window and four keys move it, and it stays
    /// where it is. As long as one key is held it is on the hero again. No Unity types, so it can be checked without the editor.
    /// </summary>
    public sealed class CameraControl
    {
        /// <summary>How near to the edge the mouse has to be, in parts of the height of the picture.</summary>
        public const float EdgePart = 0.008f;

        private MapPoint at;
        private bool isPlaced;

        /// <summary>Whether it goes along with the hero.</summary>
        public bool IsFollowing { get; private set; } = true;

        /// <summary>A new match begins as the player has set it.</summary>
        public void Begin(bool isFollowing)
        {
            IsFollowing = isFollowing;
            isPlaced = false;
        }

        /// <param name="own">Where the own hero is drawn. Null as long as nobody knows.</param>
        /// <param name="pressed">What the windows have left of it.</param>
        /// <param name="edge">Which edge the mouse touches: -1, 0 or 1 to the right and up. See <see cref="EdgeAt"/>.</param>
        /// <param name="metresPerSecond">How fast it moves when it is free.</param>
        /// <param name="seconds">Since the last frame.</param>
        /// <returns>The middle of the picture. Null as long as there is nothing to look at.</returns>
        public MapPoint? Follow(MapPoint? own, in DuelButtons pressed, (int X, int Y) edge, float metresPerSecond, float seconds)
        {
            if (pressed.TogglesFollow) IsFollowing = !IsFollowing;
            if (own is MapPoint hero && (IsFollowing || !isPlaced || pressed.HoldsCentre))
            {
                at = hero;
                isPlaced = true;
                return at;
            }
            if (!isPlaced) return null;
            if (IsFollowing || pressed.HoldsCentre) return at;
            int x = Math.Sign(pressed.LookX + edge.X), y = Math.Sign(pressed.LookY + edge.Y);
            if (x == 0 && y == 0) return at;
            // Not faster in a corner.
            float way = metresPerSecond * seconds / (x != 0 && y != 0 ? 1.41421356f : 1f);
            const float right = Crossroads.HalfWidthMm / 1000f, top = Crossroads.HalfHeightMm / 1000f;
            at = new MapPoint(Math.Max(-right, Math.Min(right, at.X + x * way)), Math.Max(-top, Math.Min(top, at.Y + y * way)));
            return at;
        }

        /// <param name="x">The mouse in the picture, from its lower left corner.</param>
        public static (int X, int Y) EdgeAt(float x, float y, float width, float height)
        {
            float near = Math.Max(2f, height * EdgePart);
            return (x < near ? -1 : x >= width - near ? 1 : 0, y < near ? -1 : y >= height - near ? 1 : 0);
        }
    }
}
