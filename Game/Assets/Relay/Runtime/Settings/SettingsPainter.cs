using System;
using UnityEngine;

namespace Relay.Game
{
    /// <summary>Draws the settings window in the look of all the others. It decides nothing.</summary>
    public sealed class SettingsPainter
    {
        private static readonly string[] Pages = { "Keys", "Fight", "Camera", "Screen", "Sound" };
        private static readonly string[] Presets = { "League", "Dota", "Heroes of the Storm" };
        private static readonly string[] Groups = { "Fight", "Shop", "Camera", "Match" };

        private readonly string[] keyNames = new string[Enum.GetValues(typeof(GameKey)).Length];
        private readonly KeptText[] numbers = KeptText.Many(SettingInfo.All.Count);
        private readonly KeptText without = new KeptText();
        private string question, answer; // of the last question
        private (GameKey, GameAction, GameAction, int) askedFor;

        private HudPen pen;
        private Rect window;

        /// <summary>What stands on the keys of this keyboard, which may be another one than the last time.</summary>
        public void LearnKeys()
        {
            for (int i = 0; i < keyNames.Length; i++) keyNames[i] = KeyReader.NameOn((GameKey)i);
        }

        public void Draw(HudPen with, Camera view, SettingsWindow state)
        {
            pen = with;
            Rect area = HudPen.Area(view);
            float before = pen.Scale, unit = SettingsPlaces.UnitOf(view, state.Size);
            pen.Resize(unit);
            window = SettingsPlaces.Of(area, unit);
            pen.DrawVeil(area);
            pen.DrawPlate(window, Look.Ink);
            pen.Put(At(new Rect(SettingsPlaces.Content, 20f, 500f, 48f)), "Settings", Look.Heading, Look.Parchment, TextAnchor.MiddleLeft);
            DrawFlat(SettingsPlaces.Close, "×", Look.Number, state, new SettingsSpot(SettingsSpotKind.Close));

            for (int i = 0; i < Pages.Length; i++)
            {
                Rect place = SettingsPlaces.Page(i);
                bool isThis = i == (int)state.Page;
                if (isThis || state.Hover.Is(SettingsSpotKind.Page, i)) pen.DrawPlate(At(place), isThis ? Look.Lit : Look.Plate);
                if (isThis) pen.Fill(At(new Rect(place.x, place.y, 4f, place.height)), Look.Brass);
                pen.Put(At(new Rect(place.x + 20f, place.y, place.width - 20f, place.height)), Pages[i], Look.Name, isThis ? Look.Parchment : Look.Quiet, TextAnchor.MiddleLeft);
            }

            if (state.Page == SettingPage.Keys) DrawKeys(state);
            else
            {
                var rows = SettingsPlaces.OnPage[(int)state.Page];
                for (int i = 0; i < rows.Count; i++) DrawSetting(state, rows[i]);
            }

            DrawHelp(state);
            DrawFlat(SettingsPlaces.Reset, state.IsResetArmed ? "Really? Press again" : "Reset all", Look.Body, state, new SettingsSpot(SettingsSpotKind.Reset), state.IsResetArmed ? Look.Red : Look.Parchment);
            pen.DrawButton(At(SettingsPlaces.Done), "Done", state.Hover.Kind == SettingsSpotKind.Done);
            DrawFocus(SettingsPlaces.Done, state, new SettingsSpot(SettingsSpotKind.Done));
            if (state.Question != null) DrawQuestion(state);
            pen.Resize(before);
        }

        private Rect At(Rect place) => pen.Place(window, place.x, place.y, place.width, place.height);

        // ---- parts -----------------------------------------------------------------------------------------------------------------------

        /// <summary>Something to press that is not the one thing to press.</summary>
        private void DrawFlat(Rect place, string what, Lettering how, SettingsWindow state, SettingsSpot spot, Color? ink = null, bool isChosen = false)
        {
            bool isPointedAt = state.Hover.Is(spot.Kind, spot.Row, spot.Part);
            pen.DrawPlate(At(place), isChosen || isPointedAt ? Look.Lit : Look.Plate);
            if (isChosen) pen.Round(At(place), Look.Brass, Look.Corner, Look.Line);
            pen.Put(At(place), what, how, ink ?? (isChosen || isPointedAt ? Look.Parchment : Look.Quiet));
            DrawFocus(place, state, spot);
        }

        /// <summary>The frame of the arrow keys, a little outside, so that it is never taken for what is chosen.</summary>
        private void DrawFocus(Rect place, SettingsWindow state, SettingsSpot spot)
        {
            if (state.IsByKeys && state.Focus.Is(spot.Kind, spot.Row, spot.Part)) DrawFrame(place);
        }

