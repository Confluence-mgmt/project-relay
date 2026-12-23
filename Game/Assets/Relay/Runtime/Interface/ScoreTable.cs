using Relay.Protocol;
using Relay.Sim;
using UnityEngine;

namespace Relay.Game
{
    /// <summary>
    /// The six heroes face to face: blue on the left, red on the right, and between them the lane where the two meet. The same table is there
    /// while Tab is held and at the end, where it has two more columns.
    /// </summary>
    public sealed class ScoreTable
    {
        private const int Each = WorldState.SeatCount / 2, Items = 6;
        private const float Row = 88f, Portrait = 64f, NameWidth = 176f, Slot = 30f, Score = 132f, Count = 78f, Spine = 104f, Head = 92f;
        private static readonly string[] Lanes = { "Upper", "Jungle", "Lower" };

        private readonly KeptText[] scores = KeptText.Many(WorldState.SeatCount), hits = KeptText.Many(WorldState.SeatCount), damage = KeptText.Many(WorldState.SeatCount),
            gold = KeptText.Many(WorldState.SeatCount), ranks = KeptText.Many(WorldState.SeatCount), returns = KeptText.Many(WorldState.SeatCount), totals = KeptText.Many(2);

        private readonly string[] players = new string[WorldState.SeatCount], names = new string[WorldState.SeatCount]; // shortened, and what from
        private float namesFor;

        /// <summary>For 1080 lines.</summary>
        public static float Width(bool isOver) => 2f * Side(isOver) + Spine;

        public const float Height = Head + Each * (Row + Look.Gap);

        private static float Side(bool isOver) => Look.Gap + Portrait + Look.Room + NameWidth + Items / 2 * (Slot + 4f) + Look.Room + Score + Count * (isOver ? 3 : 1) + Look.Gap;

        /// <param name="top">Where it begins. It stands in the middle of the width.</param>
        public void Draw(HudPen pen, Rect area, float top, WhoIsWho who, MatchPanel panel, int ownHeroId, bool isOver)
        {
            float unit = pen.Scale;
            if (unit != namesFor) System.Array.Clear(names, 0, names.Length);
            namesFor = unit;
            var whole = new Rect(area.center.x - Width(isOver) * unit / 2f, top, Width(isOver) * unit, Height * unit);
            DrawHead(pen, whole, Team.Blue, panel, isOver);
            DrawHead(pen, whole, Team.Red, panel, isOver);
            for (int lane = 0; lane < Each; lane++)
            {
                float y = Head + lane * (Row + Look.Gap);
                pen.Put(pen.Place(whole, Side(isOver), y, Spine, Row), Lanes[lane], Look.Small, Look.Quiet);
                DrawHero(pen, whole, lane, y, who, panel, ownHeroId, isOver);
                DrawHero(pen, whole, lane + Each, y, who, panel, ownHeroId, isOver);
            }
        }

        // Red is blue in a mirror. Every place is counted from the outer edge of its side.
        private static Rect At(HudPen pen, Rect whole, Team team, float x, float y, float width, float height, bool isOver) =>
            pen.Place(whole, team == Team.Blue ? x : Width(isOver) - x - width, y, width, height);

        private void DrawHead(HudPen pen, Rect whole, Team team, MatchPanel panel, bool isOver)
        {
            const float y = 62f, height = 22f;
            float x = Look.Gap + Portrait + Look.Room + NameWidth + Items / 2 * (Slot + 4f) + Look.Room;
            pen.Put(At(pen, whole, team, Look.Gap, 6f, 300f, 48f, isOver), team == Team.Blue ? "Blue" : "Red", Look.Heading, Look.Of(team), team == Team.Blue ? TextAnchor.MiddleLeft : TextAnchor.MiddleRight);

            int? sum = 0;
            int first = team == Team.Blue ? 0 : Each;
            for (int seat = first; seat < first + Each; seat++) sum += panel.Scores.Of(seat).Takedowns;
            pen.Put(At(pen, whole, team, Side(isOver) - 110f, 6f, 100f, 48f, isOver), Number(totals[(int)team], sum), Look.Heading, Look.Of(team), team == Team.Blue ? TextAnchor.MiddleRight : TextAnchor.MiddleLeft);

            pen.Put(At(pen, whole, team, x, y, Score, height, isOver), "K / D / A", Look.Small, Look.Quiet);
            pen.Put(At(pen, whole, team, x + Score, y, Count, height, isOver), "Last hits", Look.Small, Look.Quiet);
            if (!isOver) return;
            pen.Put(At(pen, whole, team, x + Score + Count, y, Count, height, isOver), "Damage", Look.Small, Look.Quiet);
            pen.Put(At(pen, whole, team, x + Score + 2f * Count, y, Count, height, isOver), "Gold", Look.Small, Look.Quiet);
        }

