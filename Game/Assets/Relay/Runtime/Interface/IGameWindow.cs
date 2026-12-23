using UnityEngine;

namespace Relay.Game
{
    /// <summary>
    /// A window that the player opens over the game, such as the shop or the settings. <see cref="DuelScreen.Windows"/> holds them, and calls each of these
    /// on every frame, also while it is closed.
    /// </summary>
    public interface IGameWindow
    {
        /// <summary>First on a frame, before any order is read. Nothing that is pressed is used here: a window above may want it, see <see cref="Filter"/>.</summary>
        void Update(Camera view, float now);

        /// <summary>Takes away what was meant for this window: orders, the click and Enter for "Play again", and 1 and 2 on the title. The uppermost is asked first.
        /// So what is in here now is all that is left for this window: its own keys count only with <see cref="DuelButtons.HasKeys"/>. One that covers everything
        /// leaves <c>new DuelButtons()</c>.</summary>
        void Filter(ref DuelButtons pressed, Camera view);

        /// <summary>Last, over everything else. The pen is ready.</summary>
        void Draw(HudPen pen, Camera view);

        /// <summary>Another match, or the same one after the connection broke.</summary>
        void Forget();
    }
}
