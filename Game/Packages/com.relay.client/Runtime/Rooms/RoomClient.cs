using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Relay.Protocol;

namespace Relay.Client.Rooms
{
    public enum RoomClientStatus
    {
        /// <summary>No answer yet, see <see cref="RoomClient.Problem"/>.</summary>
        Connecting,

        /// <summary>What <see cref="RoomClient.Room"/> shows is true.</summary>
        Online,

        /// <summary>The line is gone or the service is silent. It shows the last that was known and tries on by itself.</summary>
        LineLost,

        /// <summary>It does not try any more, and <see cref="RoomClient.Problem"/> says why. A new client can.</summary>
        Refused,
    }

    /// <summary>
    /// The rooms for one player, over the HTTP of docs/design/SERVICE.md. Call <see cref="Update"/> every frame and show what is here. It signs in, asks for news, sends what was
    /// pressed until there is an answer, and gets over lost lines and a service that was started anew. Everything here changes in <see cref="Update"/> only, on the
    /// thread that calls it. No engine and no clock of its own.
    /// </summary>
    public sealed class RoomClient : IDisposable
    {
        private const int WaitSeconds = 20;

        // How long to wait for an answer: to a question that the service holds open, and to any other.
        private const long HeldMs = WaitSeconds * 1000 + 8_000, AnswerMs = 6_000;
        private const long PressLifeMs = 15_000, SeatLifeMs = 90_000;
        private const long FirstPauseMs = 250, LongestPauseMs = 5_000, BusyPauseMs = 1_000, FullPauseMs = 5_000;
        private const long BetweenPollsMs = 100, StartingPauseMs = 500;

        // A session that is lost so soon was taken by the same person in another window. After so many in a row it is not chance.
        private const long ShortSessionMs = 60_000;
        private const int MostShortSessions = 3;
        private const long ClockSlackMs = 500;
        private const int SeatCount = 6;

        private sealed class Call
        {
            public Call(Task<Answer> task, CancellationTokenSource stop, long startedAt, long giveUpAt) => (Task, Stop, StartedAt, GiveUpAt) = (task, stop, startedAt, giveUpAt);

            public Task<Answer> Task { get; }
            public CancellationTokenSource Stop { get; }
            public long StartedAt { get; }
            public long GiveUpAt { get; }
        }

        private readonly RoomLine _line;
        private readonly Func<Task<string>> _proof;
        private readonly List<RoomRequest> _requests = new List<RoomRequest>(); // the oldest first

        // At most one question for news and one other request at a time, so that two connections are enough. Some systems give no more to one address.
        private Call? _signIn, _poll, _hand;
        private RoomRequest? _inHand;
        private string? _session, _tag;
        private Dictionary<int, string> _names = new Dictionary<int, string>();
        private long _nowMs, _signInAt, _signedInAt, _pollAt, _shownMs = -1, _serviceMs, _heardAt, _previews;
        private int _failures, _shortSessions;
        private bool _isDisposed;

        /// <param name="service">HTTPS, or HTTP on this machine. Anything else would show the session to everybody on the way.</param>
        /// <param name="proof">Who he is, for the platform. It is called in <see cref="Update"/> before each sign-in, so it can hand out a fresh one every time.</param>
        public RoomClient(Uri service, Func<Task<string>> proof) : this(service, proof, null) { }

        /// <param name="service">See above.</param>
        /// <param name="proof">See above.</param>
        /// <param name="handler">For a test that stands between the two.</param>
        public RoomClient(Uri service, Func<Task<string>> proof, System.Net.Http.HttpMessageHandler? handler)
        {
            _proof = proof ?? throw new ArgumentNullException(nameof(proof));
            _line = new RoomLine(service ?? throw new ArgumentNullException(nameof(service)), handler);
        }

        public RoomClientStatus Status { get; private set; }

        /// <summary>Why it is not online.</summary>
        public RoomProblem Problem { get; private set; } = RoomProblem.None;

        /// <summary>The last failure for a log: a request without its content, and the kind of the failure. Never a session, a token, a proof or the code of a room.</summary>
        public string? LastFault { get; private set; }

        /// <summary>Null when he is in none.</summary>
        public RoomView? Room { get; private set; }

        /// <summary>Why he is in no room any more.</summary>
        public RoomGoodbye Goodbye { get; private set; }

        /// <summary>He was in a room, and the service knows nothing of it: it was started anew. True until he is in one again.</summary>
        public bool IsForgotten { get; private set; }

