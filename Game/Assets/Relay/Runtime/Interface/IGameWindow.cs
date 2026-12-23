using UnityEngine;

namespace Relay.Game
{
    /// <summary>
    /// A window that the player opens over the game, such as the shop or the settings. <see cref="DuelScreen.Windows"/> holds them, and calls each of these
    /// on every frame, also while it is closed.
    /// </summary>
    public interface IGameWindow
    {
        /// <summary>First on a frame, before any order is read.</summary>
        void Update(Camera view, float now);

        /// <summary>Takes away from the fight what was meant for this window.</summary>
        void Filter(ref DuelButtons pressed, Camera view);

        /// <summary>Last, over everything else. The pen is ready.</summary>
        void Draw(HudPen pen, Camera view);

        /// <summary>Another match, or the same one after the connection broke.</summary>
        void Forget();
    }
}
