using System;
using System.Collections.Generic;
using System.Linq;

namespace Relay.Rooms
{
    /// <summary>
    /// One room (SPEC section 39). It knows no clock: every call first brings it to the moment it is told, and whatever was due on the way happens at
    /// its own time. So it does not matter how often anyone asks.
    /// </summary>
    internal sealed class Room
    {
        public const int SeatCount = 6;
        private const int SideSeats = 3;

        /// <summary>
        /// After the picks the revision is this much higher than before them, however many there were. Otherwise it would tell how often the
        /// other side has tried something. Nobody presses that often in 35 seconds, and who does is stopped before.
        /// </summary>
        private const long PickRevisions = 1_000_000;

        private sealed class Guest
        {
            public required PlayerId Id;
            public required int Number, Rank; // the lower the rank, the longer he has been here
            public required long Since, SeatSince; // the revisions with which he came, last time, and to this seat
            public long HeardAt, MovesAgainAt;
            public bool IsAway;
            public readonly Dictionary<int, long> RefusedUntil = new(); // by the number of whom he asked
        }

        private sealed class Seat
        {
            public Guest? Guest;
            public bool IsBot, HasSaidYes, HasLocked, IsLoaded;
            public string? Hero;
            public long PreviewOrder = -1;
            public bool IsEmpty => Guest == null && !IsBot;

            public void Forget() => (HasSaidYes, HasLocked, IsLoaded, Hero, PreviewOrder) = (false, false, false, null, -1);
        }

        private sealed record Swap(Guest From, Guest To, long EndsAt, long Revision);

        private readonly RoomSettings _settings;
        private readonly IRoomChance _chance;
        private readonly Action<PlayerId, RoomGoodbye> _goodbye;
        private readonly Seat[] _seats = Enumerable.Range(0, SeatCount).Select(_ => new Seat()).ToArray();
        private readonly List<Swap> _swaps = new List<Swap>();

        // What the west and the east have seen of changes. They differ only while heroes are picked: a side may not even notice that the other one is trying some.
        private readonly long[] _revision = { 0, 0 };
        private long _peopleSince, _phaseSince, _doorSince; // the last revision with other people or bots, that with which the phase began, and that of the last change of who may come in
        private long _now, _pressedAt, _leaderPressedAt;
        private bool _isLeaderWarned;
        private long? _endsAt;
        private int _ranks;
        private readonly Dictionary<PlayerId, int> _numbers = new();
        private readonly HashSet<PlayerId> _takenOut = new();
        private Guest? _leader;
        private Guest? _sleeper; // who should lead, while another one does it because he did nothing for too long
        private RoomNote _note;
        private int[] _noteSeats = Array.Empty<int>();
        private RoomSide? _winner;
        private string _botLevel;

        public Room(string code, RoomSettings settings, IRoomChance chance, long nowMs, Action<PlayerId, RoomGoodbye> goodbye)
        {
            (Code, _settings, _chance, _now, _pressedAt, _leaderPressedAt, _goodbye) = (code, settings, chance, nowMs, nowMs, nowMs, goodbye);
            _botLevel = settings.BotLevel;
        }

        public string Code { get; }
        public RoomPhase Phase { get; private set; }
        public ulong? MatchId { get; private set; }

        /// <summary>Nobody is left in it. It never opens again.</summary>
        public bool IsClosed { get; private set; }

        // ---- time

        /// <summary>When something happens by itself next.</summary>
        private long NextAt()
        {
            long next = _endsAt ?? long.MaxValue;
            foreach (var swap in _swaps) next = Math.Min(next, swap.EndsAt);
            if (Phase == RoomPhase.Open)
            {
                next = Math.Min(next, _pressedAt + _settings.IdleMs);
                if (LeadsOthers) next = Math.Min(next, _leaderPressedAt + _settings.LeaderIdleMs - (_isLeaderWarned ? 0 : _settings.LeaderWarningMs));
            }
            if (Phase is RoomPhase.Open or RoomPhase.Results)
                foreach (var guest in Guests()) next = Math.Min(next, guest.HeardAt + _settings.SilenceMs);
            return next;
        }