        /// <summary>The service will stop soon: what is being played goes on, and nothing new starts.</summary>
        public bool IsEnding { get; private set; }

        /// <summary>By <see cref="SeatView.Guest"/>, also for those in <see cref="RoomView.TakenOut"/>. Null for a bot or nobody.</summary>
        public string? NameOf(int guest) => _names.TryGetValue(guest, out string? name) ? name : null;

        /// <summary>How long until this moment on the clock of the service, such as <see cref="RoomView.EndsAtMs"/>. Never below zero.</summary>
        public long MsUntil(long serviceMs) => serviceMs <= ServiceNowMs ? 0 : serviceMs - ServiceNowMs;

        private long ServiceNowMs => _serviceMs + _nowMs - _heardAt;

        // ---- what he does

        /// <summary>A new room, and he leads it.</summary>
        public RoomPress Open() => Press("/v1/rooms", Id());

        /// <summary>Into the room of a friend, or back into a match he has left.</summary>
        /// <param name="code">As he has typed it.</param>
        public RoomPress Join(string code)
        {
            // Only what can be in a code. The rest of a pasted text is not the business of the service.
            string clean = new string((code ?? throw new ArgumentNullException(nameof(code))).Where(c => c < 128 && char.IsLetterOrDigit(c)).Take(32).ToArray());
            return Press("/v1/rooms/join", Id(), ("code", clean));
        }

        /// <summary>Any button in the room, about what is on the screen now.</summary>
        /// <param name="action">Which one.</param>
        /// <param name="seat">For those that name a seat. For an answer to a swap: who asked.</param>
        /// <param name="hero">For <see cref="RoomAction.PreviewHero"/> and <see cref="RoomAction.LockHero"/>.</param>
        /// <param name="guest">For <see cref="RoomAction.TakeOut"/> and <see cref="RoomAction.LetBackIn"/>, see <see cref="SeatView.Guest"/>.</param>
        /// <param name="botLevel">For <see cref="RoomAction.SetBotLevel"/>, see <see cref="RoomView.BotLevel"/>.</param>
        public RoomPress Do(RoomAction action, int seat = -1, string? hero = null, int guest = 0, string? botLevel = null)
        {
            if (Room == null)
            {
                var nowhere = new RoomPress("", null, 0);
                nowhere.Finish(RoomOutcome.NotInARoom);
                return nowhere;
            }
            bool isPreview = action == RoomAction.PreviewHero;
            // Whoever moves the mouse over all heroes asks only for the last one.
            if (isPreview)
                foreach (var older in _requests.OfType<RoomPress>().Where(p => p.IsPreview && p != _inHand).ToArray()) Drop(older, RoomProblem.Replaced);
            // Always above what an earlier window of his has sent, because the service goes by the highest number: so it counts with the clock of the service.
            _previews = Math.Max(_previews + 1, ServiceNowMs);
            return Press("/v1/room/action", isPreview, Id(), ("expects", Room.Revision), ("action", action.ToString()), ("seat", seat), ("hero", hero), ("guest", guest), ("order", _previews),
                ("botLevel", botLevel));
        }

        /// <summary>A way into this match, when everything is loaded. It waits for the match server.</summary>
        /// <param name="matchId"><see cref="RoomView.MatchId"/> while the room is loading or playing.</param>
        public SeatRequest AskForSeat(ulong matchId) => Add(new SeatRequest(matchId, JsonNode.Write(), SeatLifeMs));

        /// <summary>How a match has ended.</summary>
        public ResultRequest AskForResult(ulong matchId) => Add(new ResultRequest(matchId, PressLifeMs));

        private static (string, object?) Id() => ("id", Guid.NewGuid().ToString());

        private RoomPress Press(string path, params (string, object?)[] body) => Press(path, false, body);

        private RoomPress Press(string path, bool isPreview, params (string, object?)[] body) => Add(new RoomPress(path, JsonNode.Write(body), PressLifeMs, isPreview));

        private T Add<T>(T request) where T : RoomRequest
        {
            if (_isDisposed) throw new ObjectDisposedException(nameof(RoomClient));
            if (Status == RoomClientStatus.Refused) request.Finish(Problem);
            else _requests.Add(request);
            return request;
        }

        private void Drop(RoomRequest request, RoomProblem why)
        {
            _requests.Remove(request);
            if (request == _inHand)
            {
                Abandon(ref _hand);
                _inHand = null;
            }
            request.Finish(why);
        }

