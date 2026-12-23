using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Relay.Protocol;
using Relay.Rooms;

namespace Relay.Service
{
    /// <summary>What a player gets back for everything about rooms.</summary>
    /// <param name="Names">What the players are called whose numbers are in the room.</param>
    /// <param name="NowMs">The clock that all times in the room are on.</param>
    public sealed record RoomReply(RoomOutcome Outcome, RoomGoodbye Goodbye, RoomView? Room, IReadOnlyList<GuestName> Names, long NowMs);

    public sealed record GuestName(int Guest, string Name);

    public enum ConnectOutcome
    {
        Done,

        /// <summary>The match server is not ready yet. Ask again in a moment.</summary>
        Starting,

        /// <summary>No match with this number in which he plays. The same for one that never was and one of others.</summary>
        NoSuchMatch,
    }

    /// <param name="Token">For the join message of the match, as bytes in hexadecimal. It works once, for this seat, for <paramref name="LifeMs"/>.</param>
    public sealed record ConnectReply(ConnectOutcome Outcome, string? Host = null, int Port = 0, string? MatchId = null, int Seat = 0, string? Token = null, long LifeMs = 0);

    /// <param name="Outcome">Null while the match runs.</param>
    public sealed record ResultReply(string MatchId, MatchOutcome? Outcome, FinishReason? Reason, int Tick);

    /// <summary>
    /// Everything that the service knows, in memory: who is signed in, the rooms, the matches that run and their results. One lock guards all of it, because the
    /// rules of the rooms want one caller at a time. Nothing in the lock waits for anything.
    /// </summary>
    internal sealed class Lobby : IDisposable
    {
        private const int MostResults = 1000;

        private sealed record Player(PlayerId Id, string Name);

        private sealed class Session
        {
            public required Player Player;
            public required string Hash, Address;
            public required long Since;
            public long UsedAt;
        }

        private sealed class Running
        {
            public required MatchPlan Plan;
            public required long Since;
            public long HeardAt;
            public int Port;
            public IMatchServer? Server;
            public long? KillAt;       // it has a result and says goodbye
            public bool IsGone, IsWarned;
            public readonly Dictionary<string, TaskCompletionSource<bool>> Tickets = new(); // that it has not confirmed yet
            public bool IsReady => Port != 0 && Server != null && KillAt == null && !IsGone;
        }

        private sealed record Ended(MatchPlan Plan, MatchOutcome Outcome, FinishReason Reason, int Tick, long At);

        private sealed class RoomNames
        {
            public readonly Dictionary<int, string> ByGuest = new();
            public long TouchedAt;
        }

        private readonly ServiceSettings _settings;
        private readonly IMatchServers _servers;
        private readonly Action<string> _log;
        private readonly TimeProvider _time;
        private readonly RoomBook _book;
        private readonly RealChance _chance = new();
        private readonly string _salt = Secrets.New();
        private readonly object _lock = new();
        private readonly Dictionary<string, Session> _sessions = new(); // by the hash of the secret
        private readonly Dictionary<PlayerId, Session> _sessionOf = new();
        private readonly Dictionary<ulong, Running> _running = new();
        private readonly Dictionary<ulong, Ended> _results = new();
        private readonly List<(PlayerId Player, long At)> _starts = new(); // of match servers, the oldest first
        private readonly Dictionary<string, RoomNames> _names = new(); // by the code of the room
        private readonly Dictionary<string, TaskCompletionSource> _news = new(); // for whoever waits, by the code of his room
        private readonly long _began;
        private bool _isClosed;

        public Lobby(ServiceSettings settings, IMatchServers servers, Action<string> log, TimeProvider? time = null)
        {
            (_settings, _servers, _log, _time) = (settings, servers, log, time ?? TimeProvider.System);
            _began = _time.GetTimestamp();
            _book = new RoomBook(settings.Rooms, _chance);
        }

        private long Now => (long)_time.GetElapsedTime(_began).TotalMilliseconds;

        // ---- sessions

        /// <returns>The secret of the new session. Whoever signs in again ends the one before.</returns>
        public string SignIn(Identity who, string address)
        {
            // Always the same player for the same person, and no way back from the ID.
            var id = new PlayerId(Secrets.HashOf($"{_salt} {who.Subject}"));
            string name = PlayerName.Clean(who.Name), secret = Secrets.New();
            lock (_lock)
            {
                long now = Now;
                if (_sessionOf.TryGetValue(id, out var before)) End(before);
                var here = _sessions.Values.Where(s => s.Address == address).ToArray();
                if (here.Length >= _settings.SessionsPerAddress) End(here.MinBy(s => s.UsedAt)!);
                var session = new Session { Player = new Player(id, name.Length > 0 ? name : "Player"), Hash = Secrets.HashOf(secret), Address = address, Since = now, UsedAt = now };
                _sessions.Add(session.Hash, session);
                _sessionOf.Add(id, session);
            }
            return secret;
        }