        private void DrawFrame(Rect place) => pen.Round(At(new Rect(place.x - 4f, place.y - 4f, place.width + 8f, place.height + 8f)), Look.Parchment, Look.Corner + 3f, Look.Line);

        // ---- pages -----------------------------------------------------------------------------------------------------------------------

        private void DrawKeys(SettingsWindow state)
        {
            KeySet keys = state.Settings.Keys;
            KeyPreset preset = keys.Preset;
            pen.Put(At(SettingsPlaces.PresetName), "Keys like", Look.Body, Look.Parchment, TextAnchor.MiddleLeft);
            for (int i = 0; i < Presets.Length; i++)
                DrawFlat(SettingsPlaces.Preset(i), Presets[i], Look.Small, state, new SettingsSpot(SettingsSpotKind.Preset, i), isChosen: i == (int)preset);
            if (preset == KeyPreset.Own) pen.Put(At(SettingsPlaces.Preset(Presets.Length)), "Your own keys", Look.Small, Look.Brass);

            for (int i = 0; i < Groups.Length; i++)
                pen.Put(At(SettingsPlaces.GroupHead((ActionGroup)i)), Groups[i], Look.Name, Look.Brass, TextAnchor.MiddleLeft);
            for (int i = 0; i < ActionInfo.All.Count; i++)
            {
                ActionInfo action = ActionInfo.All[i];
                bool hasKey = keys.HasKey(action.Action);
                pen.Put(At(SettingsPlaces.ActionName(action.Action)), action.Name, Look.Body, hasKey ? Look.Parchment : Look.Red, TextAnchor.MiddleLeft);
                for (int place = 0; place < KeySet.Places; place++)
                {
                    GameKey key = keys.Of(action.Action, place);
                    Rect box = SettingsPlaces.Key(action.Action, place);
                    var spot = new SettingsSpot(SettingsSpotKind.Key, (int)action.Action, place);
                    bool isWaiting = state.Catching is (GameAction waiting, int at) && waiting == action.Action && at == place;
                    pen.DrawPlate(At(box), isWaiting ? Look.Brass : state.Hover.Is(spot.Kind, spot.Row, spot.Part) ? Look.Lit : key == GameKey.None ? Look.Hollow : Look.Plate);
                    string name = isWaiting ? "Press a key" : keyNames[(int)key];
                    pen.Put(At(box), name, isWaiting || name.Length > 3 ? Look.Small : Look.Body, isWaiting ? Look.Hollow : key == GameKey.None ? Look.Lit : Look.Parchment);
                    DrawFocus(box, state, spot);
                }
            }
        }

        private void DrawSetting(SettingsWindow state, SettingId setting)
        {
            SettingInfo info = SettingInfo.Of(setting);
            int value = state.Settings[setting], row = (int)setting;
            pen.DrawPlate(At(SettingsPlaces.SettingRow(setting)), Look.Plate);
            pen.Put(At(SettingsPlaces.SettingName(setting)), info.Name, Look.Body, Look.Parchment, TextAnchor.MiddleLeft);
            if (info.Kind == SettingKind.Slider)
            {
                DrawStep(SettingsPlaces.Less(setting), "–", state, SettingsSpotKind.Less, row, value > info.Least);
                DrawStep(SettingsPlaces.More(setting), "+", state, SettingsSpotKind.More, row, value < info.Most);
                Rect track = SettingsPlaces.Track(setting);
                float part = (value - info.Least) / (float)(info.Most - info.Least), middle = track.y + track.height / 2f;
                bool isPointedAt = state.Hover.Is(SettingsSpotKind.Track, row);
                pen.Round(At(new Rect(track.x, middle - 4f, track.width, 8f)), Look.Hollow, Look.Corner);
                if (part > 0f) pen.Round(At(new Rect(track.x, middle - 4f, track.width * part, 8f)), Look.Brass, Look.Corner);
                pen.Round(At(new Rect(track.x + track.width * part - 9f, middle - 14f, 18f, 28f)), isPointedAt ? Look.Parchment : Look.Brass, Look.Corner);
                pen.Put(At(SettingsPlaces.Number(setting)), numbers[row].Of(value, info.Unit, (n, unit) => $"{n} {unit}"), Look.Number, Look.Parchment, TextAnchor.MiddleRight);
            }
            else
            {
                for (int i = 0; i < info.Options.Count; i++)
                {
                    Rect box = SettingsPlaces.Option(setting, i);
                    var spot = new SettingsSpot(SettingsSpotKind.Option, row, i);
                    bool isChosen = i == value, isHovered = state.Hover.Is(spot.Kind, spot.Row, spot.Part);
                    pen.DrawPlate(At(box), isChosen ? Look.Lit : isHovered ? Look.Lit : Look.Hollow);
                    if (isChosen) pen.Round(At(box), Look.Brass, Look.Corner, Look.Line);
                    pen.Put(At(box), info.Options[i], Look.Body, isChosen || isHovered ? Look.Parchment : Look.Quiet);
                    if (setting == SettingId.Colours) DrawTeams(box, TeamColours.Of((ColourSight)i));
                }
            }
            if (state.IsByKeys && state.Focus.Kind >= SettingsSpotKind.Option && state.Focus.Kind <= SettingsSpotKind.More && state.Focus.Row == row) DrawFrame(SettingsPlaces.SettingRow(setting));
        }