        // ---- every frame

        /// <summary>Takes what has come, and sends what is due.</summary>
        /// <param name="nowMs">Milliseconds from any starting point.</param>
        public void Update(long nowMs)
        {
            if (_isDisposed) return;
            _nowMs = Math.Max(_nowMs, nowMs);
            if (Status == RoomClientStatus.Refused) return;
            if (Take(ref _signIn) is Answer signedIn) OnSignIn(signedIn);
            // First his own press, because its answer is most often the newer one.
            if (Take(ref _hand) is Answer answer)
            {
                var request = _inHand!;
                _inHand = null;
                OnRequest(request, answer);
            }
            long pollStarted = _poll?.StartedAt ?? 0;
            if (Take(ref _poll) is Answer news) OnPoll(news, pollStarted);
            if (Status == RoomClientStatus.Refused) return;

            foreach (var request in _requests) request.GiveUpAt ??= _nowMs + request.LifeMs;
            for (int i = _requests.Count - 1; i >= 0; i--)
                if (_requests[i].GiveUpAt <= _nowMs) Drop(_requests[i], RoomProblem.NoAnswer);
            if (_session == null)
            {
                if (_signIn == null && _signInAt <= _nowMs) SignIn();
                return;
            }
            if (_hand == null && Next() is RoomRequest next) Send(next, _session);
            if (_poll == null && _pollAt <= _nowMs) AskForNews(_session, _tag);
        }

        // These two are apart, so that a frame in which nothing happens makes no garbage. The session is the one of this moment, not of the one in which the request goes out.
        private void Send(RoomRequest request, string session)
        {
            _inHand = request;
            _hand = Start(stop => _line.AskAsync(request.Path, request.Body, session, stop), AnswerMs);
        }

        private void AskForNews(string session, string? tag)
        {
            // Without a line the question is a short one, so that it is clear soon when the line is back.
            bool isHeld = tag != null && _failures == 0;
            _poll = Start(stop => _line.NewsAsync(session, tag, isHeld ? WaitSeconds : 0, stop), isHeld ? HeldMs : AnswerMs);
        }

        /// <summary>Leaves the line, not the room: whoever wants that presses <see cref="RoomAction.Leave"/> first.</summary>
        public void Dispose()
        {
            if (_isDisposed) return;
            _isDisposed = true;
            Forget(RoomProblem.NoAnswer);
            _line.Dispose();
        }

        /// <summary>The oldest that is due. A press never overtakes another one: first leave, then open.</summary>
        private RoomRequest? Next()
        {
            bool isPressWaiting = false;
            foreach (var request in _requests)
            {
                if (request.IsPress && isPressWaiting) continue;
                if (request.NotBefore <= _nowMs) return request;
                isPressWaiting |= request.IsPress;
            }
            return null;
        }

        private Call Start(Func<CancellationToken, Task<Answer>> ask, long patience)
        {
            var stop = new CancellationTokenSource();
            // Not on this thread: some systems look up the address before they come back.
            return new Call(Task.Run(() => ask(stop.Token)), stop, _nowMs, _nowMs + patience);
        }

        /// <summary>The answer, if there is one, or that there will be none. What comes after that is never looked at.</summary>
        private Answer? Take(ref Call? call)
        {
            if (call == null) return null;
            Answer answer;
            if (call.Task.IsCompleted) answer = call.Task.Result; // it never fails, see RoomLine
            else if (call.GiveUpAt <= _nowMs) answer = Answer.None("took too long");
            else return null;
            Abandon(ref call);
            return answer;
        }

        private static void Abandon(ref Call? call)
        {
            if (call == null) return;
            var (task, stop) = (call.Task, call.Stop);
            call = null;
            stop.Cancel();
            task.ContinueWith(_ => stop.Dispose(), TaskScheduler.Default);
        }

        // ---- answers

        private void SignIn()
        {
            Task<string> proof;
            try { proof = _proof() ?? throw new InvalidOperationException(); }
            catch (Exception e) { proof = Task.FromException<string>(e); }
            _signIn = Start(stop => _line.SignInAsync(proof, stop), AnswerMs);
        }

