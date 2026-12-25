using System;
using UnityEngine;

namespace Relay.Game
{
    /// <summary>
    /// The settings on screen. Every change counts at once, and half a second later it is on the disk.
    /// <para>For whoever puts it on the screen, on every frame: <see cref="Update"/> first, and <see cref="Draw"/> last in OnGUI. In between, nothing else
    /// may use a key or a click while <see cref="TakesInput"/>, not even the Escape that opens this window. It is still true in the frame in which the window
    /// closes, where <see cref="IsShown"/> is not: the press that closed it is no order. When the game closes: <see cref="SaveNow"/>.</para>
    /// </summary>
    public sealed class SettingsWindow
    {
        private const float SaveAfterSeconds = 0.5f;
        private const string NotSaved = "Your settings could not be saved. They last until you close the game";

        private readonly SettingsPainter painter = new SettingsPainter();
        private readonly SettingsFile file;

        private int seenVersion, triedVersion, savedVersion, closedIn = -1;
        private float changedAt;
        private SettingId? dragged;
        private bool isResetArmed;

        /// <param name="file">Where they are kept. Null in a test that needs none.</param>
        public SettingsWindow(GameSettings settings, SettingsFile file)
        {
            Settings = settings;
            this.file = file;
            seenVersion = triedVersion = savedVersion = settings.Version;
        }

        public GameSettings Settings { get; }

        public bool IsShown { get; private set; }

        /// <summary>Every key and click of this frame is for this window: while it is open, and to the end of the frame in which it closes.</summary>
        public bool TakesInput => IsShown || closedIn == Time.frameCount;

        public SettingPage Page { get; private set; }

        /// <summary>Where the arrow keys are.</summary>
        public SettingsSpot Focus { get; private set; }

        /// <summary>Whether the last thing he did was with the keys. Only then the focus is drawn.</summary>
        public bool IsByKeys { get; private set; }

        /// <summary>What the mouse is on.</summary>
        public SettingsSpot Hover { get; private set; }

        /// <summary>The box that waits for a key.</summary>
        public (GameAction Action, int Place)? Catching { get; private set; }

        /// <summary>The key that he wants for <see cref="Catching"/>, and who has it already. Null when there is no question.</summary>
        public (GameKey Key, GameAction Owner)? Question { get; private set; }

        /// <summary>The next press puts the page back to the start.</summary>
        public bool IsResetArmed => isResetArmed;

        /// <summary>Something to say at the bottom, until he does the next thing. Null for the help to whatever he points at.</summary>
        public string Message { get; private set; }

        /// <summary>In percent. While he drags that very slider the window stays as it is, or it would run away from the mouse.</summary>
        public int Size { get; private set; } = 100;

        public void Open(SettingPage page = SettingPage.Keys)
        {
            IsShown = true;
            IsByKeys = false;
            painter.LearnKeys();
            Size = Settings[SettingId.InterfaceSize];
            Turn(page);
            if (Settings.Notes.Count > 0) Message = Settings.Notes.Count == 1 ? Settings.Notes[0] : $"{Settings.Notes[0]}. And {Settings.Notes.Count - 1} more";
            Settings.Notes.Clear();
        }

        public void Close()
        {
            if (IsShown) closedIn = Time.frameCount;
            IsShown = false;
            Catching = null;
            Question = null;
            dragged = null;
            SaveNow();
        }

        /// <summary>Puts on the disk what is not there yet, also what did not work before. Also right before the game closes.</summary>
        public void SaveNow()
        {
            if (savedVersion == Settings.Version) return;
            triedVersion = Settings.Version;
            if (file == null || file.Save(Settings))
            {
                savedVersion = triedVersion;
                if (Message == NotSaved) Message = null;
            }
            else Message = NotSaved;
        }

        /// <summary>Whether <see cref="SettingsControls.Read"/> shall bring any key at all.</summary>
        public bool IsCatching => Catching != null && Question == null;

        public void Update(in SettingsButtons pressed, Camera view, float now)
        {
            if (!IsShown) return;
            Vector2 at = InWindow(view, pressed.Mouse);
            Hover = SettingsPlaces.At(at, Page, Question != null);
            if (IsAnything(pressed))
            {
                Message = null;
                if (!(pressed.Click && Hover.Kind == SettingsSpotKind.Reset) && !(pressed.Enter && Focus.Kind == SettingsSpotKind.Reset)) isResetArmed = false;
                if (pressed.Caught == GameKey.None) IsByKeys = !pressed.Click;
            }

            if (Question != null) Answer(pressed);
            else if (Catching != null) Catch(pressed);
            else if (pressed.Escape) Close();
            else if (pressed.Click) Click(at);
            else Walk(pressed);
            if (!IsShown) return;

            if (dragged is SettingId slider)
            {
                if (pressed.IsMouseHeld) Settings.Set(slider, SettingsPlaces.ValueAt(slider, at.x));
                else dragged = null;
            }
            if (dragged != SettingId.InterfaceSize) Size = Settings[SettingId.InterfaceSize];

            if (seenVersion != Settings.Version)
            {
                seenVersion = Settings.Version;
                changedAt = now;
            }
            // Only once for each change: a full disk is not asked on every frame. Closing the window asks again.
            if (dragged == null && triedVersion != Settings.Version && now >= changedAt + SaveAfterSeconds) SaveNow();
        }

