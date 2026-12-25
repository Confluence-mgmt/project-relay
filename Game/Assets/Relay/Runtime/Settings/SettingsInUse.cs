using UnityEngine;

namespace Relay.Game
{
    /// <summary>
    /// Carries what the player has set to whatever shows it: colours of the teams, size of the interface, width of the view and the pointer. What is asked
    /// for on every frame anyway, such as keys and sounds, reads the settings itself.
    /// </summary>
    public sealed class SettingsInUse
    {
        private readonly Pointer pointer = new Pointer();
        private GameSettings of;
        private int version;

        /// <returns>Whether anything is new. Then what was painted once has to be painted again.</returns>
        public bool Follow(GameSettings settings, RelayCamera view)
        {
            if (of == settings && version == settings.Version) return false;
            (of, version) = (settings, settings.Version);
            TeamColours.Now = TeamColours.Of(settings.Colours);
            HudPen.Size = settings[SettingId.InterfaceSize] / 100f;
            view.WorldWidth = settings[SettingId.ViewWidth];
            pointer.Show(settings[SettingId.PointerSize]);
            return true;
        }

        /// <summary>The game closes. In the editor the next one would begin with all of this.</summary>
        public void Forget()
        {
            TeamColours.Now = TeamColours.Of(ColourSight.Usual);
            HudPen.Size = 1f;
            pointer.Destroy();
        }
    }
}