        public void Advance(long nowMs)
        {
            while (!IsClosed && NextAt() is long at && at <= nowMs)
            {
                _now = Math.Max(_now, at);
                Due();
            }
            _now = Math.Max(_now, nowMs);
        }

        private void Due()
        {
            if (_swaps.RemoveAll(s => s.EndsAt <= _now) > 0) Changed();
            if (Phase is RoomPhase.Open or RoomPhase.Results)
            {
                var silent = Guests().Where(g => g.HeardAt + _settings.SilenceMs <= _now).ToArray();
                foreach (var guest in silent) GoodbyeTo(guest, RoomGoodbye.NotHeardOf);
                if (silent.Length > 0) return;
            }
            if (Phase == RoomPhase.Open && LeadsOthers && _leaderPressedAt + _settings.LeaderIdleMs - _settings.LeaderWarningMs <= _now)
            {
                if (_leaderPressedAt + _settings.LeaderIdleMs <= _now) PassLeadership();
                else if (!_isLeaderWarned)
                {
                    _isLeaderWarned = true;
                    Changed();
                }
            }
            if (Phase == RoomPhase.Open && _pressedAt + _settings.IdleMs <= _now)
            {
                foreach (var guest in Guests().ToArray()) GoodbyeTo(guest, RoomGoodbye.RoomExpired);
                return;
            }
            if (!(_endsAt <= _now)) return;
            switch (Phase)
            {
                case RoomPhase.ReadyCheck:
                    OpenAgain(RoomNote.NotAllReady, seat => !seat.HasSaidYes);
                    break;
                case RoomPhase.Picking:
                    StartLoading();
                    break;
                case RoomPhase.Loading:
                    OpenAgain(RoomNote.NotAllLoaded, seat => !seat.IsLoaded);
                    break;
                case RoomPhase.Playing:
                    OpenAgain(RoomNote.MatchWasVoid);
                    break;
                case RoomPhase.Results:
                    foreach (var guest in Guests().Where(g => !SeatOf(g).HasSaidYes).ToArray()) GoodbyeTo(guest, RoomGoodbye.DidNotStay);
                    if (Phase == RoomPhase.Results && !IsClosed) OpenAgain(RoomNote.None);
                    break;
            }
        }

        // ---- people

        private bool LeadsOthers => Guests().Skip(1).Any();

        /// <summary>To the next one after him, and after the last to the first. So it comes round to whoever is really there.</summary>
        private void PassLeadership()
        {
            _sleeper ??= _leader;
            _leader = Guests().Where(g => g != _leader).OrderBy(g => g.Rank < _leader!.Rank).ThenBy(g => g.Rank).First();
            if (_leader == _sleeper) _sleeper = null;
            LeaderPressed();
            Changed();
        }

        /// <summary>It was only lent. He is back.</summary>
        private void Wakes()
        {
            (_leader, _sleeper) = (_sleeper, null);
            LeaderPressed();
            Changed();
        }

        private void LeaderPressed()
        {
            _leaderPressedAt = _now;
            if (!_isLeaderWarned) return;
            _isLeaderWarned = false;
            Changed();
        }

        public bool IsMember(PlayerId player) => Find(player) != null;

        /// <summary>He is there and watching.</summary>
        public void HeardOf(PlayerId player)
        {
            if (Find(player) is Guest guest) guest.HeardAt = _now;
        }