        /// <summary>Whose session this is. Null for one that is over or never was.</summary>
        public PlayerId? WhoHas(string secret)
        {
            lock (_lock)
            {
                if (!_sessions.TryGetValue(Secrets.HashOf(secret), out var session)) return null;
                long now = Now;
                if (IsOver(session, now))
                {
                    End(session);
                    return null;
                }
                session.UsedAt = now;
                return session.Player.Id;
            }
        }

        private bool IsOver(Session session, long now) => session.UsedAt + _settings.IdleSession.TotalMilliseconds <= now || session.Since + _settings.LongestSession.TotalMilliseconds <= now;

        private void End(Session session)
        {
            _sessions.Remove(session.Hash);
            _sessionOf.Remove(session.Player.Id);
        }

        // ---- rooms

        /// <returns>Null when there are too many rooms.</returns>
        public RoomReply? Open(PlayerId player, Guid request)
        {
            lock (_lock) return _book.RoomCount >= _settings.MostRooms ? null : Act(player, now => _book.Open(player, request, now));
        }

        public RoomReply Join(PlayerId player, Guid request, string code)
        {
            lock (_lock) return Act(player, now => _book.Join(player, request, code, now));
        }

        public RoomReply Do(PlayerId player, RoomRequest request)
        {
            lock (_lock) return Act(player, now => _book.Do(player, request, now));
        }

        public RoomReply Look(PlayerId player)
        {
            lock (_lock) return Reply(player, _book.Look(player, Now));
        }

        /// <summary>The room, and a task that is done when something may have happened in it.</summary>
        public (RoomReply Reply, Task News) LookAndWait(PlayerId player)
        {
            lock (_lock)
            {
                var reply = Reply(player, _book.Look(player, Now));
                string code = reply.Room?.Code ?? "";
                if (!_news.TryGetValue(code, out var news)) _news.Add(code, news = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously));
                return (reply, news.Task);
            }
        }

        private RoomReply Act(PlayerId player, Func<long, RoomAnswer> what)
        {
            string? before = _book.Look(player, Now).Room?.Code;
            var answer = what(Now);
            Settle();
            foreach (string? code in new[] { before, answer.Room?.Code }.Distinct())
                if (code != null) Tell(code);
            return Reply(player, answer);
        }

        private RoomReply Reply(PlayerId player, RoomAnswer answer)
        {
            long now = Now;
            if (answer.Room is not RoomView room) return new RoomReply(answer.Outcome, answer.Goodbye, null, Array.Empty<GuestName>(), now);
            if (!_names.TryGetValue(room.Code, out var names)) _names.Add(room.Code, names = new RoomNames());
            names.TouchedAt = now;
            // The room only has numbers. Everyone who is in it was answered when he came, and so his name is known.
            if (_sessionOf.TryGetValue(player, out var session)) names.ByGuest[room.Seats[room.YourSeat].Guest] = session.Player.Name;
            var guests = room.Seats.Select(s => s.Guest).Concat(room.TakenOut).Where(g => g != 0 && names.ByGuest.ContainsKey(g)).Distinct();
            return new RoomReply(answer.Outcome, answer.Goodbye, room, guests.Select(g => new GuestName(g, names.ByGuest[g])).ToArray(), now);
        }

        private void Tell(string code)
        {
            if (_news.Remove(code, out var news)) news.TrySetResult();
        }

        // ---- matches, for a player

        /// <summary>A token for his seat. He may ask again at any time until the end: then the one before is over.</summary>
        public async Task<ConnectReply> ConnectAsync(PlayerId player, ulong matchId)
        {
            string token = Secrets.New(), hash = Secrets.HashOf(Convert.FromHexString(token));
            Task<bool> isKnown;
            Running match;
            int seat;
            lock (_lock)
            {
                if (!_running.TryGetValue(matchId, out match!) || match.KillAt != null || SeatIn(match.Plan, player) is not int his) return new ConnectReply(ConnectOutcome.NoSuchMatch);
                if (!match.IsReady) return new ConnectReply(ConnectOutcome.Starting);
                seat = his;
                var waiting = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
                match.Tickets.Add(hash, waiting);
                isKnown = waiting.Task;
                string name = _sessionOf.TryGetValue(player, out var session) ? session.Player.Name : "";
                match.Server!.Tell(new MatchLine(MatchWord.Ticket, Seat: seat, Name: name, Hash: hash, LifeMs: (long)_settings.TicketLife.TotalMilliseconds));
            }
            // Only when the match server has it. Else the player could be there first.
            bool isDone = await Task.WhenAny(isKnown, Task.Delay(TimeSpan.FromSeconds(5))) == isKnown && await isKnown;
            lock (_lock) match.Tickets.Remove(hash);
            return isDone ? new ConnectReply(ConnectOutcome.Done, "127.0.0.1", match.Port, matchId.ToString(), seat, token, (long)_settings.TicketLife.TotalMilliseconds)
                : new ConnectReply(ConnectOutcome.Starting);
        }

