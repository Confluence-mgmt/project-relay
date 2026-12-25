using System.Collections.Generic;
using Relay.Client.Rooms;
using UnityEngine;

namespace Relay.Game
{
    /// <summary>Draws the screens around a match in the look of all the others. It decides nothing.</summary>
    public sealed class LobbyPainter
    {
        private const float LineHigh = 26f;

        private readonly Dictionary<(string, int, float), string[]> cut = new Dictionary<(string, int, float), string[]>();
        private HudPen pen;
        private Rect area;
        private LobbyWindow state;

        public void Draw(HudPen with, Rect whole, LobbyWindow window, IMatchDoor door)
        {
            (pen, area, state) = (with, whole, window);
            float before = pen.Scale;
            pen.Resize(area.height / 1080f);
            LobbyRoom room = window.Rooms.Room;
            switch (window.Screen)
            {
                case LobbyScreen.Start:
                case LobbyScreen.Refused: DrawStart(room); break;
                case LobbyScreen.Friends: DrawFriends(); break;
                case LobbyScreen.Practice: DrawPractice(); break;
                case LobbyScreen.Preparing:
                    pen.Fill(area, Look.Ink);
                    Put(new Rect(0f, 440f, 1920f, 60f), "Getting your match ready", Look.Heading, Look.Parchment);
                    DrawSay(First());
                    break;
                case LobbyScreen.Room: DrawRoom(room); break;
                case LobbyScreen.Ready: DrawCheck(room); break;
                case LobbyScreen.Pick: DrawPick(room); break;
                case LobbyScreen.Loading: DrawLoading(room, door); break;
                case LobbyScreen.Match: DrawSay(OfMatch(door)); break;
                case LobbyScreen.Menu:
                    pen.DrawVeil(area);
                    Plate(LobbyPlaces.Menu, Look.Ink);
                    Rect menu = LobbyPlaces.Menu;
                    Put(new Rect(menu.x, menu.y + 28f, menu.width, 56f), "Menu", Look.Heading, Look.Parchment);
                    Put(new Rect(menu.x, menu.y + 376f, menu.width, LineHigh), "The match goes on while this is open.", Look.Small, Look.Quiet);
                    Put(new Rect(menu.x, menu.y + 410f, menu.width, LineHigh), "If you leave, a bot plays for you.", Look.Small, Look.Quiet);
                    Put(new Rect(menu.x, menu.y + 436f, menu.width, LineHigh), "You can come back until the match is over.", Look.Small, Look.Quiet);
                    DrawSay(OfMatch(door));
                    break;
                case LobbyScreen.Result: DrawResult(room, door); break;
            }
            for (int i = 0; i < window.Spots.Count; i++) DrawSpot(window.Spots[i], room);
            pen.Resize(before);
        }

        // ---- parts -----------------------------------------------------------------------------------------------------------------------

        private Rect At(Rect place) => pen.Place(area, place.x, place.y, place.width, place.height);
        private void Put(Rect where, string what, Lettering how, Color ink, TextAnchor side = TextAnchor.MiddleCenter) => pen.Put(At(where), what, how, ink, side);
        private void Plate(Rect where, Color ground) => pen.DrawPlate(At(where), ground);
        private void Bar(Rect where, Color ink) => pen.Fill(At(where), ink);

        /// <summary>Over as many lines as it needs.</summary>
        /// <returns>Where it ends.</returns>
        private float Lines(float x, float y, float wide, string what, Lettering how, Color ink, float high = LineHigh)
        {
            // By the size of the letters too, or a window that has become smaller would keep the old lines.
            if (!cut.TryGetValue((what, Mathf.RoundToInt(how.Size * pen.Scale), wide), out string[] lines)) cut[(what, Mathf.RoundToInt(how.Size * pen.Scale), wide)] = lines = Cut(what, how, wide);
            foreach (string line in lines)
            {
                Put(new Rect(x, y, wide, high), line, how, ink, TextAnchor.MiddleLeft);
                y += high;
            }
            return y;
        }

        private string[] Cut(string what, Lettering how, float wide)
        {
            var lines = new List<string>();
            string line = "";
            foreach (string word in what.Split(' '))
            {
                string longer = line.Length == 0 ? word : $"{line} {word}";
                if (line.Length > 0 && pen.Wide(longer, how) > wide)
                {
                    lines.Add(line);
                    longer = word;
                }
                line = longer;
            }
            lines.Add(line);
            return lines.ToArray();
        }