        public RoomOutcome Join(PlayerId player)
        {
            if (Find(player) is Guest known)
            {
                // Back into the match he has left.
                if (known.IsAway) IsBack(known);
                return RoomOutcome.Done;
            }
            if (_takenOut.Contains(player)) return RoomOutcome.LeaderSaidNo;
            if (Phase is RoomPhase.Loading or RoomPhase.Playing) return RoomOutcome.MatchIsRunning;
            if (!Array.Exists(_seats, s => s.Guest == null)) return RoomOutcome.RoomIsFull;
            if (Phase is not (RoomPhase.Open or RoomPhase.ReadyCheck)) return RoomOutcome.NotNow;
            // With bots in it a friend can still come during the check. The others have not said yes to him, so it is off.
            if (Phase == RoomPhase.ReadyCheck) OpenAgain(RoomNote.SomeoneJoined);
            // A friend goes before a bot.
            var seat = Array.Find(_seats, s => s.IsEmpty) ?? Array.Find(_seats, s => s.IsBot)!;
            var note = _note;
            seat.IsBot = false;
            long since = PeopleChanged();
            if (!_numbers.TryGetValue(player, out int number)) _numbers.Add(player, number = _numbers.Count + 1);
            seat.Guest = new Guest { Id = player, Number = number, Rank = ++_ranks, Since = since, SeatSince = since, HeardAt = _now };
            _leader ??= seat.Guest;
            if (note == RoomNote.SomeoneJoined) (_note, _noteSeats) = (note, new[] { Array.IndexOf(_seats, seat) });
            if (Guests().Count() == 2) LeaderPressed(); // until now he had nobody to wait for him
            _pressedAt = _now;
            return RoomOutcome.Done;
        }

        /// <summary>Into the match. What he pressed before he left it is over, or a late "leave" would send him away again.</summary>
        private void IsBack(Guest guest)
        {
            guest.IsAway = false;
            guest.Since = Changed();
        }

        private Guest? Find(PlayerId player) => Array.Find(_seats, s => s.Guest?.Id == player)?.Guest;
        private Seat SeatOf(Guest guest) => _seats[IndexOf(guest)];
        private int IndexOf(Guest guest) => Array.FindIndex(_seats, s => s.Guest == guest);
        private IEnumerable<Guest> Guests() => _seats.Select(s => s.Guest).OfType<Guest>();
        private static RoomSide SideOf(int seat) => seat < SideSeats ? RoomSide.West : RoomSide.East;
        private static RoomRole RoleOf(int seat) => (RoomRole)(seat % SideSeats);

        /// <summary>Takes him out, whatever is going on. Whoever has been here longest leads then.</summary>
        private void GoodbyeTo(Guest guest, RoomGoodbye why)
        {
            var seat = SeatOf(guest);
            int index = IndexOf(guest);
            seat.Guest = null;
            seat.Forget();
            _swaps.RemoveAll(s => s.From == guest || s.To == guest);
            if (_sleeper == guest) _sleeper = null;
            if (_leader == guest) (_leader, _sleeper, _leaderPressedAt, _isLeaderWarned) = (_sleeper ?? Guests().MinBy(g => g.Rank), null, _now, false);
            _goodbye(guest.Id, why);
            if (_leader == null)
            {
                IsClosed = true;
                return;
            }
            if (!LeadsOthers) _isLeaderWarned = false;
            PeopleChanged();
            if (Phase is RoomPhase.ReadyCheck or RoomPhase.Picking or RoomPhase.Loading)
            {
                OpenAgain(RoomNote.SomeoneLeft);
                _noteSeats = new[] { index };
            }
            else if (Phase == RoomPhase.Results) OpenIfAllStay();
        }

        // ---- requests

        public RoomOutcome Do(PlayerId player, RoomRequest request)
        {
            if (Find(player) is not Guest me) return RoomOutcome.NotInARoom;
            if (!Enum.IsDefined(request.Action)) return RoomOutcome.NoSuchAction;
            // Before the revision is compared: what he sees changes with this, but not what he meant.
            if (me == _sleeper && request.Action != RoomAction.Leave) Wakes();
            else if (me == _leader && Phase == RoomPhase.Open) LeaderPressed();
            var outcome = Do(me, request);
            if (outcome == RoomOutcome.Done) _pressedAt = _now;
            return outcome;
        }