        private static int? SeatIn(MatchPlan plan, PlayerId player) => plan.Seats.FirstOrDefault(s => s.Player == player)?.Seat;

        /// <returns>Null when he did not play in it, or when it is long ago.</returns>
        public ResultReply? ResultOf(PlayerId player, ulong matchId)
        {
            lock (_lock)
            {
                if (_results.TryGetValue(matchId, out var ended)) return SeatIn(ended.Plan, player) == null ? null : new ResultReply(matchId.ToString(), ended.Outcome, ended.Reason, ended.Tick);
                return _running.TryGetValue(matchId, out var match) && SeatIn(match.Plan, player) != null ? new ResultReply(matchId.ToString(), null, null, 0) : null;
            }
        }

        // ---- matches, for their servers

        /// <summary>Starts what the rooms want to have, and ends what nobody wants any more. After everything that can change a room.</summary>
        private void Settle()
        {
            var wanted = _book.Matches;
            foreach (var plan in wanted)
            {
                if (_isClosed || _running.ContainsKey(plan.MatchId)) continue;
                bool isTooOften = plan.Seats.Any(s => s.Player is PlayerId player && _starts.Count(t => t.Player == player && t.At + _settings.StartsWithin.TotalMilliseconds > Now) >= _settings.StartsPerPlayer);
                if (isTooOften || _running.Count >= _settings.MostMatches)
                {
                    _log($"match {plan.MatchId:x}: not started, {(isTooOften ? "one of its players has started too many" : $"{_running.Count} run already")}");
                    _results[plan.MatchId] = new Ended(plan, MatchOutcome.Void, FinishReason.ServerFault, 0, Now);
                    _book.Void(plan.MatchId, Now);
                    continue;
                }
                var match = new Running { Plan = plan, Since = Now, HeardAt = Now };
                _running.Add(plan.MatchId, match);
                _starts.AddRange(plan.Seats.Select(s => s.Player).OfType<PlayerId>().Select(p => (p, Now)));
                _ = Task.Run(() => Launch(match));
            }
            foreach (var (id, match) in _running.ToArray())
            {
                // Someone left before it began, or it took far too long.
                if (match.KillAt == null && wanted.All(p => p.MatchId != id)) End(match, MatchOutcome.Void, FinishReason.Abandoned, 0, "the room does not want it any more");
            }
        }

        private void Launch(Running match)
        {
            var order = new MatchOrder(match.Plan.MatchId, _chance.NewMatchId(), match.Plan.Seats.Select(s => s.Hero).ToArray(),
                match.Plan.Seats.Count(s => s.Player != null), _settings.Bots, _settings.TickLimit);
            IMatchServer server;
            try { server = _servers.Start(order, line => Hear(match, line), () => Gone(match)); }
            catch (Exception e)
            {
                lock (_lock) End(match, MatchOutcome.Void, FinishReason.ServerFault, 0, $"it did not start: {e.GetType().Name}");
                return;
            }
            lock (_lock)
            {
                match.Server = server;
                if (!match.IsGone && !_isClosed) return;
            }
            server.Kill();
        }

        private void Hear(Running match, MatchLine line)
        {
            lock (_lock)
            {
                // The word of a match that is void already counts for nothing (SPEC section 22).
                if (match.IsGone) return;
                match.HeardAt = Now;
                match.IsWarned = false;
                switch (line.Word)
                {
                    case MatchWord.Ready when line.Port is > 0 and <= ushort.MaxValue && match.Port == 0:
                        match.Port = line.Port;
                        _log($"match {match.Plan.MatchId:x}: ready after {match.HeardAt - match.Since} ms");
                        break;
                    case MatchWord.Ticketed when line.Hash != null && match.Tickets.TryGetValue(line.Hash, out var waiting):
                        waiting.TrySetResult(true);
                        break;
                    case MatchWord.Seated when line.Seat is >= 0 and < Seats && match.Plan.Seats[line.Seat].Player is PlayerId player:
                        _book.Loaded(match.Plan.MatchId, player, match.HeardAt);
                        TellAll();
                        break;
                    case MatchWord.Ended:
                        if (Enum.TryParse(line.Outcome, out MatchOutcome outcome) && Enum.IsDefined(outcome) && Enum.TryParse(line.Reason, out FinishReason reason) && Enum.IsDefined(reason))
                            End(match, outcome, reason, line.Tick, "it is over");
                        else End(match, MatchOutcome.Void, FinishReason.ServerFault, 0, "its result makes no sense");
                        break;
                    case MatchWord.Note:
                        _log($"match {match.Plan.MatchId:x}: {line.Text}");
                        break;
                }
            }
        }

