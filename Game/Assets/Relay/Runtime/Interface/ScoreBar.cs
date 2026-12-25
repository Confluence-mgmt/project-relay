using Relay.Protocol;
using Relay.Sim;
using UnityEngine;

namespace Relay.Game
{
    /// <summary>
    /// The top of the picture, blue to the left and red to the right of the clock: takedowns, gates and all six heroes. Whoever is dead is dark, with the
    /// seconds until he is back. A duel has only the clock.
    /// </summary>
    public sealed class ScoreBar
    {
        private const int Each = WorldState.SeatCount / 2;
        private const float Tall = 52f, Clock = 116f, Score = 52f, Gate = 74f, Face = 44f, Mark = 22f, Up = 8f; // the sign hangs over the lower edge, and the letter makes room for it
        private const float Side = Score + Gate + Each * (Face + 4f) + 4f;

        /// <summary>From the upper edge, for 1080 lines.</summary>
        public const float Height = 6f + Tall;

        /// <summary>The same with the row of the overtime.</summary>
        public const float OvertimeHeight = Height + RowGap + Row;

        /// <summary>From the middle to either side, in a whole match.</summary>
        public const float Half = Clock / 2f + Side;

        private const float RowGap = 10f, Row = 32f;

        private readonly KeptText clock = new KeptText(), ring = new KeptText();
        private readonly KeptText[] scores = KeptText.Many(2), gates = KeptText.Many(2), returns = KeptText.Many(WorldState.SeatCount);

        /// <param name="tick">The newest that the server has told.</param>
        public void Draw(HudPen pen, Rect area, int tick, MatchPanel panel, WhoIsWho who, int ownHeroId, IHeroMarks marks = null)
        {
            float unit = pen.Scale, half = Clock / 2f + (panel.IsMatch ? Side : 0f);
            var whole = new Rect(area.center.x - half * unit, area.y + 6f * unit, 2f * half * unit, Tall * unit);
            pen.DrawPlate(whole, Look.Ink);
            pen.Put(whole, clock.Of(tick / Simulation.TicksPerSecond, s => MatchText.Clock(s * Simulation.TicksPerSecond)), Look.Clock, Look.Parchment);
            if (!panel.IsMatch) return;
            for (int team = 0; team < 2; team++) DrawSide(pen, whole, (Team)team, panel, who, ownHeroId, marks);
            DrawOvertime(pen, whole, panel);
        }

        private void DrawSide(HudPen pen, Rect whole, Team team, MatchPanel panel, WhoIsWho who, int ownHeroId, IHeroMarks marks)
        {
            // Counted outward from the clock.
            Rect At(float from, float width, float y, float height) => pen.Place(whole, team == Team.Blue ? Side - from - width : Side + Clock + from, y, width, height);

            int first = team == Team.Blue ? 0 : Each;
            int? sum = 0;
            for (int seat = first; seat < first + Each; seat++) sum += panel.Scores.Of(seat).Takedowns;
            pen.Put(At(0f, Score, 0f, Tall), scores[(int)team].Of(sum ?? -1, n => n < 0 ? "–" : $"{n}"), Look.Clock, Look.Of(team));
            pen.Put(At(Score, Gate, 0f, Tall), gates[(int)team].Of(panel.GatesOf(team), n => n == 1 ? "1 gate" : $"{n} gates"), Look.Body, Look.Quiet);
            for (int i = 0; i < Each; i++)
            {
                int seat = first + i, id = seat + EntityIds.FirstHero, back = panel.BackIn(id);
                Rect face = At(Score + Gate + i * (Face + 4f), Face, 4f, Face);
                pen.DrawPlate(face, back > 0 ? Look.Hollow : Color.Lerp(Look.Hollow, Look.Of(team), 0.35f));
                if (id == ownHeroId) pen.Round(face, Look.Brass, Look.Corner, Look.Line);
                Rect inside = marks == null ? face : pen.Place(face, 0f, 0f, Face, Face - Up);
                if (back > 0) pen.Put(inside, returns[seat].Of(back, n => $"{n}"), Look.Number, Look.Ash);
                else if (who.IsKnown) pen.Put(inside, HeroKit.LetterOf(who.HeroOf(seat)), Look.Name, Look.Parchment);
                marks?.DrawMark(pen, pen.Place(face, (Face - Mark) / 2f, Face - Mark / 2f, Mark, Mark), seat, false);
            }
        }

        private void DrawOvertime(HudPen pen, Rect whole, MatchPanel panel)
        {
            if (panel.Phase.Status != MatchStatus.Overtime) return;
            int held = panel.Phase.RingHolder.HasValue ? 100 * panel.Phase.RingTicks / RingProgress.CaptureTicks : 0;
            var line = new Rect(whole.x, whole.yMax + RowGap * pen.Scale, whole.width, Row * pen.Scale);
            pen.DrawPlate(line, Look.Ink);
            if (panel.Phase.RingHolder is Team holder) pen.Fill(new Rect(line.x, line.yMax - 4f * pen.Scale, line.width * held / 100f, 4f * pen.Scale), Look.Of(holder));
            pen.Put(line, ring.Of(((int?)panel.Phase.RingHolder ?? 2) * 1_000L + held, n => RingLine(n)), Look.Body, panel.Phase.RingHolder is Team team ? Look.Of(team) : Look.Brass);
        }

        private static string RingLine(long both) => both / 1_000 == 2 ? "OVERTIME: nobody holds the ring" : $"OVERTIME: {DuelText.NameOf((Team)(both / 1_000))} holds the ring {both % 1_000}%";
    }
}
