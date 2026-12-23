using UnityEngine;

namespace Relay.Game
{
    /// <summary>
    /// The settings as one of <see cref="DuelScreen.Windows"/>. It belongs above all others, and <see cref="Opener"/> below all of them: Escape closes whatever is open, the
    /// uppermost first, and opens the settings only when nobody else wanted it.
    /// </summary>
    public sealed class SettingsScreen : IGameWindow
    {
        private readonly SettingsControls controls = new SettingsControls();
        private SettingsButtons read;
        private float now;

        public SettingsScreen(SettingsWindow window)
        {
            Window = window;
            Opener = new Below(this);
        }

        public SettingsWindow Window { get; }

        /// <summary>The first of the windows.</summary>
        public IGameWindow Opener { get; }

        public void Update(Camera view, float now) => this.now = now;

        /// <summary>Everything happens here and not in Update: only now it is known what a window above has left.</summary>
        public void Filter(ref DuelButtons pressed, Camera view)
        {
            read = controls.Read(Window.IsCatching); // on every frame, see there
            if (!pressed.HasKeys) read = new SettingsButtons { Mouse = read.Mouse };
            Window.Update(read, view, now);
            // Also F, which he may be holding: who looks at his settings claims nothing.
            if (Window.TakesInput) pressed = new DuelButtons();
        }

        public void Draw(HudPen pen, Camera view) => Window.Draw(pen, view);

        /// <summary>A line that breaks does not close what he is looking at.</summary>
        public void Forget() { }

        private sealed class Below : IGameWindow
        {
            private readonly SettingsScreen screen;

            public Below(SettingsScreen screen) => this.screen = screen;

            public void Update(Camera view, float now) { }

            public void Filter(ref DuelButtons pressed, Camera view)
            {
                if (!pressed.HasKeys || !screen.read.Escape) return;
                screen.Window.Open();
                pressed = new DuelButtons();
            }

            public void Draw(HudPen pen, Camera view) { }
            public void Forget() { }
        }
    }
}