        private void OnSignIn(Answer answer)
        {
            switch (answer.Status)
            {
                case 200:
                    try
                    {
                        string session = JsonNode.Parse(answer.Body).Text("session");
                        if (!Hex.IsSecret(session)) throw new FormatException();
                        // A service that was started anew also has a new clock.
                        (_session, _signedInAt, _pollAt, _tag, _shownMs) = (session, _nowMs, _nowMs, null, -1);
                    }
                    catch (FormatException) { SignInLater(RoomProblem.Misunderstood, answer, Pause()); }
                    break;
                case 401: Refuse(RoomProblem.WrongProof, answer); break;
                case 409: Refuse(RoomProblem.WrongVersion, answer); break;
                case 400: Refuse(RoomProblem.Misunderstood, answer); break;
                case 429 when answer.Why == "TooManyFromHere": SignInLater(RoomProblem.TooManyFromHere, answer, FullPauseMs); break;
                case 429: SignInLater(RoomProblem.Busy, answer, BusyPauseMs); break;
                default: SignInLater(RoomProblem.NoAnswer, answer, Pause()); break;
            }
        }

        private void SignInLater(RoomProblem why, Answer answer, long pause)
        {
            _signInAt = _nowMs + pause;
            Lost(why, answer);
        }

        private void OnPoll(Answer answer, long startedAt)
        {
            _pollAt = startedAt + BetweenPollsMs;
            switch (answer.Status)
            {
                case 200:
                    try
                    {
                        // Without a tag the next question is answered at once, with what is true then.
                        _tag = Show(JsonNode.Parse(answer.Body), isPress: false) ? answer.Tag : null;
                        IsBack();
                    }
                    catch (FormatException)
                    {
                        _pollAt = _nowMs + Pause();
                        Lost(RoomProblem.Misunderstood, answer);
                    }
                    break;
                case 304 when _tag != null: IsBack(); break;
                case 401: LoseSession(answer); break;
                case 429: _pollAt = _nowMs + BusyPauseMs; break;
                default:
                    _pollAt = _nowMs + Pause();
                    Lost(RoomProblem.NoAnswer, answer);
                    break;
            }
        }

        private void OnRequest(RoomRequest request, Answer answer)
        {
            switch (answer.Status)
            {
                case 200:
                    try
                    {
                        var node = JsonNode.Parse(answer.Body);
                        if (request is RoomPress) Show(node, isPress: true);
                        if (!request.Read(node))
                        {
                            request.NotBefore = _nowMs + StartingPauseMs;
                            return;
                        }
                        if (!request.IsDone) request.Finish();
                    }
                    catch (FormatException)
                    {
                        Note(answer);
                        request.Finish(RoomProblem.Misunderstood);
                    }
                    _requests.Remove(request);
                    break;
                case 401: LoseSession(answer); break; // and with the next one it goes out again
                case 429: request.NotBefore = _nowMs + BusyPauseMs; break;
                case 503 when answer.Why == "ServiceIsEnding":
                    IsEnding = true;
                    Drop(request, RoomProblem.ServiceIsEnding);
                    break;
                case 503 when answer.Why == "TooManyRooms": Drop(request, RoomProblem.TooManyRooms); break;
                case 404 when !request.IsPress: Drop(request, RoomProblem.NoSuchMatch); break;
                case int bad when bad >= 400 && bad < 500:
                    Note(answer);
                    Drop(request, RoomProblem.Misunderstood);
                    break;
                default:
                    // Is the line gone? A question that is held open would tell only after half a minute, a short one does at once.
                    Note(answer);
                    if (Status == RoomClientStatus.Online) AskAnew();
                    request.NotBefore = _nowMs + Math.Min(LongestPauseMs, FirstPauseMs << Math.Min(request.Tries++, 10));
                    break;
            }
        }

