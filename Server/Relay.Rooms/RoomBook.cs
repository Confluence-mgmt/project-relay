using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace Relay.Rooms
{
    /// <summary>
    /// All rooms, and the only way into them. It is rules and nothing else: the time comes with every call, chance comes from outside, and nothing is
    /// stored. Whoever uses it says who is asking, and calls it from one place at a time.
    /// </summary>
    public sealed class RoomBook
    {
        /// <summary>No vowels, so no words, and nothing that looks like something else: no 0 and O, 1, I and L, 2 and Z, 5 and S, 8 and B.</summary>
        public const string CodeLetters = "CDFGHJKMNPQRTVWXY34679";

        public const int CodeLength = 6;

        /// <summary>Nobody sends more presses than that before the first one is answered.</summary>
        private const int RememberedRequests = 32;

        private const int MostWrongCodes = 10;
        private const long WrongCodesMs = 60_000, ForgetMs = 3_600_000;

        /// <summary>What is known of someone who has asked for anything.</summary>
        private sealed class Visitor
        {
            public Room? Room;
            public RoomGoodbye Goodbye;
            public long HeardAt, WrongSince;
            public int WrongCodes;
            public readonly Memory Presses = new Memory(), Previews = new Memory(); // apart, because there can be many previews and they are harmless
        }

        private sealed class Memory
        {
            private readonly Dictionary<Guid, (object Request, RoomOutcome Outcome)> _known = new();
            private readonly Queue<Guid> _order = new();

            public bool Knows(Guid id, out (object Request, RoomOutcome Outcome) known) => _known.TryGetValue(id, out known);

            public void Keep(Guid id, object request, RoomOutcome outcome)
            {
                _known.Add(id, (request, outcome));
                _order.Enqueue(id);
                if (_order.Count > RememberedRequests) _known.Remove(_order.Dequeue());
            }
        }

        // What comes in besides a press in a room, so that its ID can be compared too.
        private sealed record Opening;
        private sealed record Joining(string Code);

        private readonly RoomSettings _settings;
        private readonly IRoomChance _chance;
        private readonly Dictionary<string, Room> _rooms = new();
        private readonly Dictionary<string, long> _resting = new(); // codes of closed rooms, and until when
        private readonly Dictionary<PlayerId, Visitor> _visitors = new();
        private long _now;

        public RoomBook(RoomSettings settings, IRoomChance chance)
        {
            if (settings.Heroes.Count < 3 || settings.Heroes.Select(h => h.Id).Distinct().Count() < settings.Heroes.Count)
                throw new ArgumentException("A side needs three different heroes.", nameof(settings));
            if (!settings.BotLevels.Contains(settings.BotLevel)) throw new ArgumentException($"Bots are {string.Join(", ", settings.BotLevels)}.", nameof(settings));
            (_settings, _chance) = (settings, chance);
        }

        public int RoomCount => _rooms.Count;

        public bool IsInRoom(PlayerId player) => _visitors.TryGetValue(player, out var visitor) && visitor.Room != null;

        /// <summary>Lets time pass for all rooms. Not needed for what a player sees, only so that empty rooms go and match servers hear of an end.</summary>
        public void Advance(long nowMs)
        {
            _now = Math.Max(_now, nowMs);
            foreach (var room in _rooms.Values.ToArray()) Bring(room);
            foreach (var (code, until) in _resting.ToArray())
                if (until <= _now) _resting.Remove(code);
            foreach (var (player, visitor) in _visitors.ToArray())
                if (visitor.Room == null && visitor.HeardAt + ForgetMs <= _now) _visitors.Remove(player);
        }

        // ---- players

        /// <summary>A new room with him as its leader, in the first seat.</summary>
        public RoomAnswer Open(PlayerId player, Guid request, long nowMs) => Once(player, request, new Opening(), nowMs, visitor =>
        {
            if (visitor.Room != null) return RoomOutcome.InAnotherRoom;
            var room = new Room(NewCode(), _settings, _chance, _now, SayGoodbye);
            _rooms.Add(room.Code, room);
            return Enter(visitor, room, player);
        });

        /// <summary>With the code from a friend, written in any way. It also brings him back into the match he has left.</summary>
        public RoomAnswer Join(PlayerId player, Guid request, string code, long nowMs) => Once(player, request, new Joining(code), nowMs, visitor =>
        {
            if (visitor.WrongSince + WrongCodesMs <= _now) visitor.WrongCodes = 0;
            if (visitor.WrongCodes >= MostWrongCodes) return RoomOutcome.TooManyTries;
            if (!_rooms.TryGetValue(Clean(code), out var room) || !Bring(room))
            {
                if (visitor.WrongCodes++ == 0) visitor.WrongSince = _now;
                return RoomOutcome.NoSuchCode;
            }
            return visitor.Room != null && visitor.Room != room ? RoomOutcome.InAnotherRoom : Enter(visitor, room, player);
        });

        public RoomAnswer Do(PlayerId player, RoomRequest request, long nowMs) =>
            Once(player, request.Id, request, nowMs, visitor => visitor.Room?.Do(player, request) ?? RoomOutcome.NotInARoom);

        /// <summary>The room as it is now. A client asks this again and again, and whoever stops asking is gone after a while.</summary>
        public RoomAnswer Look(PlayerId player, long nowMs)
        {
            var visitor = Meet(player, nowMs);
            return AnswerTo(player, visitor, RoomOutcome.Done);
        }

        /// <summary>The same for a test, without being heard of.</summary>
        internal RoomView? Glimpse(PlayerId player) => _visitors.TryGetValue(player, out var visitor) ? visitor.Room?.ViewFor(player) : null;

        // ---- the service itself, never a player

        /// <summary>The matches that have to be started, or that run.</summary>
        public IReadOnlyList<MatchPlan> Matches => _rooms.Values.Select(r => r.Plan).OfType<MatchPlan>().ToArray();

        /// <summary>This player is connected and has everything loaded.</summary>
        /// <returns>False when nobody waits for that any more, for this and the next two.</returns>
        public bool Loaded(ulong matchId, PlayerId player, long nowMs) => RoomOf(matchId, nowMs)?.Loaded(player) == true;

        /// <summary>He was, and is gone again before the match has begun.</summary>
        public bool NotLoaded(ulong matchId, PlayerId player, long nowMs) => RoomOf(matchId, nowMs)?.NotLoaded(player) == true;

        /// <param name="winner">Null for a draw.</param>
        public bool Ended(ulong matchId, RoomSide? winner, long nowMs) => RoomOf(matchId, nowMs) is Room room && Then(room, room.Ended(winner));

        /// <summary>It never started, or broke off. Nobody has won, and the room is open again.</summary>
        public bool Void(ulong matchId, long nowMs) => RoomOf(matchId, nowMs) is Room room && Then(room, room.Void());

        // ----

        private Room? RoomOf(ulong matchId, long nowMs)
        {
            _now = Math.Max(_now, nowMs);
            var room = _rooms.Values.FirstOrDefault(r => r.MatchId == matchId);
            return room != null && Bring(room) && room.MatchId == matchId ? room : null;
        }

        private bool Then(Room room, bool done)
        {
            Bring(room);
            return done;
        }

        /// <summary>Brings a room to this moment, and takes it off the list when nobody is left.</summary>
        private bool Bring(Room room)
        {
            room.Advance(_now);
            if (!room.IsClosed) return true;
            if (_rooms.Remove(room.Code)) _resting[room.Code] = _now + _settings.CodeRestMs;
            return false;
        }

        private Visitor Meet(PlayerId player, long nowMs)
        {
            _now = Math.Max(_now, nowMs);
            if (!_visitors.TryGetValue(player, out var visitor)) _visitors.Add(player, visitor = new Visitor());
            visitor.HeardAt = _now;
            if (visitor.Room is Room room)
            {
                Bring(room); // first what was due, and that can be his goodbye
                room.HeardOf(player);
            }
            return visitor;
        }

        /// <summary>
        /// The same press twice is one press: the second gets the answer of the first, with the room as it is by now. An ID that is long forgotten
        /// does no harm either, because the revision in it is old by then.
        /// </summary>
        private RoomAnswer Once(PlayerId player, Guid id, object request, long nowMs, Func<Visitor, RoomOutcome> what)
        {
            var visitor = Meet(player, nowMs);
            if (visitor.Presses.Knows(id, out var known) || visitor.Previews.Knows(id, out known)) return AnswerTo(player, visitor, known.Request.Equals(request) ? known.Outcome : RoomOutcome.IdUsedTwice);
            var room = visitor.Room;
            var outcome = what(visitor);
            if (room != null) Bring(room);
            (request is RoomRequest { Action: RoomAction.PreviewHero } ? visitor.Previews : visitor.Presses).Keep(id, request, outcome);
            return AnswerTo(player, visitor, outcome);
        }

        private static RoomAnswer AnswerTo(PlayerId player, Visitor visitor, RoomOutcome outcome) =>
            new RoomAnswer(outcome, visitor.Room?.ViewFor(player), visitor.Room == null ? visitor.Goodbye : RoomGoodbye.None);

        private static RoomOutcome Enter(Visitor visitor, Room room, PlayerId player)
        {
            var outcome = room.Join(player);
            if (outcome == RoomOutcome.Done) (visitor.Room, visitor.Goodbye) = (room, RoomGoodbye.None);
            return outcome;
        }

        private void SayGoodbye(PlayerId player, RoomGoodbye why)
        {
            var visitor = _visitors[player];
            (visitor.Room, visitor.Goodbye) = (null, why);
        }

        private string NewCode()
        {
            while (true)
            {
                var code = new StringBuilder(CodeLength);
                for (int i = 0; i < CodeLength; i++) code.Append(CodeLetters[_chance.Below(CodeLetters.Length)]);
                string made = code.ToString();
                if (!_rooms.ContainsKey(made) && !(_resting.TryGetValue(made, out long until) && until > _now)) return made;
            }
        }

        /// <summary>Small letters, blanks and dashes are fine.</summary>
        private static string Clean(string code)
        {
            // Nobody types this much. Do not even look at it.
            if (code.Length > 4 * CodeLength) return "";
            return new string(code.Where(char.IsLetterOrDigit).Select(char.ToUpperInvariant).ToArray());
        }
    }
}