        private const int Seats = 6;

        private void Gone(Running match)
        {
            lock (_lock)
            {
                if (match.KillAt == null) End(match, MatchOutcome.Void, FinishReason.ServerFault, 0, "its server has ended without a result");
                Remove(match);
            }
        }

        /// <summary>The one end of a match. The first result counts, whatever comes after it.</summary>
        private void End(Running match, MatchOutcome outcome, FinishReason reason, int tick, string why)
        {
            if (match.IsGone) return;
            ulong id = match.Plan.MatchId;
            if (_results.TryGetValue(id, out var known))
            {
                if (known.Outcome != outcome || known.Tick != tick) _log($"match {id:x}: INCIDENT, a second result, {outcome} on tick {tick}. The first one stays: {known.Outcome} on tick {known.Tick}");
                return;
            }
            // A room that does not know of a running match cannot have a winner either.
            bool isOver = outcome != MatchOutcome.Void && _book.Ended(id, outcome == MatchOutcome.BlueWins ? RoomSide.West : outcome == MatchOutcome.RedWins ? RoomSide.East : null, Now);
            if (!isOver)
            {
                _book.Void(id, Now);
                if (outcome != MatchOutcome.Void) (outcome, reason, tick) = (MatchOutcome.Void, FinishReason.ServerFault, 0);
            }
            _results.Add(id, new Ended(match.Plan, outcome, reason, tick, Now));
            while (_results.Count > MostResults) _results.Remove(_results.MinBy(r => r.Value.At).Key);
            _log($"match {id:x}: {outcome} ({reason}) on tick {tick}, {why}");
            foreach (var waiting in match.Tickets.Values) waiting.TrySetResult(false);
            match.KillAt = Now + (long)_settings.GoodbyeTime.TotalMilliseconds;
            if (!isOver) Remove(match);
            TellAll();
        }

        private void Remove(Running match)
        {
            match.IsGone = true;
            _running.Remove(match.Plan.MatchId);
            // Not here, because it may take a moment.
            if (match.Server is IMatchServer server) _ = Task.Run(server.Kill);
        }

        private void TellAll()
        {
            foreach (string code in _news.Keys.ToArray()) Tell(code);
        }

        // ---- time

        /// <summary>A few times a second.</summary>
        public void Tick()
        {
            lock (_lock)
            {
                long now = Now;
                _book.Advance(now);
                foreach (var match in _running.Values.ToArray())
                {
                    double silent = now - match.HeardAt, limit = _settings.SilentFor.TotalMilliseconds;
                    if (match.KillAt is long at)
                    {
                        if (at <= now) Remove(match);
                    }
                    else if (match.Port == 0 && now - match.Since >= _settings.ReadyWithin.TotalMilliseconds) End(match, MatchOutcome.Void, FinishReason.ServerFault, 0, "it did not get ready in time");
                    else if (silent >= limit) End(match, MatchOutcome.Void, FinishReason.ServerFault, 0, "nothing was heard of it any more");
                    else if (silent >= limit / 2 && !match.IsWarned)
                    {
                        match.IsWarned = true;
                        _log($"match {match.Plan.MatchId:x}: nothing heard for {silent / 1000:0} s");
                    }
                }
                Settle();
                foreach (var session in _sessions.Values.Where(s => IsOver(s, now)).ToArray()) End(session);
                _starts.RemoveAll(s => s.At + _settings.StartsWithin.TotalMilliseconds <= now);
                foreach (var old in _results.Where(r => r.Value.At + _settings.ResultLife.TotalMilliseconds <= now).ToArray()) _results.Remove(old.Key);
                foreach (var old in _names.Where(n => n.Value.TouchedAt + _settings.Rooms.CodeRestMs + _settings.Rooms.LongestMatchMs <= now).ToArray()) _names.Remove(old.Key);
                TellAll();
            }
        }

        /// <summary>For tests and the log: sessions, rooms and matches.</summary>
        public (int Sessions, int Rooms, int Matches) Counts
        {
            get { lock (_lock) return (_sessions.Count, _book.RoomCount, _running.Count); }
        }

        public void Dispose()
        {
            IMatchServer[] servers;
            lock (_lock)
            {
                _isClosed = true;
                servers = _running.Values.Select(m => m.Server).OfType<IMatchServer>().ToArray();
                TellAll();
            }
            foreach (var server in servers) server.Kill();
        }
    }
}