        private RoomOutcome Do(Guest me, RoomRequest request)
        {
            int mine = IndexOf(me);
            long current = _revision[(int)SideOf(mine)];
            var asker = request.Action is RoomAction.AcceptSwap or RoomAction.RefuseSwap ? _swaps.Find(s => s.To == me && IndexOf(s.From) == request.Seat) : null;

            // A press is late only if what it is about has changed since. Six people press yes within the same second, and none of them makes the others wait.
            long since = request.Action switch
            {
                RoomAction.Leave => me.Since,
                RoomAction.AcceptSwap or RoomAction.RefuseSwap => asker?.Revision ?? current,
                RoomAction.TakeSeat => Math.Max(me.SeatSince, _phaseSince),
                RoomAction.AskSwap => Math.Max(Math.Max(me.SeatSince, GuestAt(request.Seat)?.SeatSince ?? 0), _phaseSince),
                // Whoever hops from seat to seat may not keep the leader from starting. Who and how many they are is what he has seen.
                RoomAction.AddBot or RoomAction.FillWithBots or RoomAction.ClearSeat or RoomAction.StartCheck => Math.Max(_peopleSince, _phaseSince),
                // They name a person, and that stays right wherever he sits. Only who may come in has to be as he saw it.
                RoomAction.TakeOut or RoomAction.LetBackIn => _doorSince,
                RoomAction.StillHere => 0,
                _ => _phaseSince,
            };
            if (request.Expects < since || request.Expects > current) return RoomOutcome.Outdated;

            bool isOpen = Phase == RoomPhase.Open;
            var seat = _seats[mine];
            Seat? other = request.Seat is >= 0 and < SeatCount ? _seats[request.Seat] : null;
            switch (request.Action)
            {
                case RoomAction.TakeSeat:
                    if (!isOpen) return RoomOutcome.NotNow;
                    if (other == null) return RoomOutcome.NobodyThere;
                    if (other.Guest != null) return other == seat ? RoomOutcome.Done : RoomOutcome.SeatIsTaken;
                    if (!MayMove(me)) return RoomOutcome.TooSoon;
                    Exchange(seat, other);
                    return RoomOutcome.Done;

                case RoomAction.AskSwap:
                    if (!isOpen) return RoomOutcome.NotNow;
                    if (other?.Guest is not Guest them || them == me) return RoomOutcome.NobodyThere;
                    if (_swaps.Exists(s => s.From == them && s.To == me)) Exchange(seat, other);
                    else
                    {
                        if (me.RefusedUntil.TryGetValue(them.Number, out long until) && _now < until || !MayMove(me)) return RoomOutcome.TooSoon;
                        _swaps.RemoveAll(s => s.From == me);
                        _swaps.Add(new Swap(me, them, _now + _settings.SwapMs, Changed()));
                    }
                    return RoomOutcome.Done;

                case RoomAction.AcceptSwap:
                    if (asker == null || !isOpen) return RoomOutcome.NobodyThere;
                    Exchange(seat, SeatOf(asker.From));
                    return RoomOutcome.Done;

                case RoomAction.RefuseSwap:
                    if (asker == null) return RoomOutcome.NobodyThere;
                    _swaps.Remove(asker);
                    asker.From.RefusedUntil[me.Number] = _now + _settings.RefusedPauseMs;
                    Changed();
                    return RoomOutcome.Done;

                case >= RoomAction.AddBot and <= RoomAction.StillHere when me != _leader:
                    return RoomOutcome.OnlyTheLeader;

                case >= RoomAction.AddBot and <= RoomAction.StillHere when !isOpen:
                    return RoomOutcome.NotNow;

                case RoomAction.StillHere:
                    return RoomOutcome.Done;

                case RoomAction.AddBot:
                    if (other == null) return RoomOutcome.NobodyThere;
                    if (!other.IsEmpty) return RoomOutcome.SeatIsTaken;
                    other.IsBot = true;
                    PeopleChanged();
                    return RoomOutcome.Done;

                case RoomAction.FillWithBots:
                    foreach (var empty in _seats.Where(s => s.IsEmpty)) empty.IsBot = true;
                    PeopleChanged();
                    return RoomOutcome.Done;

                case RoomAction.ClearSeat:
                    if (other == null || other.IsEmpty) return RoomOutcome.NobodyThere;
                    if (!other.IsBot) return RoomOutcome.SeatIsTaken;
                    other.IsBot = false;
                    PeopleChanged();
                    return RoomOutcome.Done;

                case RoomAction.SetBotLevel:
                    if (request.BotLevel == null || !_settings.BotLevels.Contains(request.BotLevel)) return RoomOutcome.NoSuchBotLevel;
                    if (_botLevel == request.BotLevel) return RoomOutcome.Done;
                    _botLevel = request.BotLevel;
                    Changed();
                    return RoomOutcome.Done;

                case RoomAction.TakeOut:
                    if (request.Guest == me.Number || PlayerWith(request.Guest) is not PlayerId gone) return RoomOutcome.NobodyThere;
                    if (_sleeper?.Id == gone) return RoomOutcome.NotNow; // it is his room
                    if (_takenOut.Add(gone)) _doorSince = Changed();
                    if (Find(gone) is Guest there) GoodbyeTo(there, RoomGoodbye.Removed);
                    return RoomOutcome.Done;

                case RoomAction.LetBackIn:
                    if (PlayerWith(request.Guest) is not PlayerId back || !_takenOut.Remove(back)) return RoomOutcome.NobodyThere;
                    _doorSince = Changed();
                    return RoomOutcome.Done;

                case RoomAction.StartCheck:
                    if (Array.Exists(_seats, s => s.IsEmpty)) return RoomOutcome.SeatsAreEmpty;
                    foreach (var each in _seats) each.Forget();
                    Enter(RoomPhase.ReadyCheck, _settings.ReadyCheckMs);
                    goto case RoomAction.Accept;

                case RoomAction.Accept:
                    if (Phase != RoomPhase.ReadyCheck) return RoomOutcome.NotNow;
                    if (seat.HasSaidYes) return RoomOutcome.Done;
                    seat.HasSaidYes = true;
                    Changed();
                    if (Array.TrueForAll(_seats, s => s.IsBot || s.HasSaidYes)) Enter(RoomPhase.Picking, _settings.PickMs);
                    return RoomOutcome.Done;

                case RoomAction.Decline:
                    if (Phase != RoomPhase.ReadyCheck) return RoomOutcome.NotNow;
                    OpenAgain(RoomNote.Declined, s => s == seat);
                    return RoomOutcome.Done;

                case RoomAction.PreviewHero:
                case RoomAction.LockHero:
                    if (Phase != RoomPhase.Picking || seat.HasLocked) return RoomOutcome.NotNow;
                    if (request.Hero == null || !_settings.Heroes.Any(h => h.Id == request.Hero)) return RoomOutcome.NoSuchHero;
                    if (IsLockedBySide(mine, request.Hero)) return RoomOutcome.HeroIsTaken;
                    if (request.Action == RoomAction.PreviewHero)
                    {
                        if (request.Order <= seat.PreviewOrder) return RoomOutcome.Outdated;
                        if (current - _phaseSince > PickRevisions / 2) return RoomOutcome.TooSoon;
                        (seat.Hero, seat.PreviewOrder) = (request.Hero, request.Order);
                        ChangedFor(SideOf(mine));
                        return RoomOutcome.Done;
                    }
                    seat.Hero = request.Hero;
                    Lock(mine);
                    return RoomOutcome.Done;

                case RoomAction.PlayAgain:
                    if (Phase != RoomPhase.Results) return RoomOutcome.NotNow;
                    if (seat.HasSaidYes) return RoomOutcome.Done;
                    seat.HasSaidYes = true;
                    Changed();
                    OpenIfAllStay();
                    return RoomOutcome.Done;

                case RoomAction.Leave:
                    if (Phase == RoomPhase.Playing) (me.IsAway, _) = (true, Changed());
                    else GoodbyeTo(me, RoomGoodbye.Left);
                    return RoomOutcome.Done;

                default: throw new ArgumentOutOfRangeException(nameof(request));
            }
        }

