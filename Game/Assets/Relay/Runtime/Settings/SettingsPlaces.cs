using System;
using System.Collections.Generic;
using UnityEngine;

namespace Relay.Game
{
    public enum SettingsSpotKind
    {
        None, Close, Page, Preset, Key, Option, Track, Less, More, Reset, Done, Swap, Leave,
    }

    /// <summary>Something in the window that can be clicked.</summary>
    public readonly struct SettingsSpot
    {
        public SettingsSpot(SettingsSpotKind kind, int row = 0, int part = 0) => (Kind, Row, Part) = (kind, row, part);

        public SettingsSpotKind Kind { get; }

        /// <summary>A page, an action or a setting, by its number.</summary>
        public int Row { get; }

        /// <summary>Which of its keys or options.</summary>
        public int Part { get; }

        public bool Is(SettingsSpotKind kind, int row = 0, int part = 0) => Kind == kind && Row == row && Part == part;
    }

    /// <summary>Where everything in the settings window is, for 1080 lines, from its upper left corner. Drawing and clicking both ask here.</summary>
    public static class SettingsPlaces
    {
        public const float Width = 1180f, Height = 872f, Margin = 24f;
        public const float Head = 88f, Foot = 76f, Side = 212f;

        private const float KeyRow = 40f, KeyHead = 34f, KeyName = 184f, KeyBox = 116f, KeysLike = 104f, PresetTop = Head + 8f, KeysTop = PresetTop + 72f, Right = 40f;
        private const float Row = 76f, Name = 280f;

        public const float Content = Side + Look.Room, ContentWidth = Width - Content - Look.Wide;
        private const float KeyColumn = KeyName + 2f * (KeyBox + Look.Gap);

        // Letters never get smaller than 10 pixels (HudPen), but their places would. From here on the smallest ones in here, Look.Small, are that large.
        private const float LeastUnit = 10f / 15f;

        /// <summary>
        /// How large it is drawn. Never larger than the window of the game, whatever size the player wants, and as long as there is room never so small that
        /// the letters are too large for their places.
        /// </summary>
        /// <param name="percent">Of <see cref="SettingId.InterfaceSize"/>.</param>
        public static float UnitOf(Camera view, int percent)
        {
            Rect area = HudPen.Area(view);
            return Mathf.Min(Mathf.Max(LeastUnit, HudPen.UsualScaleOf(view) * percent / 100f), Mathf.Min(area.width / (Width + 2f * Margin), area.height / (Height + 2f * Margin)));
        }

        public static Rect Of(Rect area, float unit) =>
            new Rect(Mathf.RoundToInt(area.center.x - Width * unit / 2f), Mathf.RoundToInt(area.center.y - Height * unit / 2f), Width * unit, Height * unit);

        public static Rect Close => new Rect(Width - 24f - 44f, 22f, 44f, 44f);
        public static Rect Page(int page) => new Rect(Look.Gap, Head + page * 60f, Side - 2f * Look.Gap, 52f);
        public static Rect Reset => new Rect(Content, Height - Foot + 12f, 260f, 44f);
        public static Rect Done => new Rect(Width - Look.Wide - 180f, Height - Foot + 12f, 180f, 44f);
        public static Rect Help => new Rect(Content, Height - Foot - 44f, ContentWidth, 32f);

        // ---- the page of the keys --------------------------------------------------------------------------------------------------------

        public static Rect Preset(int preset) => new Rect(Content + KeysLike + preset * 204f, PresetTop, 200f, 44f);
        public static Rect PresetName => new Rect(Content, PresetTop, KeysLike, 44f);

        public static Rect GroupHead(ActionGroup group) => new Rect(ColumnOf(group), TopOf(group), KeyColumn, KeyHead);

        public static Rect ActionName(GameAction action) => new Rect(ColumnOf(ActionInfo.Of(action).Group), RowOf(action), KeyName - Look.Gap, KeyRow - 6f);

        public static Rect Key(GameAction action, int place)
        {
            Rect name = ActionName(action);
            return new Rect(name.x + KeyName + place * (KeyBox + Look.Gap), name.y, KeyBox, name.height);
        }

        /// <summary>The fight and the shop on the left, the camera and the match on the right.</summary>
        public static bool IsRight(ActionGroup group) => group >= ActionGroup.Camera;

        private static float ColumnOf(ActionGroup group) => IsRight(group) ? Content + KeyColumn + Right : Content;
        private static float TopOf(ActionGroup group) => group == ActionGroup.Shop ? Below(ActionGroup.Fight) : group == ActionGroup.Match ? Below(ActionGroup.Camera) : KeysTop;

        // The second title of a column comes right after its first group. On one line for both, the right column would not fit.
        private static float Below(ActionGroup first) => KeysTop + KeyHead + CountOf(first) * KeyRow + 12f;

        private static float RowOf(GameAction action)
        {
            ActionGroup group = ActionInfo.Of(action).Group;
            int row = 0;
            for (int i = 0; i < (int)action; i++) if (ActionInfo.All[i].Group == group) row++;
            return TopOf(group) + KeyHead + row * KeyRow;
        }

        private static int CountOf(ActionGroup group)
        {
            int count = 0;
            for (int i = 0; i < ActionInfo.All.Count; i++) if (ActionInfo.All[i].Group == group) count++; // foreach would make something new each time
            return count;
        }

        // ---- the other pages -------------------------------------------------------------------------------------------------------------