        private void DrawSpot(in LobbySpot spot, LobbyRoom room)
        {
            Rect at = At(spot.Place);
            if (state.IsFocus(spot)) pen.Round(At(new Rect(spot.Place.x - 5f, spot.Place.y - 5f, spot.Place.width + 10f, spot.Place.height + 10f)), Look.Parchment, Look.Corner + 4f, Look.Line);
            if (spot.Button == LobbyButton.Hero)
            {
                DrawCard(spot, room);
                return;
            }
            bool isOn = state.IsPointedAt(spot);
            if (spot.IsMain && !spot.IsOff)
            {
                pen.DrawButton(at, spot.Text, isOn);
                return;
            }
            pen.DrawPlate(at, spot.IsOff ? Look.Hollow : isOn || spot.IsChosen ? Look.Lit : Look.Plate);
            // On a plate of the same colour only the edge says that it can be pressed.
            if (spot.IsChosen || !spot.IsOff) pen.Round(at, spot.IsChosen ? Look.Brass : Look.Dim, Look.Corner, spot.IsChosen ? Look.Line : Look.Line / 2f);
            pen.Put(at, spot.Text, spot.Place.height >= 60f ? Look.Name : Look.Body, spot.IsOff ? Look.Dim : isOn || spot.IsChosen || spot.IsMain ? Look.Parchment : Look.Quiet);
        }

        /// <summary>What went wrong, and what to do. In a column over several lines.</summary>
        private void DrawTrouble(Trouble trouble, Rect where)
        {
            if (trouble.IsNone) return;
            Plate(where, Look.Plate);
            Bar(new Rect(where.x, where.y, 4f, where.height), Look.Red);
            float y = Lines(where.x + 22f, where.y + 12f, where.width - 40f, trouble.What, Look.Body, Look.Parchment);
            Lines(where.x + 22f, y + 2f, where.width - 40f, trouble.Todo, Look.Small, Look.Quiet, 22f);
        }

        /// <summary>The same in one line below a room.</summary>
        private void DrawSay(Trouble trouble)
        {
            if (trouble.IsNone) return;
            Rect where = LobbyPlaces.Say;
            Plate(where, Look.Plate);
            Bar(new Rect(where.x, where.y, 4f, where.height), Look.Red);
            float wide = pen.Wide(trouble.What, Look.Body);
            Put(new Rect(where.x + 22f, where.y, wide, where.height), trouble.What, Look.Body, Look.Parchment, TextAnchor.MiddleLeft);
            Put(new Rect(where.x + 22f + wide + 20f, where.y, where.width - 62f - wide - (state.Rooms.Status == RoomClientStatus.Online ? 0f : LobbyPlaces.WayOut.width), where.height), trouble.Todo, Look.Body, Look.Quiet, TextAnchor.MiddleLeft);
        }

        private Trouble First() => state.Trouble.IsNone ? state.ServiceTrouble : state.Trouble;
        private Trouble OfMatch(IMatchDoor door) => First().IsNone && door.State == DoorState.Lost ? LobbyText.MatchLineLost : First();

        // ---- the start -------------------------------------------------------------------------------------------------------------------

        private void DrawColumn(string head)
        {
            Bar(new Rect(0f, 0f, LobbyPlaces.Column, 1080f), Look.Ink);
            Bar(new Rect(LobbyPlaces.Column, 0f, Look.Line, 1080f), Look.Brass);
            if (head != null) Put(new Rect(LobbyPlaces.Inset, 236f, LobbyPlaces.ColumnWide, 60f), head, Look.Heading, Look.Parchment, TextAnchor.MiddleLeft);
        }