        /// <summary>Two seats with whoever sits there. Open questions of both are over.</summary>
        private void Exchange(Seat a, Seat b)
        {
            (a.Guest, a.IsBot, b.Guest, b.IsBot) = (b.Guest, b.IsBot, a.Guest, a.IsBot);
            var moved = new[] { a.Guest, b.Guest }.OfType<Guest>().ToArray();
            _swaps.RemoveAll(s => moved.Contains(s.From) || moved.Contains(s.To));
            (_note, _noteSeats) = (RoomNote.None, Array.Empty<int>());
            long since = Changed();
            foreach (var guest in moved) guest.SeatSince = since;
        }

        private bool MayMove(Guest guest)
        {
            if (_now < guest.MovesAgainAt) return false;
            guest.MovesAgainAt = _now + _settings.MovePauseMs;
            return true;
        }

        private Guest? GuestAt(int seat) => seat is >= 0 and < SeatCount ? _seats[seat].Guest : null;

        private PlayerId? PlayerWith(int number)
        {
            foreach (var (player, known) in _numbers)
                if (known == number) return player;
            return null;
        }

        // ---- heroes

        private IEnumerable<int> SameSide(int seat) => Enumerable.Range((int)SideOf(seat) * SideSeats, SideSeats);
        private bool IsLockedBySide(int seat, string hero) => SameSide(seat).Any(i => _seats[i].HasLocked && _seats[i].Hero == hero);

