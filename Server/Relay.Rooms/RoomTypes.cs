using System;
using System.Collections.Generic;

namespace Relay.Rooms
{
    /// <summary>Whoever signed in, as the service names him. It means nothing outside, and no other player is ever told it.</summary>
    public readonly record struct PlayerId(string Value);

    /// <summary>West plays blue and has the seats 0 to 2 of the match, east plays red and has 3 to 5.</summary>
    public enum RoomSide { West, East }

    public enum RoomRole { Solo, Jungle, Carry }

    public enum RoomPhase
    {
        /// <summary>People come and go and choose seats.</summary>
        Open,

        /// <summary>The leader wants to start. Everyone says yes, or it is off.</summary>
        ReadyCheck,

        /// <summary>Everyone picks a hero and sees only those of his own side.</summary>
        Picking,

        /// <summary>All picks are shown, and the match server waits for everyone.</summary>
        Loading,
        Playing,

        /// <summary>The match is over. Who wants to play again says so.</summary>
        Results,
    }

    public enum RoomAction
    {
        /// <summary>To a free seat, or to that of a bot, who then takes the old one.</summary>
        TakeSeat,

        /// <summary>To the seat of another player. He has to agree. If he has asked for mine already, it is done.</summary>
        AskSwap,
        AcceptSwap,
        RefuseSwap,

        /// <summary>Leader only, like the four after it. On one free seat.</summary>
        AddBot,
        FillWithBots,

        /// <summary>A bot or a player. He may come back with the code.</summary>
        ClearSeat,

        /// <summary>Only with six seats taken. It is his own yes, too.</summary>
        StartCheck,
        Accept,
        Decline,

        /// <summary>Shows it to the own side. Nothing is decided.</summary>
        PreviewHero,

        /// <summary>Final. No two of one side.</summary>
        LockHero,

        /// <summary>After a match: I stay in the room.</summary>
        PlayAgain,

        /// <summary>During a match only the seat in the match is left. It stays his until the end.</summary>
        Leave,
    }

    /// <summary>One press of a player. All that he knows about the room is in it.</summary>
    /// <param name="Id">Made by the client, new for each press. The same press sent twice has the same.</param>
    /// <param name="Expects">The <see cref="RoomView.Revision"/> that he had on his screen.</param>
    /// <param name="Seat">0 to 5, for the actions that name one. For an answer to a swap: who asked.</param>
    public sealed record RoomRequest(Guid Id, long Expects, RoomAction Action, int Seat = -1, string? Hero = null);

    public enum RoomOutcome
    {
        Done,

        /// <summary>What he saw is not true any more. Nothing has happened. Show him the room as it is now.</summary>
        Outdated,

        /// <summary>Not in this phase, or not for him.</summary>
        NotNow,
        NotInARoom,

        /// <summary>He has to leave the other one first. After leaving a match that still runs: he can go back into it.</summary>
        InAnotherRoom,
        NoSuchCode,

        /// <summary>Too many wrong codes. He may try again after a minute.</summary>
        TooManyTries,
        RoomIsFull,
        MatchIsRunning,
        OnlyTheLeader,
        SeatIsTaken,
        NobodyThere,
        SeatsAreEmpty,
        HeroIsTaken,
        NoSuchHero,

        /// <summary>The same ID with something else in it. A client may never do that.</summary>
        IdUsedTwice,
    }

    /// <summary>What a player gets back for anything he sends.</summary>
    /// <param name="Room">As it is now, for his eyes. Null when he is in none.</param>
    /// <param name="Goodbye">Why he is in none. Told until he is in one again.</param>
    public sealed record RoomAnswer(RoomOutcome Outcome, RoomView? Room, RoomGoodbye Goodbye = RoomGoodbye.None);

    public enum RoomGoodbye { None, Left, Removed, NotHeardOf, DidNotStay, RoomExpired }