        private void DrawStart(LobbyRoom room)
        {
            DrawColumn(null);
            Put(new Rect(LobbyPlaces.Inset - 4f, 150f, LobbyPlaces.ColumnWide, 130f), "Relay", Look.Title, Look.Parchment, TextAnchor.MiddleLeft);
            Put(new Rect(LobbyPlaces.Inset, 288f, LobbyPlaces.ColumnWide, 30f), "Three against three. Break their core.", Look.Body, Look.Quiet, TextAnchor.MiddleLeft);
            Trouble trouble = First();
            if (trouble.IsNone && room != null) trouble = new Trouble("You left a match that is still running.", "A bot plays for you. You can go back until it is over.");
            DrawTrouble(trouble, LobbyPlaces.Trouble);
            bool isOnline = state.Rooms.Status == RoomClientStatus.Online;
            Rect line = LobbyPlaces.Line;
            pen.Round(At(new Rect(line.x, line.y + 9f, 12f, 12f)), isOnline ? Look.Life : Look.Red, 6f);
            Put(new Rect(line.x + 24f, line.y, 400f, 30f), isOnline ? "Connected" : state.Rooms.Status == RoomClientStatus.Refused ? "Not connected" : "Connecting to the game server", Look.Small, Look.Quiet, TextAnchor.MiddleLeft);
        }

        private void DrawFriends()
        {
            DrawColumn("Play with friends");
            Put(new Rect(LobbyPlaces.Inset, 316f, LobbyPlaces.ColumnWide, 40f), "You get a code. Your friends type it in and are with you.", Look.Body, Look.Quiet, TextAnchor.MiddleLeft);
            Put(new Rect(LobbyPlaces.Inset, 500f, LobbyPlaces.ColumnWide, 40f), "Or type the code of a friend", Look.Name, Look.Parchment, TextAnchor.MiddleLeft);
            for (int i = 0; i < LobbyText.CodeLength; i++)
            {
                Rect box = LobbyPlaces.Typed(i);
                pen.DrawHollow(At(box));
                if (i < state.Typed.Length) Put(box, state.IsCodeHidden ? "•" : OneLetter(state.Typed[i]), Look.Heading, Look.Parchment);
                else if (i == state.Typed.Length) Bar(new Rect(box.x + 16f, box.yMax - 14f, box.width - 32f, 3f), Look.Brass);
            }
            Trouble trouble = First();
            if (trouble.IsNone && state.Stray is char stray) trouble = new Trouble($"No code has {(char.IsDigit(stray) ? "the number" : "the letter")} {stray}.", "It looks or sounds too much like another one. Ask your friend again.");
            DrawTrouble(trouble, LobbyPlaces.Trouble);
        }

        private void DrawPractice()
        {
            DrawColumn("Practice against bots");
            Put(new Rect(LobbyPlaces.Inset, 316f, LobbyPlaces.ColumnWide, 30f), "You and two bots against three bots.", Look.Body, Look.Quiet, TextAnchor.MiddleLeft);
            Put(new Rect(LobbyPlaces.Inset, 366f, LobbyPlaces.ColumnWide, 30f), "How strong are they?", Look.Body, Look.Parchment, TextAnchor.MiddleLeft);
            DrawTrouble(First(), LobbyPlaces.Trouble);
        }

        private static readonly string[] Letters = MakeLetters();

        private static string[] MakeLetters()
        {
            var all = new string[128];
            for (int i = 0; i < all.Length; i++) all[i] = ((char)i).ToString();
            return all;
        }

        private static string OneLetter(char letter) => letter < 128 ? Letters[letter] : "";

        // ---- the room --------------------------------------------------------------------------------------------------------------------