        /// <summary>
        /// Two requests are under way at the same time, so an older picture can come after a newer one. The clock of the service says which is which. In the same
        /// millisecond the revision does, and if not even that, his own press counts: most likely the news are from just before it.
        /// Then the next question goes out at once and without a tag, so that a wrong guess does not last.
        /// </summary>
        /// <returns>False when it was not shown.</returns>
        private bool Show(JsonNode answer, bool isPress)
        {
            long at = answer.Moment("nowMs");
            var room = answer.ObjectOrNull("room") is JsonNode node ? ReadRoom(node) : null;
            var goodbye = answer.Enum<RoomGoodbye>("goodbye");
            bool isEnding = answer.Bool("isEnding");
            var names = new Dictionary<int, string>();
            foreach (var (guest, name) in answer.List("names", n => (n.Whole("guest", 0, int.MaxValue), n.Text("name")))) names[guest] = name;

            // The first answer in a new session, and the clock has gone back: it was not another window that took the old one, the service was started anew.
            if (_shownMs < 0 && at + ClockSlackMs < ServiceNowMs) _shortSessions = 0;
            if (at < _shownMs) return false;
            if (at == _shownMs)
            {
                if (room != null && Room != null && room.Code == Room.Code)
                {
                    if (room.Revision < Room.Revision) return false;
                }
                else if (!isPress) return false;
                else AskAnew();
            }
            // Only a service that does not know him says nothing about why he is out.
            IsForgotten = room == null && (IsForgotten || Room != null) && goodbye == RoomGoodbye.None;
            (_shownMs, _serviceMs, _heardAt) = (at, at, _nowMs);
            (Room, Goodbye, IsEnding, _names) = (room, goodbye, isEnding, names);
            return true;
        }

        private static RoomView ReadRoom(JsonNode n)
        {
            var seats = n.List("seats", s => new SeatView(s.Whole("seat", 0, SeatCount - 1), s.Enum<RoomSide>("side"), s.Enum<RoomRole>("role"), s.Enum<SeatKind>("kind"), s.Whole("guest", 0, int.MaxValue),
                s.Bool("hasSaidYes"), s.Bool("hasLocked"), s.TextOrNull("hero"), s.Bool("isAway")));
            if (seats.Length != SeatCount || seats.Where((s, i) => s.Seat != i).Any()) throw new FormatException();
            var swaps = n.List("swaps", s => new SwapView(s.Whole("fromSeat", 0, SeatCount - 1), s.Whole("toSeat", 0, SeatCount - 1), s.Moment("endsAtMs")));
            return new RoomView(n.Text("code"), n.Long("revision"), n.Enum<RoomPhase>("phase"), n.MomentOrNull("endsAtMs"), n.Whole("yourSeat", 0, SeatCount - 1), n.Whole("leaderSeat", 0, SeatCount - 1),
                seats, swaps, n.Enum<RoomNote>("note"), n.Numbers("noteSeats"), n.MatchIdOrNull("matchId"), n.EnumOrNull<RoomSide>("winner"), n.MomentOrNull("leaderPassesAtMs"), n.Numbers("takenOut"), n.Text("botLevel"));
        }

        // ---- the line

        private void IsBack() => (Status, Problem, _failures) = (RoomClientStatus.Online, RoomProblem.None, 0);

        private void Lost(RoomProblem why, Answer answer)
        {
            Note(answer);
            _failures++;
            Problem = why;
            if (Status == RoomClientStatus.Online) Status = RoomClientStatus.LineLost;
        }

        private void AskAnew()
        {
            Abandon(ref _poll);
            (_tag, _pollAt) = (null, _nowMs);
        }

        private void Note(Answer answer) => LastFault = answer.Fault;

        private long Pause() => Math.Min(LongestPauseMs, FirstPauseMs << Math.Min(_failures, 10));

        /// <summary>The service was started anew, or the session was too old, or the same person is here twice. For the first two a new one is all it takes.</summary>
        private void LoseSession(Answer answer)
        {
            Note(answer);
            // One that never had an answer says nothing.
            if (_shownMs >= 0) _shortSessions = _nowMs - _signedInAt < ShortSessionMs ? _shortSessions + 1 : 0;
            _session = null;
            if (Status == RoomClientStatus.Online) (Status, Problem) = (RoomClientStatus.LineLost, RoomProblem.NoAnswer);
            // What is still under way belongs to the old one.
            Abandon(ref _poll);
            Abandon(ref _hand);
            _inHand = null;
            _signInAt = _nowMs + (_shortSessions == 0 ? 0 : BusyPauseMs);
            if (_shortSessions >= MostShortSessions) Refuse(RoomProblem.SignedInElsewhere, answer);
        }

        private void Refuse(RoomProblem why, Answer answer)
        {
            Note(answer);
            (Status, Problem) = (RoomClientStatus.Refused, why);
            Forget(why);
        }

        private void Forget(RoomProblem why)
        {
            _session = null;
            Abandon(ref _signIn);
            Abandon(ref _poll);
            Abandon(ref _hand);
            _inHand = null;
            foreach (var request in _requests) request.Finish(why);
            _requests.Clear();
        }
    }
}