        private void DrawStep(Rect place, string sign, SettingsWindow state, SettingsSpotKind kind, int row, bool canGo)
        {
            pen.DrawPlate(At(place), canGo && state.Hover.Is(kind, row) ? Look.Lit : Look.Hollow);
            pen.Put(At(place), sign, Look.Number, canGo ? Look.Parchment : Look.Lit);
        }

        /// <summary>Under each choice of colours what it makes of the two teams.</summary>
        private void DrawTeams(Rect box, TeamColours colours)
        {
            float half = (box.width - 3f * Look.Gap) / 2f, y = box.yMax - 9f;
            pen.Round(At(new Rect(box.x + Look.Gap, y, half, 5f)), colours.Blue, 2f);
            pen.Round(At(new Rect(box.x + 2f * Look.Gap + half, y, half, 5f)), colours.Red, 2f);
        }

        // ---- at the bottom, and the question ---------------------------------------------------------------------------------------------

        private void DrawHelp(SettingsWindow state)
        {
            int noKey = state.Page == SettingPage.Keys ? state.Settings.Keys.WithoutKey : 0;
            string help = state.Message ?? (state.IsCatching ? "Press the new key. Escape leaves everything as it is" : HelpOf(state.IsByKeys ? state.Focus : state.Hover));
            if (help.Length == 0) help = noKey == 0 ? state.Page == SettingPage.Keys ? "Left click, Enter and Escape always choose, confirm and close" : "Point at something, and here stands what it does" : without.Of(noKey, n => n == 1 ? "One action has no key" : $"{n} actions have no key");
            pen.Put(At(SettingsPlaces.Help), help, Look.Body, state.Message != null ? Look.Brass : Look.Quiet, TextAnchor.MiddleLeft);
        }

        private static string HelpOf(SettingsSpot spot)
        {
            switch (spot.Kind)
            {
                case SettingsSpotKind.Key: return ActionInfo.All[spot.Row].Help;
                case SettingsSpotKind.Preset: return "Puts every key where you are used to it";
                case SettingsSpotKind.Reset: return "Everything on this page as in a new game";
                case SettingsSpotKind.Option: case SettingsSpotKind.Track: case SettingsSpotKind.Less: case SettingsSpotKind.More: return SettingInfo.All[spot.Row].Help;
                default: return "";
            }
        }

        private void DrawQuestion(SettingsWindow state)
        {
            var (action, place) = state.Catching.Value;
            var (key, owner) = state.Question.Value;
            if (askedFor != (key, owner, action, place))
            {
                askedFor = (key, owner, action, place);
                KeySet keys = state.Settings.Keys;
                GameKey here = keys.Of(action, place), left = keys.Of(owner, 0) == key ? keys.Of(owner, 1) : keys.Of(owner, 0);
                string name = ActionInfo.Of(owner).Name;
                question = $"{keyNames[(int)key]} is already on {name}";
                answer = here != GameKey.None ? $"{name} would get {keyNames[(int)here]} for it" : left != GameKey.None ? $"{name} would keep {keyNames[(int)left]}" : $"{name} would have no key any more";
            }
            pen.Fill(At(new Rect(0f, 0f, SettingsPlaces.Width, SettingsPlaces.Height)), Look.Veil);
            pen.DrawPlate(At(SettingsPlaces.Question), Look.Lit);
            pen.Round(At(SettingsPlaces.Question), Look.Brass, Look.Corner, Look.Line);
            pen.Put(At(SettingsPlaces.QuestionTitle), question, Look.Name, Look.Parchment);
            pen.Put(At(SettingsPlaces.QuestionText), answer, Look.Body, Look.Parchment);
            pen.DrawButton(At(SettingsPlaces.Swap), "Change it", state.Hover.Kind == SettingsSpotKind.Swap);
            DrawFocus(SettingsPlaces.Swap, state, new SettingsSpot(SettingsSpotKind.Swap));
            DrawFlat(SettingsPlaces.Leave, "Leave it", Look.Name, state, new SettingsSpot(SettingsSpotKind.Leave));
        }
    }
}