        private void DrawRoom(LobbyRoom room)
        {
            pen.Fill(area, Look.Ink);
            Put(new Rect(LobbyPlaces.Left, 24f, 700f, 60f), room.IsYours ? "Your room" : $"Room of {NameOf(room.Seats[room.LeaderSeat])}", Look.Heading, Look.Parchment, TextAnchor.MiddleLeft);
            if (room.Winner is RoomSide winner) Put(new Rect(LobbyPlaces.Left + 900f, 34f, 700f, 40f), $"{LobbyText.Of(winner)} won the last match", Look.Body, winner == RoomSide.West ? Look.Blue : Look.Red, TextAnchor.MiddleRight);

            Plate(LobbyPlaces.CodePlate, Look.Plate);
            Put(new Rect(LobbyPlaces.Left + 30f, 134f, 340f, 36f), "Room code", Look.Name, Look.Brass, TextAnchor.MiddleLeft);
            Lines(LobbyPlaces.Left + 30f, 178f, 330f, state.IsCodeHidden ? "Hidden, also from people who watch your stream. Copy still works." : "Read it out loud to your friends, or copy it and send it.", Look.Body, Look.Quiet);
            for (int i = 0; i < room.Code.Length; i++)
            {
                Rect box = LobbyPlaces.Letter(i);
                pen.DrawHollow(At(box));
                Put(box, state.IsCodeHidden ? "•" : OneLetter(room.Code[i]), Look.Title, Look.Parchment);
                if (!state.IsCodeHidden) Put(new Rect(box.x, box.yMax + 6f, box.width, 28f), LobbyText.Word(room.Code[i]), Look.Body, Look.Quiet);
            }

            DrawNote(room);
            for (int side = 0; side < 2; side++)
            {
                Rect head = LobbyPlaces.Side(side);
                Put(head, side == 0 ? "Blue, on the left of the map" : "Red, on the right of the map", Look.Name, side == 0 ? Look.Blue : Look.Red, side == 0 ? TextAnchor.MiddleLeft : TextAnchor.MiddleRight);
            }
            for (int i = 0; i < room.Seats.Count; i++) DrawSeat(room, room.Seats[i]);
            if (room.TakenOut.Count > 0) Put(new Rect(LobbyPlaces.Left, LobbyPlaces.TakenOut.y, 160f, 44f), "Taken out:", Look.Body, Look.Quiet, TextAnchor.MiddleLeft);
            DrawSay(First());
            Put(LobbyPlaces.Bots, room.IsYours ? "Bots" : $"Bots: {BotStrength.NameOf(room.BotLevel)}", Look.Body, Look.Quiet, TextAnchor.MiddleLeft);
            var start = new Rect(1060f, LobbyPlaces.Foot, 700f, LobbyPlaces.FootHigh);
            if (!room.IsYours) Put(start, $"{NameOf(room.Seats[room.LeaderSeat])} starts the match", Look.Name, Look.Quiet, TextAnchor.MiddleRight);
        }

        /// <summary>One line between the code and the teams, for the one thing that matters most right now.</summary>
        private void DrawNote(LobbyRoom room)
        {
            Rect where = LobbyPlaces.Note;
            string what = null;
            if (room.LeaderPassesAtMs is long at)
                what = room.IsYours ? $"Are you still there? In {state.Seconds(at)} seconds somebody else leads." : $"{NameOf(room.Seats[room.LeaderSeat])} has done nothing for a while. In {state.Seconds(at)} seconds somebody else leads.";
            else if (LobbyWindow.AskerOf(room) is int asker) what = $"{NameOf(room.Seats[asker])} wants to swap seats with you ({LobbyText.Of(room.Seats[asker].Side)}, {LobbyText.Of(room.Seats[asker].Role)}).";
            else what = state.Note;
            if (what == null) return;
            Plate(where, Look.Lit);
            Bar(new Rect(where.x, where.y, 4f, where.height), Look.Brass);
            Put(new Rect(where.x + 22f, where.y, where.width - 360f, where.height), what, Look.Body, Look.Parchment, TextAnchor.MiddleLeft);
        }

        private void DrawSeat(LobbyRoom room, LobbySeat seat)
        {
            Rect place = LobbyPlaces.Seat(seat.Seat);
            Color team = seat.Side == RoomSide.West ? Look.Blue : Look.Red;
            bool isYou = seat.Seat == room.YourSeat, isFree = seat.Kind == SeatKind.Empty;
            if (isFree) pen.DrawHollow(At(place));
            else Plate(place, isYou ? Look.Lit : Look.Plate);
            // Blue has its edge on the left and red on the right, so nobody has to go by the colour.
            Bar(new Rect(seat.Side == RoomSide.West ? place.x : place.xMax - 6f, place.y, 6f, place.height), team);
            Put(new Rect(place.x + 28f, place.y + 16f, 360f, 40f), NameOf(seat), Look.Name, isFree ? Look.Dim : isYou ? Look.Brass : Look.Parchment, TextAnchor.MiddleLeft);
            string mark = isYou ? seat.Seat == room.LeaderSeat ? "  ·  you, the leader" : "  ·  you" : seat.Seat == room.LeaderSeat ? "  ·  leader" : "";
            Put(new Rect(place.x + 28f, place.y + 56f, 360f, 28f), LobbyText.Of(seat.Role) + mark, Look.Small, Look.Quiet, TextAnchor.MiddleLeft);
        }

