using System.Collections.Generic;

namespace Relay.Client.Rooms
{
    // The words of the room service, as docs/design/SERVICE.md has them. What they mean stands beside the originals in Server/Relay.Rooms/RoomTypes.cs. The game
    // cannot use those, because Unity compiles this folder and not that one. RoomClientTests compares the two lists.

    /// <summary>West plays blue and has the seats 0 to 2 of the match, east plays red and has 3 to 5.</summary>
    public enum RoomSide { West, East }

    public enum RoomRole { Solo, Jungle, Carry }

    public enum RoomPhase { Open, ReadyCheck, Picking, Loading, Playing, Results }

    public enum RoomAction
    {
        TakeSeat, AskSwap, AcceptSwap, RefuseSwap, AddBot, FillWithBots, ClearSeat, SetBotLevel, TakeOut, LetBackIn, StartCheck, StillHere, Accept, Decline, PreviewHero, LockHero, PlayAgain,
        Leave,
    }

    public enum RoomOutcome
    {
        Done, Outdated, NotNow, NotInARoom, InAnotherRoom, NoSuchCode, TooManyTries, RoomIsFull, LeaderSaidNo, MatchIsRunning, OnlyTheLeader, SeatIsTaken, NobodyThere, SeatsAreEmpty,
        HeroIsTaken, NoSuchHero, IdUsedTwice, TooSoon, NoSuchAction, NoSuchBotLevel,
    }

    /// <summary>Why he is in no room any more.</summary>
    public enum RoomGoodbye { None, Left, Removed, NotHeardOf, DidNotStay, RoomExpired }

    /// <summary>Why the room is open again although a match was about to start.</summary>
    public enum RoomNote { None, Declined, NotAllReady, SomeoneLeft, SomeoneJoined, NotAllLoaded, MatchWasVoid }

    public enum SeatKind { Empty, Player, Bot }

    /// <summary>A room as this player may see it. It never changes: with news there is a new one.</summary>
    public sealed class RoomView
    {
        internal RoomView(string code, long revision, RoomPhase phase, long? endsAtMs, int yourSeat, int leaderSeat, IReadOnlyList<SeatView> seats, IReadOnlyList<SwapView> swaps,
            RoomNote note, IReadOnlyList<int> noteSeats, ulong? matchId, RoomSide? winner, long? leaderPassesAtMs, IReadOnlyList<int> takenOut, string botLevel)
        {
            (Code, Revision, Phase, EndsAtMs, YourSeat, LeaderSeat, Seats) = (code, revision, phase, endsAtMs, yourSeat, leaderSeat, seats);
            (Swaps, Note, NoteSeats, MatchId, Winner, LeaderPassesAtMs, TakenOut, BotLevel) = (swaps, note, noteSeats, matchId, winner, leaderPassesAtMs, takenOut, botLevel);
        }

        public string Code { get; }

        /// <summary>Grows with every change that he can see.</summary>
        public long Revision { get; }

        public RoomPhase Phase { get; }

        /// <summary>When this phase ends by itself, on the clock of the service: see <see cref="RoomClient.MsUntil"/>. Null when it does not.</summary>
        public long? EndsAtMs { get; }

        public int YourSeat { get; }
        public int LeaderSeat { get; }

        /// <summary>Always six, by seat.</summary>
        public IReadOnlyList<SeatView> Seats { get; }

        public IReadOnlyList<SwapView> Swaps { get; }
        public RoomNote Note { get; }

        /// <summary>Whom the note is about.</summary>
        public IReadOnlyList<int> NoteSeats { get; }

        /// <summary>While there is a match, and for its result.</summary>
        public ulong? MatchId { get; }

        /// <summary>Of the last match. Null for a draw, or before the first one.</summary>
        public RoomSide? Winner { get; }

        /// <summary>The leader has done nothing for long, and at this moment somebody else leads. Null as long as nobody has to be warned.</summary>
        public long? LeaderPassesAtMs { get; }

        /// <summary>The numbers of those who may not come back. Only the leader is told.</summary>
        public IReadOnlyList<int> TakenOut { get; }

        /// <summary>How strong the bots are: beginner, regular or strong. It is text and no list of words, so that a level that is new in the service needs no change here.</summary>
        public string BotLevel { get; }
    }

    public sealed class SeatView
    {
        internal SeatView(int seat, RoomSide side, RoomRole role, SeatKind kind, int guest, bool hasSaidYes, bool hasLocked, string? hero, bool isAway) =>
            (Seat, Side, Role, Kind, Guest, HasSaidYes, HasLocked, Hero, IsAway) = (seat, side, role, kind, guest, hasSaidYes, hasLocked, hero, isAway);

        public int Seat { get; }
        public RoomSide Side { get; }
        public RoomRole Role { get; }
        public SeatKind Kind { get; }

        /// <summary>A number in this room, to tell people apart. 0 for a bot or nobody. <see cref="RoomClient.NameOf"/> has the name.</summary>
        public int Guest { get; }

        /// <summary>To the ready check, or to playing again.</summary>
        public bool HasSaidYes { get; }

        public bool HasLocked { get; }

        /// <summary>Null for the other side until everyone has locked.</summary>
        public string? Hero { get; }

        /// <summary>He has left the match, and a bot plays for him.</summary>
        public bool IsAway { get; }
    }

    /// <summary>An open question to this player, or one of his own.</summary>
    public sealed class SwapView
    {
        internal SwapView(int fromSeat, int toSeat, long endsAtMs) => (FromSeat, ToSeat, EndsAtMs) = (fromSeat, toSeat, endsAtMs);

        public int FromSeat { get; }
        public int ToSeat { get; }
        public long EndsAtMs { get; }
    }
}