        private void DrawHero(HudPen pen, Rect whole, int seat, float y, WhoIsWho who, MatchPanel panel, int ownHeroId, bool isOver)
        {
            Team team = LineUp.TeamOf(seat);
            int id = seat + EntityIds.FirstHero;
            bool isOwn = id == ownHeroId;
            ScoreLine line = panel.Scores.Of(seat);
            int back = isOver ? 0 : BackIn(panel, id);
            Color ink = back > 0 ? Look.Quiet : Look.Parchment;

            pen.DrawPlate(At(pen, whole, team, 0f, y, Side(isOver), Row, isOver), isOwn ? Look.Lit : Look.Plate);
            pen.Fill(At(pen, whole, team, 0f, y, 4f, Row, isOver), isOwn ? Look.Brass : Look.Of(team));

            // Until there are portraits, the first letter. Over a dead one stands when he is back.
            float x = Look.Gap + 4f, inside = (Row - Portrait) / 2f;
            Rect face = At(pen, whole, team, x, y + inside, Portrait, Portrait, isOver);
            pen.DrawPlate(face, back > 0 ? Look.Hollow : Color.Lerp(Look.Hollow, Look.Of(team), 0.35f));
            pen.Put(face, back > 0 ? returns[seat].Of(back, n => $"{n}") : Letter(who.HeroOf(seat)), Look.Heading, back > 0 ? Look.Ash : Look.Parchment);
            if (line.Rank is int rank)
            {
                Rect badge = At(pen, whole, team, x + Portrait - 20f, y + inside + Portrait - 20f, 24f, 24f, isOver);
                pen.DrawPlate(badge, Look.Hollow);
                pen.Put(badge, ranks[seat].Of(rank, n => $"{n}"), Look.Small, Look.Brass);
            }

            x += Portrait + Look.Room;
            TextAnchor side = team == Team.Blue ? TextAnchor.MiddleLeft : TextAnchor.MiddleRight;
            pen.Put(At(pen, whole, team, x, y + 14f, NameWidth, 32f, isOver), who.HeroOf(seat), Look.Name, ink, side);
            pen.Put(At(pen, whole, team, x, y + 46f, NameWidth, 24f, isOver), isOwn ? "You" : PlayerOf(pen, who, seat), Look.Body, isOwn ? Look.Brass : Look.Quiet, side);

            x += NameWidth;
            for (int i = 0; i < Items; i++)
                pen.DrawHollow(At(pen, whole, team, x + i % 3 * (Slot + 4f), y + (Row - 2f * Slot - 4f) / 2f + i / 3 * (Slot + 4f), Slot, Slot, isOver));

            x += Items / 2 * (Slot + 4f) + Look.Room;
            pen.Put(At(pen, whole, team, x, y, Score, Row, isOver), Score3(scores[seat], line), Look.Number, ink);
            x += Score;
            pen.Put(At(pen, whole, team, x, y, Count, Row, isOver), Number(hits[seat], line.LastHits), Look.Number, ink);
            if (!isOver) return;
            pen.Put(At(pen, whole, team, x + Count, y, Count, Row, isOver), Number(damage[seat], line.Damage), Look.Number, ink);
            pen.Put(At(pen, whole, team, x + 2f * Count, y, Count, Row, isOver), Number(gold[seat], line.Gold), Look.Number, Look.Brass);
        }

        // A name of 16 wide letters is longer than its place, and the items begin right behind it.
        private string PlayerOf(HudPen pen, WhoIsWho who, int seat)
        {
            string name = who.PlayerOf(seat);
            if (ReferenceEquals(name, names[seat])) return players[seat];
            names[seat] = name;
            return players[seat] = pen.Shorten(name, Look.Body, NameWidth - Look.Gap);
        }

        private const int Unknown = 1_023; // more than anybody can do in a match

        private static string Score3(KeptText kept, in ScoreLine line) =>
            kept.Of(((long)(line.Takedowns ?? Unknown) << 20) + ((line.Deaths ?? Unknown) << 10) + (line.Assists ?? Unknown), n => $"{Part(n >> 20)} / {Part(n >> 10 & Unknown)} / {Part(n & Unknown)}");

        private static string Part(long n) => n == Unknown ? "–" : $"{n}";

        private static string Number(KeptText kept, int? number) => kept.Of(number ?? -1, n => n < 0 ? "–" : n < 10_000 ? $"{n}" : $"{n / 1_000}.{n % 1_000 / 100}k");

        private static string Letter(string hero) => hero switch { "Jinwoo" => "J", "Braum" => "B", "Kite" => "K", _ => "?" };

        private static int BackIn(MatchPanel panel, int heroId)
        {
            for (int i = 0; i < panel.Returns.Count; i++)
                if (panel.Returns[i].HeroId == heroId) return panel.SecondsUntil(panel.Returns[i].Tick);
            return 0;
        }
    }
}