        private static string NameOf(LobbySeat seat) => seat.Kind == SeatKind.Empty ? "Free" : seat.Kind == SeatKind.Bot ? "Bot" : seat.Name ?? "Somebody";

        private void DrawCheck(LobbyRoom room)
        {
            DrawRoom(room);
            pen.DrawVeil(area);
            Rect box = LobbyPlaces.Check;
            Plate(box, Look.Ink);
            Put(new Rect(box.x, box.y + 40f, box.width, 60f), "Ready to play?", Look.Heading, Look.Parchment);
            int yes = room.Count(s => s.HasSaidYes || s.Kind == SeatKind.Bot);
            Put(new Rect(box.x, box.y + 104f, box.width, 30f), room.You.HasSaidYes ? $"You are ready. {yes} of 6." : "Everybody has to say yes.", Look.Body, Look.Quiet);
            for (int i = 0; i < room.Seats.Count; i++)
            {
                LobbySeat seat = room.Seats[i];
                bool isIn = seat.HasSaidYes || seat.Kind == SeatKind.Bot;
                float x = box.x + 52f + i * 118f;
                Color team = seat.Side == RoomSide.West ? Look.Blue : Look.Red;
                pen.Round(At(new Rect(x + 26f, box.y + 160f, 54f, 54f)), isIn ? team : Look.Lit, 27f, isIn ? 0f : Look.Line);
                Put(new Rect(x, box.y + 222f, 106f, 26f), Short(NameOf(seat)), Look.Small, isIn ? Look.Parchment : Look.Quiet);
            }
            DrawSay(First()); // once more, over the veil
            DrawClock(room, new Rect(box.x + 60f, box.y + 276f, box.width - 120f, 8f), 20f);
            if (room.You.HasSaidYes) Put(new Rect(box.x, box.yMax - 104f, box.width, 60f), "Waiting for the others", Look.Name, Look.Quiet);
        }

        private string Short(string name) => name.Length <= 12 ? name : name.Substring(0, 11) + "…";

        /// <summary>A line that gets shorter, and the seconds beside it.</summary>
        private void DrawClock(LobbyRoom room, Rect where, float whole)
        {
            if (!(room.EndsAtMs is long end)) return;
            float left = Mathf.Min(1f, state.Rooms.MsUntil(end) / (whole * 1000f));
            Color ink = state.Rooms.MsUntil(end) <= 5000 ? Look.Red : Look.Brass;
            Bar(where, Look.Hollow);
            Bar(new Rect(where.x, where.y, where.width * left, where.height), ink);
        }

        // ---- heroes ----------------------------------------------------------------------------------------------------------------------

        private void DrawPick(LobbyRoom room)
        {
            pen.Fill(area, Look.Ink);
            Put(new Rect(0f, 40f, 1920f, 60f), room.You.HasLocked ? "Waiting for the others" : "Pick your hero", Look.Heading, Look.Parchment);
            if (room.EndsAtMs is long end)
            {
                bool isLate = state.Rooms.MsUntil(end) <= 5000;
                Put(new Rect(870f, 98f, 180f, 40f), $"{state.Seconds(end)}", Look.Key, isLate ? Look.Red : Look.Brass);
                DrawClock(room, new Rect(660f, 146f, 600f, 6f), 35f);
            }
            int first = room.YourSeat / 3 * 3;
            Put(new Rect(40f, 184f, 300f, 40f), $"Your team, {LobbyText.Of(room.You.Side)}", Look.Name, room.You.Side == RoomSide.West ? Look.Blue : Look.Red, TextAnchor.MiddleLeft);
            Put(new Rect(1580f, 184f, 300f, 40f), "The other team", Look.Name, room.You.Side == RoomSide.West ? Look.Red : Look.Blue, TextAnchor.MiddleRight);
            for (int i = 0; i < 3; i++)
            {
                DrawMate(room, room.Seats[first + i], LobbyPlaces.Mate(i, true), true);
                DrawMate(room, room.Seats[3 - first + i], LobbyPlaces.Mate(i, false), false);
            }
            if (room.You.HasLocked) Put(LobbyPlaces.Lock, $"You play {LobbyHero.Of(room.You.Hero)?.Name ?? "your hero"}", Look.Name, Look.Brass);
            else Put(new Rect(560f, 836f, 800f, 30f), state.Hero == null ? "Click a hero. If the time runs out, you get one that is free." : "You can still change your mind until you lock in.", Look.Body, Look.Quiet);
            if (IsArmed(LobbyButton.Leave)) Put(new Rect(360f, LobbyPlaces.Foot, 700f, LobbyPlaces.FootHigh), "Then all of you go back to the room.", Look.Body, Look.Quiet, TextAnchor.MiddleLeft);
            DrawSay(First());
        }

