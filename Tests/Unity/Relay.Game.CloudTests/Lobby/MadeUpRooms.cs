using System;
using System.Collections.Generic;
using System.Linq;
using Relay.Client.Rooms;
using Real = Relay.Rooms;

namespace Relay.Game.Tests
{
    /// <summary>
    /// A room service without a service: the real rules of a room (Relay.Rooms), a clock by hand, and friends who do what the test says. The player at the
    /// window is "Jo". What he presses is answered on the next frame, as with a very short line.
    /// </summary>
    internal sealed class MadeUpRooms : IRooms, Real.IRoomChance
    {
        public const string Me = "Jo";

        private readonly Random random = new Random(7);
        private readonly List<string> players = new List<string> { Me };
        private readonly Dictionary<int, string> names = new Dictionary<int, string>();
        private readonly List<Action> answers = new List<Action>();
        private ulong matches;

        public MadeUpRooms()
        {
            Book = new Real.RoomBook(new Real.RoomSettings
            {
                Heroes = new[] { new Real.RoomHero("jinwoo", Real.RoomRole.Jungle), new Real.RoomHero("braum", Real.RoomRole.Solo), new Real.RoomHero("kite", Real.RoomRole.Carry) },
            }, this);
        }

        public Real.RoomBook Book { get; }
        public long Now { get; private set; } = 1_000_000;

        // ---- what a test may bend

        public RoomClientStatus Status { get; set; } = RoomClientStatus.Online;
        public RoomProblem Problem { get; set; }
        public RoomGoodbye Goodbye { get; set; }
        public bool IsForgotten { get; set; }
        public bool IsEnding { get; set; }
        public string[] Strengths { get; set; } = { "Beginner", "Regular", "Strong" };

        /// <summary>Instead of what the room says to the next press.</summary>
        public (RoomProblem Problem, RoomOutcome? Outcome)? NextAnswer { get; set; }

        /// <summary>Instead of a way into the match.</summary>
        public RoomProblem NoPass { get; set; }

        public int PassesAsked { get; private set; }
        public bool IsDisposed { get; private set; }
        public int? OpenedWithLevel { get; private set; }

        /// <summary>Each pass that was handed out. Nothing of its token may ever be seen.</summary>
        public List<MatchPass> Passes { get; } = new List<MatchPass>();

        // ---- friends

        public Real.RoomView ViewOf(string player) => Book.Look(new Real.PlayerId(player), Now).Room;

        public Real.RoomOutcome Join(string player, string code)
        {
            players.Add(player);
            Real.RoomOutcome outcome = Book.Join(new Real.PlayerId(player), Guid.NewGuid(), code, Now).Outcome;
            Learn();
            return outcome;
        }

        public string OpenFor(string player)
        {
            players.Add(player);
            string code = Book.Open(new Real.PlayerId(player), Guid.NewGuid(), Now).Room!.Code;
            Learn();
            return code;
        }

        public Real.RoomOutcome Do(string player, RoomAction action, int seat = -1, string hero = null, int guest = 0) =>
            Book.Do(new Real.PlayerId(player), new Real.RoomRequest(Guid.NewGuid(), ViewOf(player).Revision, (Real.RoomAction)action, seat, hero, guest, 1), Now).Outcome;

        public void Wait(long ms)
        {
            for (long end = Now + ms; Now < end;)
            {
                Now = Math.Min(end, Now + 500);
                foreach (string player in players) ViewOf(player);
                Book.Advance(Now);
            }
        }

        /// <summary>Everybody is in the match.</summary>
        public void AllLoaded()
        {
            ulong match = Book.Matches.Single().MatchId;
            foreach (string player in players) Book.Loaded(match, new Real.PlayerId(player), Now);
        }

        public void End(RoomSide? winner) => Book.Ended(Book.Matches.Single().MatchId, (Real.RoomSide?)winner, Now);

        public int Below(int limit) => random.Next(limit);
        public ulong NewMatchId() => ++matches;

        // ---- the window

        public LobbyRoom Room { get; private set; }
        public IReadOnlyList<string> Levels => Strengths;
        public long MsUntil(long serviceMs) => Math.Max(0, serviceMs - Now);
        public void Dispose() => IsDisposed = true;