        private void Lock(int seat)
        {
            _seats[seat].HasLocked = true;
            // Whoever only looked at it has to look for another.
            foreach (int i in SameSide(seat))
                if (!_seats[i].HasLocked && _seats[i].Hero == _seats[seat].Hero) _seats[i].Hero = null;
            Changed();
            if (Array.TrueForAll(_seats, s => s.IsBot || s.HasLocked)) StartLoading();
        }

        /// <summary>
        /// Whoever has not locked gets what he was looking at. Then the rest get a free hero: people before bots, by seat, one that is recommended for it if
        /// there is one, and otherwise the first on the list.
        /// </summary>
        private void StartLoading()
        {
            for (int i = 0; i < SeatCount; i++)
                if (!_seats[i].HasLocked && _seats[i].Hero is string looked) Take(i, looked);
            foreach (int i in Enumerable.Range(0, SeatCount).OrderBy(i => _seats[i].IsBot))
                if (!_seats[i].HasLocked) Take(i, _settings.Heroes.Where(h => !IsLockedBySide(i, h.Id)).OrderBy(h => h.Role != RoleOf(i)).First().Id);

            MatchId = _chance.NewMatchId();
            _winner = null;
            Enter(RoomPhase.Loading, _settings.LoadMs);

            void Take(int seat, string hero)
            {
                if (IsLockedBySide(seat, hero)) return;
                (_seats[seat].Hero, _seats[seat].HasLocked) = (hero, true);
            }
        }

        public MatchPlan? Plan => Phase is RoomPhase.Loading or RoomPhase.Playing
            ? new MatchPlan(MatchId!.Value, _seats.Select((s, i) => new PlannedSeat(i, s.Guest?.Id, s.Hero!)).ToArray(), _leader!.Id, _botLevel)
            : null;

        // ---- what the match server says

        public bool Loaded(PlayerId player)
        {
            if (Phase == RoomPhase.Playing)
            {
                if (Find(player) is not Guest again) return false;
                if (again.IsAway) IsBack(again); // he plays, whatever way he came
                return true;
            }
            if (Phase != RoomPhase.Loading || Find(player) is not Guest guest) return false;
            if (SeatOf(guest).IsLoaded) return true;
            SeatOf(guest).IsLoaded = true;
            Changed();
            if (Array.TrueForAll(_seats, s => s.IsBot || s.IsLoaded)) Enter(RoomPhase.Playing, _settings.LongestMatchMs);
            return true;
        }

        /// <summary>He has lost his seat again before it began. So he is one of those for whom the others wait.</summary>
        public bool NotLoaded(PlayerId player)
        {
            if (Phase != RoomPhase.Loading || Find(player) is not Guest guest) return false;
            if (!SeatOf(guest).IsLoaded) return true;
            SeatOf(guest).IsLoaded = false;
            Changed();
            return true;
        }

        public bool Ended(RoomSide? winner)
        {
            // Told twice, it has to be the same.
            if (Phase is RoomPhase.Results or RoomPhase.Open && MatchId.HasValue) return _winner == winner;
            if (Phase != RoomPhase.Playing) return false;
            _winner = winner;
            foreach (var guest in Guests()) guest.HeardAt = _now; // nobody had to be heard of during the match
            foreach (var seat in _seats) seat.HasSaidYes = false;
            Enter(RoomPhase.Results, _settings.ResultsMs);
            foreach (var guest in Guests().Where(g => g.IsAway).ToArray()) GoodbyeTo(guest, RoomGoodbye.Left);
            return true;
        }