        private bool IsArmed(LobbyButton button)
        {
            for (int i = 0; i < state.Spots.Count; i++)
                if (state.Spots[i].Button == button) return state.Spots[i].Text.StartsWith("Really");
            return false;
        }

        private void DrawMate(LobbyRoom room, LobbySeat seat, Rect place, bool isOwn)
        {
            bool isYou = seat.Seat == room.YourSeat;
            Plate(place, isYou ? Look.Lit : Look.Plate);
            Color team = seat.Side == RoomSide.West ? Look.Blue : Look.Red;
            Bar(new Rect(isOwn ? place.x : place.xMax - 6f, place.y, 6f, place.height), team);
            string hero = isYou && !seat.HasLocked ? state.Hero : seat.Hero;
            var face = new Rect(isOwn ? place.x + 18f : place.xMax - 98f, place.y + 18f, 80f, 80f);
            pen.DrawHollow(At(face));
            HeroSign.Draw(pen, At(new Rect(face.x + 8f, face.y + 8f, 64f, 64f)), hero, hero == null ? Look.Lit : seat.HasLocked ? Look.Parchment : Look.Quiet, Look.Hollow);
            float x = isOwn ? place.x + 112f : place.x + 16f;
            TextAnchor side = isOwn ? TextAnchor.MiddleLeft : TextAnchor.MiddleRight;
            Put(new Rect(x, place.y + 24f, 172f, 34f), Short(NameOf(seat)), Look.Name, isYou ? Look.Brass : Look.Parchment, side);
            string doing = seat.Kind == SeatKind.Bot ? "picks last" : seat.HasLocked ? isOwn && hero != null ? $"plays {LobbyHero.Of(hero)?.Name}" : "is done" : hero == null || !isOwn ? "is picking" : $"looks at {LobbyHero.Of(hero)?.Name}";
            Put(new Rect(x, place.y + 60f, 172f, 28f), doing, Look.Small, seat.HasLocked ? Look.Parchment : Look.Quiet, side);
        }

        private void DrawCard(in LobbySpot spot, LobbyRoom room)
        {
            LobbyHero hero = LobbyHero.All[spot.Of];
            Rect place = spot.Place;
            LobbySeat taken = LobbyWindow.WhoHas(room, hero.Id);
            bool isDim = spot.IsOff && !spot.IsChosen;
            Plate(place, spot.IsChosen || state.IsPointedAt(spot) ? Look.Lit : Look.Plate);
            if (spot.IsChosen) pen.Round(At(place), Look.Brass, Look.Corner, 2f * Look.Line);
            var picture = new Rect(place.x + 14f, place.y + 14f, place.width - 28f, 290f);
            Plate(picture, Look.Hollow);
            HeroSign.Draw(pen, At(new Rect(picture.x, picture.y + 30f, picture.width, 230f)), hero.Id, isDim ? Look.Dim : spot.IsChosen ? Look.Brass : Look.Parchment, Look.Hollow);
            Put(new Rect(place.x + 28f, place.y + 322f, 324f, 52f), hero.Name, Look.Heading, isDim ? Look.Dim : Look.Parchment, TextAnchor.MiddleLeft);
            Put(new Rect(place.x + 28f, place.y + 382f, 324f, 30f), hero.Line, Look.Number, isDim ? Look.Dim : Look.Parchment, TextAnchor.MiddleLeft);
            Lines(place.x + 28f, place.y + 414f, 324f, hero.More, Look.Body, isDim ? Look.Dim : Look.Quiet);
            Put(new Rect(place.x + 28f, place.yMax - 44f, 324f, 28f), taken != null ? $"{NameOf(taken)} plays {hero.Name}" : $"Best in: {LobbyText.Of(hero.Role)}", Look.Small, taken != null ? Look.Parchment : isDim ? Look.Dim : Look.Brass, TextAnchor.MiddleLeft);
        }