        /// <summary>The settings of a page, in order.</summary>
        public static readonly IReadOnlyList<SettingId>[] OnPage = Sorted();

        public static Rect SettingRow(SettingId setting) => new Rect(Content, Head + 8f + RowOf(setting) * Row, ContentWidth, Row - Look.Gap);
        public static Rect SettingName(SettingId setting) => Inside(setting, Look.Room, Name - 2f * Look.Room, 44f);

        /// <summary>One of the options of a choice or a switch.</summary>
        public static Rect Option(SettingId setting, int option)
        {
            int count = SettingInfo.Of(setting).Options.Count;
            float space = ContentWidth - Name - Look.Room, wide = count <= 2 ? 176f : (space - (count - 1) * Look.Gap) / count;
            return Inside(setting, Name + option * (wide + Look.Gap), wide, 44f);
        }

        public static Rect Less(SettingId setting) => Inside(setting, Name, 44f, 44f);
        public static Rect More(SettingId setting) => Inside(setting, Name + 44f + Look.Room + TrackWidth + Look.Room, 44f, 44f);
        public static Rect Number(SettingId setting) => Inside(setting, ContentWidth - 116f, 100f, 44f);

        private const float TrackWidth = 320f;

        /// <summary>The line of a slider. The place to click is higher than the line.</summary>
        public static Rect Track(SettingId setting) => Inside(setting, Name + 44f + Look.Room, TrackWidth, 44f);

        /// <summary>The value at this place of the line.</summary>
        public static int ValueAt(SettingId setting, float x)
        {
            SettingInfo info = SettingInfo.Of(setting);
            Rect track = Track(setting);
            return info.Allowed(Mathf.RoundToInt(info.Least + (info.Most - info.Least) * Mathf.Clamp01((x - track.x) / track.width)));
        }

        private static int RowOf(SettingId setting)
        {
            var all = OnPage[(int)SettingInfo.Of(setting).Page];
            for (int i = 0; i < all.Count; i++) if (all[i] == setting) return i;
            return -1;
        }

        private static Rect Inside(SettingId setting, float x, float width, float height)
        {
            Rect row = SettingRow(setting);
            return new Rect(row.x + x, row.y + (row.height - height) / 2f, width, height);
        }

        private static IReadOnlyList<SettingId>[] Sorted()
        {
            var pages = new List<SettingId>[Enum.GetValues(typeof(SettingPage)).Length];
            for (int i = 0; i < pages.Length; i++) pages[i] = new List<SettingId>();
            foreach (SettingInfo info in SettingInfo.All) pages[(int)info.Page].Add(info.Id);
            return pages;
        }

        // ---- the question ----------------------------------------------------------------------------------------------------------------

        public static Rect Question => new Rect(Content + 110f, 300f, 640f, 220f);
        public static Rect QuestionTitle => new Rect(Question.x, Question.y + 20f, Question.width, 44f);
        public static Rect QuestionText => new Rect(Question.x, Question.y + 72f, Question.width, 44f);
        public static Rect Swap => new Rect(Question.x + 24f, Question.yMax - 68f, 288f, 48f);
        public static Rect Leave => new Rect(Question.xMax - 24f - 288f, Question.yMax - 68f, 288f, 48f);

        // ---- under the mouse -------------------------------------------------------------------------------------------------------------

        public static SettingsSpot At(Vector2 at, SettingPage page, bool isAsking)
        {
            if (isAsking) return Swap.Contains(at) ? new SettingsSpot(SettingsSpotKind.Swap) : Leave.Contains(at) ? new SettingsSpot(SettingsSpotKind.Leave) : default;
            if (Close.Contains(at)) return new SettingsSpot(SettingsSpotKind.Close);
            if (Reset.Contains(at)) return new SettingsSpot(SettingsSpotKind.Reset);
            if (Done.Contains(at)) return new SettingsSpot(SettingsSpotKind.Done);
            for (int i = 0; i < OnPage.Length; i++) if (Page(i).Contains(at)) return new SettingsSpot(SettingsSpotKind.Page, i);
            if (page == SettingPage.Keys)
            {
                for (int i = 0; i < (int)KeyPreset.Own; i++) if (Preset(i).Contains(at)) return new SettingsSpot(SettingsSpotKind.Preset, i);
                for (int i = 0; i < ActionInfo.All.Count; i++)
                    for (int place = 0; place < KeySet.Places; place++)
                        if (Key((GameAction)i, place).Contains(at)) return new SettingsSpot(SettingsSpotKind.Key, i, place);
                return default;
            }
            for (int row = 0; row < OnPage[(int)page].Count; row++)
            {
                SettingId setting = OnPage[(int)page][row];
                SettingInfo info = SettingInfo.Of(setting);
                if (info.Kind != SettingKind.Slider)
                {
                    for (int i = 0; i < info.Options.Count; i++) if (Option(setting, i).Contains(at)) return new SettingsSpot(SettingsSpotKind.Option, (int)setting, i);
                }
                else if (Track(setting).Contains(at)) return new SettingsSpot(SettingsSpotKind.Track, (int)setting);
                else if (Less(setting).Contains(at)) return new SettingsSpot(SettingsSpotKind.Less, (int)setting);
                else if (More(setting).Contains(at)) return new SettingsSpot(SettingsSpotKind.More, (int)setting);
            }
            return default;
        }
    }
}