        public void Draw(HudPen pen, Camera view)
        {
            if (IsShown && pen.Prepare(view)) painter.Draw(pen, view, this);
        }

        // ---- the mouse -------------------------------------------------------------------------------------------------------------------

        private Vector2 InWindow(Camera view, Vector2 mouse)
        {
            float unit = SettingsPlaces.UnitOf(view, Size);
            Rect window = SettingsPlaces.Of(HudPen.Area(view), unit);
            return new Vector2((mouse.x - window.x) / unit, (Screen.height - mouse.y - window.y) / unit);
        }

        private void Click(Vector2 at)
        {
            if (Hover.Kind == SettingsSpotKind.None) return;
            if (Hover.Kind != SettingsSpotKind.Close && Hover.Kind != SettingsSpotKind.Page) Focus = Hover;
            switch (Hover.Kind)
            {
                case SettingsSpotKind.Page: Turn((SettingPage)Hover.Row); break;
                case SettingsSpotKind.Track: dragged = (SettingId)Hover.Row; break;
                case SettingsSpotKind.Less: Step((SettingId)Hover.Row, -1); break;
                case SettingsSpotKind.More: Step((SettingId)Hover.Row, 1); break;
                case SettingsSpotKind.Option: Settings.Set((SettingId)Hover.Row, Hover.Part); break;
                case SettingsSpotKind.Close: Close(); break;
                default: Press(Hover); break;
            }
        }

        // ---- the keys --------------------------------------------------------------------------------------------------------------------

        private void Walk(in SettingsButtons pressed)
        {
            if (pressed.NextPage || pressed.LastPage)
            {
                int count = SettingsPlaces.OnPage.Length;
                Turn((SettingPage)(((int)Page + (pressed.NextPage ? 1 : count - 1)) % count));
            }
            else if (pressed.Up || pressed.Down) Focus = Beside(Focus, 0, pressed.Down ? 1 : -1);
            else if (pressed.Left || pressed.Right)
            {
                int way = pressed.Right ? 1 : -1;
                if (IsSetting(Focus)) Step((SettingId)Focus.Row, way);
                else Focus = Beside(Focus, way, 0);
            }
            else if (pressed.Enter) Press(Focus);
            else if (pressed.Clear && Focus.Kind == SettingsSpotKind.Key) Settings.Keys.Clear((GameAction)Focus.Row, Focus.Part);
        }

        private void Press(SettingsSpot spot)
        {
            switch (spot.Kind)
            {
                case SettingsSpotKind.Preset: Settings.Keys.Reset((KeyPreset)spot.Row); break;
                case SettingsSpotKind.Key: Catching = ((GameAction)spot.Row, spot.Part); break;
                case SettingsSpotKind.Done: Close(); break;
                case SettingsSpotKind.Reset:
                    if (isResetArmed) Settings.Reset(Page);
                    isResetArmed = !isResetArmed;
                    break;
                default:
                    // A switch turns, a choice goes on to the next one and from the last to the first. A slider needs the arrows.
                    var info = SettingInfo.Of((SettingId)spot.Row);
                    if (IsSetting(spot) && info.Kind != SettingKind.Slider) Settings.Set(info.Id, (Settings[info.Id] + 1) % info.Options.Count);
                    break;
            }
        }

        private void Step(SettingId setting, int way) => Settings.Set(setting, Settings[setting] + way * SettingInfo.Of(setting).Step);

        private void Turn(SettingPage page)
        {
            Page = page;
            Focus = First(page);
            isResetArmed = false;
        }

        private static bool IsSetting(SettingsSpot spot) => spot.Kind >= SettingsSpotKind.Option && spot.Kind <= SettingsSpotKind.More;

        private static SettingsSpot First(SettingPage page) =>
            page == SettingPage.Keys ? new SettingsSpot(SettingsSpotKind.Preset) : new SettingsSpot(SettingsSpotKind.Option, (int)SettingsPlaces.OnPage[(int)page][0]);