    /// <summary>Why the room is open again although a match was about to start.</summary>
    public enum RoomNote { None, Declined, NotAllReady, SomeoneLeft, NotAllLoaded, MatchWasVoid }

    public enum SeatKind { Empty, Player, Bot }

    /// <summary>A room as one player may see it.</summary>
    /// <param name="Revision">Grows with every change that he can see, and only with those.</param>
    /// <param name="EndsAtMs">When this phase ends by itself, on the clock of the service. Null when it does not.</param>
    /// <param name="MatchId">While there is a match, and for its result.</param>
    /// <param name="Winner">Of the last match. Null for a draw, or before the first one.</param>
    public sealed record RoomView(string Code, long Revision, RoomPhase Phase, long? EndsAtMs, int YourSeat, int LeaderSeat,
        IReadOnlyList<SeatView> Seats, IReadOnlyList<SwapView> Swaps, RoomNote Note, IReadOnlyList<int> NoteSeats, ulong? MatchId, RoomSide? Winner);

    /// <param name="Guest">A number in this room, to tell people apart. 0 for a bot or nobody. The service puts a name to it.</param>
    /// <param name="HasSaidYes">To the ready check, or to playing again.</param>
    /// <param name="Hero">Null for the other side until everyone has locked.</param>
    public sealed record SeatView(int Seat, RoomSide Side, RoomRole Role, SeatKind Kind, int Guest, bool HasSaidYes, bool HasLocked, string? Hero, bool IsAway);

    /// <summary>An open question to this player, or one of his own.</summary>
    public sealed record SwapView(int FromSeat, int ToSeat, long EndsAtMs);

    /// <summary>What a match server has to start. For the service only: here are the real IDs.</summary>
    public sealed record MatchPlan(ulong MatchId, IReadOnlyList<PlannedSeat> Seats);

    /// <param name="Player">Null for a bot.</param>
    public sealed record PlannedSeat(int Seat, PlayerId? Player, string Hero);

    /// <param name="Role">The seat it is recommended for. Any hero may be played on any seat.</param>
    public sealed record RoomHero(string Id, RoomRole Role);

    /// <summary>All chance comes in from outside. The service hands in a source that nobody can guess, a test one that it can repeat.</summary>
    public interface IRoomChance
    {
        /// <summary>From 0 to one less than this.</summary>
        int Below(int limit);

        /// <summary>For a match. Never the same again.</summary>
        ulong NewMatchId();
    }

    public sealed class RoomSettings
    {
        /// <summary>SPEC section 37. A match can only be played with heroes that exist, so the service hands in fewer until then. At least three.</summary>
        public IReadOnlyList<RoomHero> Heroes { get; init; } = new[]
        {
            new RoomHero("jinwoo", RoomRole.Jungle), new RoomHero("braum", RoomRole.Solo), new RoomHero("kite", RoomRole.Carry),
            new RoomHero("sable", RoomRole.Solo), new RoomHero("vex", RoomRole.Jungle), new RoomHero("mira", RoomRole.Carry),
        };

        public long ReadyCheckMs { get; init; } = 20_000;
        public long PickMs { get; init; } = 35_000;
        public long LoadMs { get; init; } = 60_000;
        public long SwapMs { get; init; } = 15_000;

        /// <summary>For the results. Who has not said by then that he stays is out.</summary>
        public long ResultsMs { get; init; } = 120_000;

        /// <summary>Whose client is silent for so long is gone, or a closed laptop would hold up five others. A client asks every second or two.</summary>
        public long SilenceMs { get; init; } = 60_000;

        /// <summary>An open room in which nobody does anything.</summary>
        public long IdleMs { get; init; } = 3_600_000;

        /// <summary>The match server says when a match is over or void. This is only for the case that it never does.</summary>
        public long LongestMatchMs { get; init; } = 3_600_000;

        /// <summary>So long nobody else gets the code of a closed room, or a friend who comes late would land among strangers.</summary>
        public long CodeRestMs { get; init; } = 3_600_000;
    }
}
