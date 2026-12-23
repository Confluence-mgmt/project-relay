using System;
using System.Collections.Generic;
using Relay.Client.Rooms;

namespace Relay.Game
{
    /// <summary>
    /// The room service, as the screens around a match see it. <see cref="RoomsOnline"/> is the real one. The words are those of
    /// docs/design/SERVICE.md. All that is here changes only in <see cref="Update"/>.
    /// </summary>
    public interface IRooms : IDisposable
    {
        /// <param name="nowMs">From any starting point. May never go back.</param>
        void Update(long nowMs);

        RoomClientStatus Status { get; }

        /// <summary>Why it is not online.</summary>
        RoomProblem Problem { get; }

        /// <summary>Null when he is in none.</summary>
        LobbyRoom Room { get; }

        /// <summary>Why he is in no room any more.</summary>
        RoomGoodbye Goodbye { get; }

        /// <summary>He was in a room, and the service was started anew and knows nothing of it.</summary>
        bool IsForgotten { get; }

        /// <summary>The service stops soon: what is being played goes on, and nothing new starts.</summary>
        bool IsEnding { get; }

        /// <summary>How long until this moment on the clock of the service. Never below zero.</summary>
        long MsUntil(long serviceMs);

        /// <summary>How strong the bots can be, the weakest first. Empty when the player has no choice.</summary>
        IReadOnlyList<string> Levels { get; }

        /// <summary>A new room, and he leads it.</summary>
        /// <param name="level">One of <see cref="Levels"/>, for the bots in it. -1 without a choice.</param>
        IRoomPress Open(int level = -1);

        IRoomPress Join(string code);

        /// <summary>Any button in the room, about what is on the screen now.</summary>
        /// <param name="seat">For those that name a seat. For an answer to a swap: who asked.</param>
        /// <param name="guest">For taking somebody out and letting him back in.</param>
        IRoomPress Do(RoomAction action, int seat = -1, string hero = null, int guest = 0);

        /// <summary>A way into this match. It waits for the match server.</summary>
        IMatchPassWish AskForPass(ulong matchId);
    }

    /// <summary>One press, and what became of it.</summary>
    public interface IRoomPress
    {
        bool IsDone { get; }
        RoomProblem Problem { get; }

        /// <summary>Null as long as it is open, and when there is a <see cref="Problem"/>.</summary>
        RoomOutcome? Outcome { get; }
    }

    public interface IMatchPassWish
    {
        bool IsDone { get; }
        RoomProblem Problem { get; }

        /// <summary>To be used at once: it is good for a minute, and once.</summary>
        MatchPass Pass { get; }
    }

    /// <summary>What lets this player into a match.</summary>
    public sealed class MatchPass
    {
        public MatchPass(string host, int port, ulong matchId, int seat, ReadOnlyMemory<byte> token) => (Host, Port, MatchId, Seat, Token) = (host, port, matchId, seat, token);

        public string Host { get; }
        public int Port { get; }
        public ulong MatchId { get; }
        public int Seat { get; }

        /// <summary>Whoever has it can take the seat, so it goes into no log and no text.</summary>
        public ReadOnlyMemory<byte> Token { get; }
    }

    /// <summary>A room as this player may see it. It never changes: with news there is a new one.</summary>
    public sealed class LobbyRoom
    {
        public const int SeatCount = 6, SideSeats = 3;

        public string Code { get; set; }

        /// <summary>Another number whenever anything has changed.</summary>
        public long Revision { get; set; }

        public RoomPhase Phase { get; set; }

        /// <summary>When this phase ends by itself, on the clock of the service. Null when it does not.</summary>
        public long? EndsAtMs { get; set; }

        public int YourSeat { get; set; }
        public int LeaderSeat { get; set; }

        /// <summary>Always six, by seat. 0 to 2 are blue.</summary>
        public IReadOnlyList<LobbySeat> Seats { get; set; }

        public IReadOnlyList<LobbySwap> Swaps { get; set; } = Array.Empty<LobbySwap>();
        public RoomNote Note { get; set; }

        /// <summary>Whom the note is about.</summary>
        public IReadOnlyList<int> NoteSeats { get; set; } = Array.Empty<int>();

        public ulong? MatchId { get; set; }

        /// <summary>Of the last match. Null for a draw, or before the first one.</summary>
        public RoomSide? Winner { get; set; }

        /// <summary>The leader has done nothing for long, and at this moment somebody else leads.</summary>
        public long? LeaderPassesAtMs { get; set; }

        /// <summary>Who may not come back. Only the leader is told.</summary>
        public IReadOnlyList<(int Guest, string Name)> TakenOut { get; set; } = Array.Empty<(int, string)>();

        public LobbySeat You => Seats[YourSeat];
        public bool IsYours => YourSeat == LeaderSeat;

        public int Count(Func<LobbySeat, bool> which)
        {
            int count = 0;
            for (int i = 0; i < Seats.Count; i++)
                if (which(Seats[i])) count++;
            return count;
        }
    }

    public sealed class LobbySeat
    {
        public int Seat { get; set; }
        public SeatKind Kind { get; set; }

        /// <summary>Null for a bot or nobody.</summary>
        public string Name { get; set; }

        /// <summary>A number in this room, to tell people apart. 0 for a bot or nobody.</summary>
        public int Guest { get; set; }

        /// <summary>To the ready check, or to playing again.</summary>
        public bool HasSaidYes { get; set; }

        public bool HasLocked { get; set; }

        /// <summary>Null for the other side until everyone has locked.</summary>
        public string Hero { get; set; }

        /// <summary>He has left the match, and a bot plays for him.</summary>
        public bool IsAway { get; set; }

        public RoomSide Side => Seat < LobbyRoom.SideSeats ? RoomSide.West : RoomSide.East;
        public RoomRole Role => (RoomRole)(Seat % LobbyRoom.SideSeats);
    }

    public readonly struct LobbySwap
    {
        public LobbySwap(int fromSeat, int toSeat, long endsAtMs) => (FromSeat, ToSeat, EndsAtMs) = (fromSeat, toSeat, endsAtMs);

        public int FromSeat { get; }
        public int ToSeat { get; }
        public long EndsAtMs { get; }
    }

    public enum DoorState
    {
        /// <summary>He is in no match.</summary>
        Outside,

        /// <summary>On the way in, or everybody waits for the start.</summary>
        Entering,
        Playing,

        /// <summary>The match has ended, and its result is on the screen.</summary>
        Over,

        /// <summary>The line to the match is gone. It needs a new pass.</summary>
        Lost,
    }

    /// <summary>The match itself, as the screens around it see it. <see cref="DuelScreenDoor"/> is the real one.</summary>
    public interface IMatchDoor
    {
        /// <summary>The map is made. Before that nobody can enter.</summary>
        bool IsReady { get; }

        DoorState State { get; }

        /// <summary>Why he cannot get into a match, and another try would not help. None when nothing is wrong.</summary>
        Trouble Problem { get; }

        /// <summary>Into this match, also to come back into it.</summary>
        void Enter(MatchPass pass);

        void Leave();
    }
}