        /// <summary>Where an arrow key leads. Up and down go around, from the bottom to the top.</summary>
        private SettingsSpot Beside(SettingsSpot from, int x, int y)
        {
            var reset = new SettingsSpot(SettingsSpotKind.Reset);
            var done = new SettingsSpot(SettingsSpotKind.Done);
            if (from.Kind == SettingsSpotKind.Reset || from.Kind == SettingsSpotKind.Done)
            {
                if (x != 0) return x < 0 ? reset : done;
                return y > 0 ? First(Page) : LastRow(from.Kind == SettingsSpotKind.Done);
            }
            if (Page != SettingPage.Keys)
            {
                var rows = SettingsPlaces.OnPage[(int)Page];
                for (int i = 0; i < rows.Count; i++)
                    if ((int)rows[i] == from.Row) return i + y < 0 || i + y >= rows.Count ? done : new SettingsSpot(SettingsSpotKind.Option, (int)rows[i + y]);
                return First(Page);
            }
            if (from.Kind == SettingsSpotKind.Preset)
            {
                if (x != 0) return new SettingsSpot(SettingsSpotKind.Preset, Math.Min((int)KeyPreset.Own - 1, Math.Max(0, from.Row + x)));
                return y < 0 ? done : new SettingsSpot(SettingsSpotKind.Key, (int)(from.Row < 2 ? GameAction.Move : GameAction.Centre));
            }

            var action = (GameAction)from.Row;
            bool isRight = SettingsPlaces.IsRight(ActionInfo.Of(action).Group);
            if (y != 0)
            {
                int next = from.Row + y;
                if (next >= 0 && next < ActionInfo.All.Count && SettingsPlaces.IsRight(ActionInfo.All[next].Group) == isRight) return new SettingsSpot(SettingsSpotKind.Key, next, from.Part);
                return y > 0 ? (isRight ? done : reset) : new SettingsSpot(SettingsSpotKind.Preset, isRight ? 2 : 0);
            }
            int part = from.Part + x;
            if (part >= 0 && part < KeySet.Places) return new SettingsSpot(SettingsSpotKind.Key, from.Row, part);
            return isRight == x > 0 ? from : new SettingsSpot(SettingsSpotKind.Key, (int)Across(action, !isRight), x > 0 ? 0 : KeySet.Places - 1);
        }

        /// <summary>The action of the other column that is nearest in height.</summary>
        private static GameAction Across(GameAction from, bool toRight)
        {
            float height = SettingsPlaces.ActionName(from).y, least = float.MaxValue;
            GameAction found = from;
            foreach (ActionInfo one in ActionInfo.All)
            {
                float apart = Mathf.Abs(SettingsPlaces.ActionName(one.Action).y - height);
                if (SettingsPlaces.IsRight(one.Group) != toRight || apart >= least) continue;
                (found, least) = (one.Action, apart);
            }
            return found;
        }

        private SettingsSpot LastRow(bool isRight)
        {
            if (Page == SettingPage.Keys)
            {
                int last = ActionInfo.All.Count - 1;
                while (SettingsPlaces.IsRight(ActionInfo.All[last].Group) != isRight) last--;
                return new SettingsSpot(SettingsSpotKind.Key, last);
            }
            var rows = SettingsPlaces.OnPage[(int)Page];
            return new SettingsSpot(SettingsSpotKind.Option, (int)rows[rows.Count - 1]);
        }

        // ---- a new key -------------------------------------------------------------------------------------------------------------------

        private void Catch(in SettingsButtons pressed)
        {
            // A click elsewhere takes the wish back.
            if (pressed.Escape || pressed.Click)
            {
                Catching = null;
                return;
            }
            if (pressed.Caught == GameKey.None) return;
            var (action, place) = Catching.Value;
            switch (Settings.Keys.Set(action, place, pressed.Caught, out GameAction owner))
            {
                case KeyResult.Clash:
                    Question = (pressed.Caught, owner);
                    Focus = new SettingsSpot(SettingsSpotKind.Swap);
                    break;
                case KeyResult.Refused: Message = KeyNames.WhyNot(pressed.Caught); break; // and it goes on waiting
                default: Catching = null; break;
            }
        }

        private void Answer(in SettingsButtons pressed)
        {
            bool isYes = pressed.Click ? Hover.Kind == SettingsSpotKind.Swap : pressed.Enter && Focus.Kind == SettingsSpotKind.Swap;
            bool isNo = pressed.Escape || (pressed.Click ? Hover.Kind == SettingsSpotKind.Leave : pressed.Enter && Focus.Kind == SettingsSpotKind.Leave);
            if (pressed.Left || pressed.Right) Focus = new SettingsSpot(pressed.Left ? SettingsSpotKind.Swap : SettingsSpotKind.Leave);
            if (!isYes && !isNo) return;
            var (action, place) = Catching.Value;
            if (isYes) Settings.Keys.Set(action, place, Question.Value.Key, out _, ClashAnswer.Swap);
            Question = null;
            Catching = null;
            Focus = new SettingsSpot(SettingsSpotKind.Key, (int)action, place);
        }

        private static bool IsAnything(in SettingsButtons p) =>
            p.Click || p.Enter || p.Escape || p.Up || p.Down || p.Left || p.Right || p.NextPage || p.LastPage || p.Clear || p.Caught != GameKey.None;
    }
}