        public bool Void()
        {
            if (Phase is not (RoomPhase.Loading or RoomPhase.Playing)) return false;
            OpenAgain(RoomNote.MatchWasVoid);
            return true;
        }

        // ---- phases and revisions

        private void OpenIfAllStay()
        {
            if (Array.TrueForAll(_seats, s => s.Guest == null || s.HasSaidYes)) OpenAgain(RoomNote.None);
        }

        /// <summary>Everyone keeps his seat. Nothing else of the match, or of the way there, is left but its result.</summary>
        private void OpenAgain(RoomNote note, Predicate<Seat>? who = null)
        {
            // Whoever has left the match is out now. This comes first, because it would wipe out the note.
            foreach (var guest in Guests().Where(g => g.IsAway).ToArray()) GoodbyeTo(guest, RoomGoodbye.Left);
            if (IsClosed) return;
            int[] seats = who == null ? Array.Empty<int>() : Enumerable.Range(0, SeatCount).Where(i => _seats[i].Guest != null && who(_seats[i])).ToArray();
            bool wasInMatch = Phase is RoomPhase.Loading or RoomPhase.Playing;
            if (Phase != RoomPhase.Results) MatchId = null;
            foreach (var seat in _seats) seat.Forget();
            Enter(RoomPhase.Open, null);
            (_note, _noteSeats) = (note, seats);
            if (!wasInMatch) return;
            foreach (var guest in Guests()) guest.HeardAt = _now; // who loads or plays may have been silent
        }

        private void Enter(RoomPhase phase, long? lastsMs)
        {
            if (Phase == RoomPhase.Picking) _revision[0] = _revision[1] = _phaseSince + PickRevisions - 1;
            Phase = phase;
            if (phase == RoomPhase.Open) (_pressedAt, _leaderPressedAt, _isLeaderWarned) = (_now, _now, false);
            _endsAt = _now + lastsMs;
            _swaps.Clear();
            (_note, _noteSeats) = (RoomNote.None, Array.Empty<int>());
            if (phase == RoomPhase.ReadyCheck) (MatchId, _winner) = (null, null);
            _phaseSince = Changed();
        }

        /// <summary>For everyone.</summary>
        private long Changed()
        {
            // Only while picking the two may be apart, and may not learn it.
            if (Phase == RoomPhase.Picking)
            {
                _revision[0]++;
                _revision[1]++;
            }
            else _revision[0] = _revision[1] = _revision[0] + 1;
            return _revision[0];
        }

        private void ChangedFor(RoomSide side) => _revision[(int)side]++;

        private long PeopleChanged()
        {
            (_note, _noteSeats) = (RoomNote.None, Array.Empty<int>());
            return _peopleSince = Changed();
        }

        // ---- what one player may see

        public RoomView? ViewFor(PlayerId player)
        {
            if (Find(player) is not Guest me) return null;
            int mine = IndexOf(me);
            var side = SideOf(mine);
            var seats = new SeatView[SeatCount];
            for (int i = 0; i < SeatCount; i++)
            {
                var seat = _seats[i];
                bool isHidden = Phase == RoomPhase.Picking && SideOf(i) != side;
                seats[i] = new SeatView(i, SideOf(i), RoleOf(i), seat.Guest != null ? SeatKind.Player : seat.IsBot ? SeatKind.Bot : SeatKind.Empty,
                    seat.Guest?.Number ?? 0, seat.HasSaidYes, seat.HasLocked, isHidden ? null : seat.Hero, seat.Guest?.IsAway == true);
            }
            var swaps = _swaps.Where(s => s.From == me || s.To == me).Select(s => new SwapView(IndexOf(s.From), IndexOf(s.To), s.EndsAt)).ToArray();
            return new RoomView(Code, _revision[(int)side], Phase, _endsAt, mine, IndexOf(_leader!), seats, swaps, _note, _noteSeats, MatchId, _winner,
                _isLeaderWarned ? _leaderPressedAt + _settings.LeaderIdleMs : null, me == _leader ? _takenOut.Select(p => _numbers[p]).Order().ToArray() : Array.Empty<int>(), _botLevel);
        }
    }
}
