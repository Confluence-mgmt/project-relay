using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Relay.Client.Rooms;

namespace Relay.Game
{
    /// <summary>The real room service. All the work is done by <see cref="RoomClient"/>. This only puts the names beside the seats.</summary>
    public sealed class RoomsOnline : IRooms
    {
        private readonly RoomClient client;
        private RoomView shown;

        /// <param name="service">See <see cref="RoomClient"/>.</param>
        /// <param name="proof">Who he is, for the platform.</param>
        public RoomsOnline(Uri service, Func<Task<string>> proof) => client = new RoomClient(service, proof);

        public RoomClientStatus Status => client.Status;
        public RoomProblem Problem => client.Problem;
        public LobbyRoom Room { get; private set; }
        public RoomGoodbye Goodbye => client.Goodbye;
        public bool IsForgotten => client.IsForgotten;
        public bool IsEnding => client.IsEnding;

        /// <summary>The service is started with one level for all bots, so nobody can choose here.</summary>
        public IReadOnlyList<string> Levels => Array.Empty<string>();

        public long MsUntil(long serviceMs) => client.MsUntil(serviceMs);

        public void Update(long nowMs)
        {
            client.Update(nowMs);
            if (shown == client.Room) return;
            shown = client.Room;
            Room = shown == null ? null : Read(shown);
        }

        public IRoomPress Open(int level = -1) => new Press(client.Open());
        public IRoomPress Join(string code) => new Press(client.Join(code));
        public IRoomPress Do(RoomAction action, int seat = -1, string hero = null, int guest = 0) => new Press(client.Do(action, seat, hero, guest));
        public IMatchPassWish AskForPass(ulong matchId) => new Wish(client.AskForSeat(matchId));
        public void Dispose() => client.Dispose();

        private LobbyRoom Read(RoomView room) => new LobbyRoom
        {
            Code = room.Code, Revision = room.Revision, Phase = room.Phase, EndsAtMs = room.EndsAtMs, YourSeat = room.YourSeat, LeaderSeat = room.LeaderSeat,
            Seats = room.Seats.Select(s => new LobbySeat
            {
                Seat = s.Seat, Kind = s.Kind, Name = client.NameOf(s.Guest), Guest = s.Guest, HasSaidYes = s.HasSaidYes, HasLocked = s.HasLocked, Hero = s.Hero, IsAway = s.IsAway,
            }).ToArray(),
            Swaps = room.Swaps.Select(s => new LobbySwap(s.FromSeat, s.ToSeat, s.EndsAtMs)).ToArray(),
            Note = room.Note, NoteSeats = room.NoteSeats, MatchId = room.MatchId, Winner = room.Winner, LeaderPassesAtMs = room.LeaderPassesAtMs,
            TakenOut = room.TakenOut.Select(guest => (guest, client.NameOf(guest))).ToArray(),
        };

        private sealed class Press : IRoomPress
        {
            private readonly RoomPress press;
            public Press(RoomPress press) => this.press = press;
            public bool IsDone => press.IsDone;
            public RoomProblem Problem => press.Problem;
            public RoomOutcome? Outcome => press.Outcome;
        }

        private sealed class Wish : IMatchPassWish
        {
            private readonly SeatRequest request;
            public Wish(SeatRequest request) => this.request = request;
            public bool IsDone => request.IsDone;
            public RoomProblem Problem => request.Problem;
            public MatchPass Pass => request.Seat is MatchSeat seat ? new MatchPass(seat.Host, seat.Port, seat.MatchId, seat.Seat, seat.Token) : null;
        }
    }
}