        public void Update(long nowMs)
        {
            foreach (Action answer in answers.ToArray()) answer();
            answers.Clear();
            if (Status == RoomClientStatus.Online) Look();
        }

        private void Look()
        {
            Real.RoomAnswer now = Book.Look(new Real.PlayerId(Me), Now);
            Learn();
            if (now.Goodbye != Real.RoomGoodbye.None || now.Room != null) Goodbye = (RoomGoodbye)now.Goodbye;
            Room = now.Room == null ? null : Read(now.Room);
        }

        private void Learn()
        {
            foreach (string player in players)
                if (ViewOf(player) is Real.RoomView view) names[view.Seats[view.YourSeat].Guest] = player;
        }

        private LobbyRoom Read(Real.RoomView room) => new LobbyRoom
        {
            Code = room.Code, Revision = room.Revision, Phase = (RoomPhase)room.Phase, EndsAtMs = room.EndsAtMs, YourSeat = room.YourSeat, LeaderSeat = room.LeaderSeat,
            Seats = room.Seats.Select(s => new LobbySeat
            {
                Seat = s.Seat, Kind = (SeatKind)s.Kind, Guest = s.Guest, Name = NameOf(s.Guest), HasSaidYes = s.HasSaidYes, HasLocked = s.HasLocked, Hero = s.Hero, IsAway = s.IsAway,
            }).ToArray(),
            Swaps = room.Swaps.Select(s => new LobbySwap(s.FromSeat, s.ToSeat, s.EndsAtMs)).ToArray(),
            Note = (RoomNote)room.Note, NoteSeats = room.NoteSeats, MatchId = room.MatchId, Winner = (RoomSide?)room.Winner, LeaderPassesAtMs = room.LeaderPassesAtMs,
            TakenOut = room.TakenOut.Select(g => (g, NameOf(g))).ToArray(),
        };

        private string NameOf(int guest) => names.TryGetValue(guest, out string name) ? name : null;

        public IRoomPress Open(int level = -1)
        {
            OpenedWithLevel = level;
            return Answer(() => Book.Open(new Real.PlayerId(Me), Guid.NewGuid(), Now));
        }

        public IRoomPress Join(string code) => Answer(() => Book.Join(new Real.PlayerId(Me), Guid.NewGuid(), code, Now));

        public IRoomPress Do(RoomAction action, int seat = -1, string hero = null, int guest = 0)
        {
            long seen = Room?.Revision ?? 0;
            return Answer(() => Book.Do(new Real.PlayerId(Me), new Real.RoomRequest(Guid.NewGuid(), seen, (Real.RoomAction)action, seat, hero, guest, ++previews), Now));
        }

        private long previews;

        private Press Answer(Func<Real.RoomAnswer> ask)
        {
            var press = new Press();
            var bent = NextAnswer;
            NextAnswer = null;
            answers.Add(() =>
            {
                if (bent != null) (press.Problem, press.Outcome) = bent.Value;
                else press.Outcome = (RoomOutcome)ask().Outcome;
                press.IsDone = true;
            });
            return press;
        }

        public IMatchPassWish AskForPass(ulong matchId)
        {
            var wish = new Wish();
            PassesAsked++;
            answers.Add(() =>
            {
                wish.IsDone = true;
                wish.Problem = NoPass;
                if (NoPass != RoomProblem.None) return;
                byte[] token = Enumerable.Range(0, 32).Select(i => (byte)(161 + i + 7 * Passes.Count)).ToArray();
                wish.Pass = new MatchPass("127.0.0.1", 47777, matchId, Room.YourSeat, token);
                Passes.Add(wish.Pass);
            });
            return wish;
        }

        private sealed class Press : IRoomPress
        {
            public bool IsDone { get; set; }
            public RoomProblem Problem { get; set; }
            public RoomOutcome? Outcome { get; set; }
        }

        private sealed class Wish : IMatchPassWish
        {
            public bool IsDone { get; set; }
            public RoomProblem Problem { get; set; }
            public MatchPass Pass { get; set; }
        }
    }
}
