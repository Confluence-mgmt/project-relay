using Relay.Client;
using Relay.Protocol;
using Relay.Sim;
using UnityEngine;

namespace Relay.Game
{
    /// <summary>The two windows with the table of all six: the one for Tab and the one at the end of the match.</summary>
    public sealed class MatchScreens
    {
        private const float ButtonWidth = 280f, ButtonHeight = 60f, TitleHeight = 250f;

        private readonly ScoreTable table = new ScoreTable();
        private FinishMessage written;
        private Team writtenFor;
        private string title, ending;

        /// <summary>While Tab is held, and while everybody waits for the start.</summary>
        public void DrawTable(HudPen pen, Camera view, DuelSession session, MatchPanel panel, IHeroMarks marks = null)
        {
            if (!pen.Prepare(view)) return;
            Rect area = HudPen.Area(view);
            float wide = ScoreTable.Width(false) + 2f * Look.Wide, before = pen.Fit(wide, area), unit = pen.Scale;
            var window = new Rect(area.center.x - wide * unit / 2f, area.y + 150f * unit, wide * unit, (ScoreTable.Height + 2f * Look.Room) * unit);
            pen.DrawPlate(window, Look.Ink);
            table.Draw(pen, area, window.y + Look.Room * unit, session.Who, panel, session.Client.HeroId, false, marks);
            pen.Resize(before);
        }

        /// <summary>Who won, how, after how long, what everybody did, and one button.</summary>
        /// <param name="hasAgain">False when other screens ask whether he plays again. The place for it stays free.</param>
        public void DrawEnd(HudPen pen, Camera view, DuelSession session, MatchPanel panel, FinishMessage result, Vector2 mouse, IHeroMarks marks = null, bool hasAgain = true)
        {
            if (!pen.Prepare(view)) return;
            Rect area = HudPen.Area(view);
            Team own = DuelInput.TeamOf(session.Client);
            if (result != written || own != writtenFor)
            {
                (written, writtenFor) = (result, own);
                title = DuelText.Title(result, own);
                ending = DuelText.Ending(result);
            }
            bool hasTable = panel.IsMatch && session.Who.IsKnown;
            float before = pen.Fit(FitWidth, area), unit = pen.Scale, top = Top(area, unit, hasTable);
            Team? winner = result.Outcome == MatchOutcome.BlueWins ? Team.Blue : result.Outcome == MatchOutcome.RedWins ? Team.Red : (Team?)null;

            pen.DrawVeil(area);
            var line = new Rect(area.x, top, area.width, 30f * unit);
            if (winner is Team first) pen.Put(line, DuelText.Winner(result), Look.Number, Look.Of(first));
            pen.Put(new Rect(area.x, top + 26f * unit, area.width, 130f * unit), title, Look.Title, winner == own ? Look.Brass : Look.Ash);
            pen.Put(new Rect(area.x, top + 162f * unit, area.width, 30f * unit), ending, Look.Body, Look.Parchment);
            if (hasTable) table.Draw(pen, area, top + TitleHeight * unit, session.Who, panel, session.Client.HeroId, true, marks);

            if (hasAgain)
            {
                Rect button = ButtonPlace(area, unit, hasTable);
                pen.DrawButton(button, "Play again", button.Contains(new Vector2(mouse.x, Screen.height - mouse.y)));
                pen.Put(new Rect(button.x, button.yMax + Look.Gap * unit, button.width, 24f * unit), "or press Enter", Look.Small, Look.Quiet);
            }
            pen.Resize(before);
        }

        /// <summary>Whether this point of the window, counted from the bottom, is on the button.</summary>
        public static bool IsOnButton(Camera view, bool hasTable, Vector2 mouse)
        {
            Rect area = HudPen.Area(view);
            return ButtonPlace(area, Mathf.Min(HudPen.ScaleOf(view), area.width / FitWidth), hasTable).Contains(new Vector2(mouse.x, Screen.height - mouse.y));
        }

        private static float FitWidth => ScoreTable.Width(true) + 2f * Look.Wide;

        private static float Tall(bool hasTable) => TitleHeight + (hasTable ? ScoreTable.Height + Look.Wide : 0f) + ButtonHeight + 32f;

        private static float Top(Rect area, float unit, bool hasTable) => area.center.y - Tall(hasTable) * unit / 2f;

        private static Rect ButtonPlace(Rect area, float unit, bool hasTable) =>
            new Rect(area.center.x - ButtonWidth * unit / 2f, Top(area, unit, hasTable) + (Tall(hasTable) - ButtonHeight - 32f) * unit, ButtonWidth * unit, ButtonHeight * unit);
    }
}