        private void DrawLoading(LobbyRoom room, IMatchDoor door)
        {
            pen.Fill(area, Look.Ink);
            bool isBack = room.Phase == RoomPhase.Playing;
            Put(new Rect(0f, 60f, 1920f, 60f), isBack ? "Going back into the match" : "The match begins when everybody is there", Look.Heading, Look.Parchment);
            Put(new Rect(LobbyPlaces.Face(0).x, 236f, 850f, 40f), "Blue", Look.Name, Look.Blue, TextAnchor.MiddleLeft);
            Put(new Rect(LobbyPlaces.Face(3).x, 236f, 850f, 40f), "Red", Look.Name, Look.Red, TextAnchor.MiddleRight);
            for (int i = 0; i < room.Seats.Count; i++)
            {
                LobbySeat seat = room.Seats[i];
                Rect place = LobbyPlaces.Face(i);
                bool isYou = i == room.YourSeat;
                Plate(place, isYou ? Look.Lit : Look.Plate);
                Bar(new Rect(place.x, place.y, place.width, 6f), i < 3 ? Look.Blue : Look.Red);
                Plate(new Rect(place.x + 14f, place.y + 20f, place.width - 28f, 230f), Look.Hollow);
                HeroSign.Draw(pen, At(new Rect(place.x, place.y + 45f, place.width, 180f)), seat.Hero, isYou ? Look.Brass : Look.Parchment, Look.Hollow);
                Put(new Rect(place.x + 14f, place.y + 268f, place.width - 28f, 40f), Short(NameOf(seat)), Look.Name, isYou ? Look.Brass : Look.Parchment);
                Put(new Rect(place.x + 14f, place.y + 310f, place.width - 28f, 30f), LobbyHero.Of(seat.Hero)?.Name ?? "", Look.Body, Look.Parchment);
                Put(new Rect(place.x + 14f, place.y + 346f, place.width - 28f, 26f), LobbyText.Of(seat.Role), Look.Small, Look.Quiet);
            }
            string doing = !door.IsReady ? "Making the map" : door.State == DoorState.Entering && !isBack ? "You are in. Waiting for the others" : "Looking for your seat in the match";
            Put(new Rect(0f, 760f, 1920f, 34f), doing, Look.Body, Look.Quiet);
            if (!isBack && room.EndsAtMs is long end)
            {
                DrawClock(room, new Rect(660f, 806f, 600f, 6f), 60f);
                Put(new Rect(0f, 826f, 1920f, 30f), $"If somebody is missing in {state.Seconds(end)} seconds, all of you go back to the room.", Look.Small, Look.Quiet);
            }
            DrawSay(First());
        }

        // ---- after the match -------------------------------------------------------------------------------------------------------------

        private void DrawResult(LobbyRoom room, IMatchDoor door)
        {
            // The table of the match is behind this. Without it, only the line says who has won.
            if (door.State != DoorState.Over)
            {
                pen.Fill(area, Look.Ink);
                string who = room.Winner is RoomSide winner ? winner == room.You.Side ? "Victory" : "Defeat" : "Draw";
                Put(new Rect(0f, 330f, 1920f, 130f), who, Look.Title, room.Winner == room.You.Side ? Look.Brass : Look.Ash);
            }
            DrawSay(First());
            if (room.Phase != RoomPhase.Results) return;
            Put(new Rect(LobbyPlaces.Left, 902f, 1600f, 30f), room.You.HasSaidYes ? "You stay. The next match begins in the room when the others have chosen." : "Play again with the same friends?", Look.Body, Look.Parchment);
            for (int i = 0; i < room.Seats.Count; i++)
            {
                LobbySeat seat = room.Seats[i];
                bool stays = seat.HasSaidYes || seat.Kind == SeatKind.Bot;
                float x = 560f + i * 136f;
                pen.Round(At(new Rect(x + 50f, 946f, 28f, 28f)), stays ? i < 3 ? Look.Blue : Look.Red : Look.Lit, 14f, stays ? 0f : Look.Line);
                Put(new Rect(x, 980f, 128f, 24f), seat.Kind == SeatKind.Empty ? "gone" : Short(NameOf(seat)), Look.Small, stays ? Look.Parchment : Look.Quiet);
            }
            DrawClock(room, new Rect(560f, 1024f, 808f, 6f), 120f);
        }
    }
}
