using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Relay.Protocol;
using Relay.Sim;

namespace Relay.Server
{
    public enum HostState
    {
        /// <summary>Not enough players yet. Tick 0 is still to come.</summary>
        Waiting = 0,
        Playing = 1,

        /// <summary>There is a result. It is on its way to the clients.</summary>
        Ending = 2,

        /// <summary>Every channel is closed and disposed.</summary>
        Done = 3,
    }

    /// <summary>Why the host closed a connection, for the log. A client without a seat is told those that have a <see cref="JoinRefusal"/>.</summary>
    public enum RefuseReason
    {
        WrongBuild = 1,
        WrongRules,
        WrongMatch,

        /// <summary>The token does not name a seat.</summary>
        BadToken,
        SeatTaken,
        MatchFull,
        MatchOver,

        /// <summary>Too many connections without a seat.</summary>
        Crowded,

        /// <summary>Did not ask for a seat in time, or sent something else first.</summary>
        NotJoined,

        /// <summary>The codec refused it, or it does not belong at this point.</summary>
        BadMessage,

        /// <summary>A command number no honest client can have reached. Taking it would lock the seat for the whole match.</summary>
        SequenceJump,

        /// <summary>Kept sending more than the host reads.</summary>
        Flood,

        /// <summary>Does not take in what it is sent.</summary>
        TooSlow,

        /// <summary>The first message was in another protocol version.</summary>
        WrongProtocol,
    }

    /// <summary>
    /// One match with its clients. It has no clock and opens no connections: the owner calls <see cref="Advance"/> with the time
    /// and hands in channels with <see cref="Add"/>, so any network will do.
    /// The host alone decides seats, hits and results. No client can stop it or slow it down: what is read per client and tick
    /// is limited, and a client that breaks a rule or throws is dropped.
    /// </summary>
    public sealed class MatchHost
    {
        /// <summary>After a stall. What is behind after that is left out, so that a slow machine does not get ever more behind.</summary>
        public const int MaxTicksPerAdvance = 10;

        /// <summary>Connections that have not asked for a seat yet.</summary>
        public const int MaxUnseated = 16;

        /// <summary>Refused orders a client is told about at once. After that one more for every tick. The rest only count as read.</summary>
        public const int ReplyBurst = Simulation.TicksPerSecond;

        // With more than this, the ones that cannot get a seat are dropped without an answer.
        private const int MaxConnections = WorldState.SeatCount + 2 * MaxUnseated;

        private const int TicksPerSnapshot = 2; // SPEC section 21: 15 a second.
        private const int ResultsVersion = 1;

        // An honest client sends one message a tick. After a stall there may be more waiting, and those get read over some ticks.
        private const int MaxMessagesPerTick = 16;
        private const int FloodTicks = Simulation.TicksPerSecond;

        private const int JoinTicks = 10 * Simulation.TicksPerSecond;
        private const int CloseTicks = 10 * Simulation.TicksPerSecond;

        // The rate limit of SPEC section 22 is 60 commands a second. On top of it, ten seconds of lost packets.
        private const int CommandsPerTick = 2;

        // A client that plays says something on every tick, so half a second of nothing is no bad moment of the network.
        private const int SilentTicks = Simulation.TicksPerSecond / 2;
        private const int SpareCommands = 600;

        private readonly MatchSettings _settings;
        private readonly Action<string> _log;
        private readonly Simulation _simulation;
        private readonly ReplayRecorder _recorder;
        private readonly List<Connection> _connections = new List<Connection>();
        private readonly Connection?[] _seats = new Connection?[WorldState.SeatCount];
        // Held at the start, or an order taken since while the hero lived. Never cleared: a hero whose player left stays in the match (SPEC section 22).
        // Joining alone does not count, or someone who only looks in would leave a hero that must be killed too.
        private readonly bool[] _played = new bool[WorldState.SeatCount];
        // As of the tick before: a hero that fell while nobody held his seat was only a target, whoever sits down there later.
        private readonly bool[] _wasAlive = new bool[WorldState.SeatCount];
        // The highest number read, not a count: orders below it may have been lost on the way, and are not taken any more.
        private readonly int[] _lastSequence = new int[WorldState.SeatCount];
        private readonly TeamView[] _views; // by team
        private readonly UnitAttacks _attacks = new UnitAttacks();
        private readonly ScoreSheet _scores = new ScoreSheet();
        private readonly ScoresMessage[] _scoresNow; // by team, made anew only when something in them changes
        private readonly BotSeats? _bots;
        private readonly string[] _names = new string[WorldState.SeatCount]; // of whoever holds the seat
        private readonly HeroKind[] _heroes;
        private readonly bool _isPractice;
        private readonly bool _hasUnits; // and with them gold and an end of its own
        private readonly byte[] _buffer = new byte[MessageCodec.MaxMessageBytes];
        private long? _startMs;
        private long _beat, _endBeat; // Counts 30 a second from the first call, also while waiting and ending.
        private int _emptyTicks, _connectionCount;
        private bool _isPlaybackLogged;

        /// <param name="settings">The match.</param>
        /// <param name="log">Gets one line for a person about each client that comes, goes or is refused. After a crash of the rules also what is needed to repeat it.</param>
        /// <param name="simulation">Only for tests: at its start, instead of the one the settings describe, and on the map of the settings.</param>
        public MatchHost(MatchSettings settings, Action<string>? log = null, Simulation? simulation = null)
        {
            _settings = settings ?? throw new ArgumentNullException(nameof(settings));
            if (settings.StartPlayers < 1 || settings.StartPlayers > WorldState.SeatCount) throw new ArgumentException($"A match starts with 1 to {WorldState.SeatCount} players.", nameof(settings));
            if (settings.TickLimit < 1 || settings.TickLimit > MatchReplay.MaxTicks) throw new ArgumentException($"A match has 1 to {MatchReplay.MaxTicks} ticks.", nameof(settings));
            if (settings.AbandonTicks < 1) throw new ArgumentException("A match needs at least one tick before it counts as abandoned.", nameof(settings));
            if (settings.Bots != null && settings.Map?.Map.Field == null) throw new ArgumentException("Bots only play on the full map.", nameof(settings));
            _log = log ?? (_ => { });
            // Making the map takes most of a second the first time, so it happens here and never during a match.
            Map = settings.Map;
            // Every gate that falls opens another set of ways. The first match on this map makes them all, which takes some seconds.
            if (Map?.Map.Field != null) Map.Map.MakeAll();
            _simulation = simulation ?? new Simulation(settings.Seed, settings.Heroes, Map?.Map);
            _recorder = new ReplayRecorder(_simulation, RulesVersion.Current, map: Map);
            _views = new[] { new TeamView(Team.Blue, Map?.Map.Sight, _attacks), new TeamView(Team.Red, Map?.Map.Sight, _attacks) };
            _hasUnits = World.Structures.Length > 0;
            _scoresNow = new[] { _scores.For(Team.Blue), _scores.For(Team.Red) };
            // 0 for a kit that only a test has. Games leave a server that says that.
            _heroes = Array.ConvertAll(World.Heroes, h => HeroKinds.Of(h.Def) ?? 0);
            _isPractice = Array.Exists(World.Heroes, h => HeroKinds.Of(h.Def) is HeroKind kind && HeroKinds.DefOf(kind, false) != h.Def);
            if (settings.Bots != null) _bots = new BotSeats(Map!.Map, settings.Bots, settings.Seed, _log);
            NoteWhoLives();
            Look();
        }

        public HostState State { get; private set; }

        /// <summary>To read only.</summary>
        public WorldState World => _simulation.World;

        /// <summary>What the match is played on. Null for open ground.</summary>
        public NamedMap? Map { get; }

        /// <summary>Null until the match ends. There is only ever one.</summary>
        public FinishMessage? Result { get; private set; }

        /// <summary>Everything that happened so far, also what no player knows of. To read only.</summary>
        public MatchTally Tally { get; } = new MatchTally();

        /// <summary>
        /// How the match ended as far as a team can know it. Each of its players who was there from the start has exactly this
        /// line, so comparing the two shows that he got everything, and nothing else.
        /// </summary>
        public string FinalLineOf(Team team)
        {
            var view = _views[(int)team];
            if (Result == null) throw new InvalidOperationException("The match is not over.");
            return view.Tally.FinalLine(view.Show(World, Array.Find(World.Heroes, h => h.Team == team)!.Seat, 0, _hasUnits), Result);
        }

        /// <summary>By seat: whether a client holds it now.</summary>
        public IReadOnlyList<bool> TakenSeats => Array.ConvertAll(_seats, s => s != null);

        /// <summary>By seat: whether a bot plays it now.</summary>
        public IReadOnlyList<bool> BotSeats => _bots?.Taken ?? new bool[WorldState.SeatCount];

        /// <summary>
        /// The match so far. Works at any moment. After a crash of the rules the first call plays the match again, and logs
        /// whether it crashed again.
        /// </summary>
        public MatchReplay ToReplay()
        {
            var replay = _recorder.ToReplay();
            if (_recorder.Fault is RecorderFault fault && !_isPlaybackLogged)
            {
                _isPlaybackLogged = true;
                _log(Invariant($"The crash on tick {fault.Tick}, played again from the replay: {fault.Playback}"));
            }
            return replay;
        }

        /// <summary>Takes over a new connection: the host polls, closes and disposes it. It gets a seat by its join message.</summary>
        public void Add(IChannel channel)
        {
            var connection = new Connection(channel ?? throw new ArgumentNullException(nameof(channel)), ++_connectionCount, _beat);
            _connections.Add(connection);
            if (State == HostState.Done) Drop(connection, RefuseReason.MatchOver.ToString());
            else if (State == HostState.Ending) TurnAway(connection, RefuseReason.MatchOver);
            else if (_connections.Count(c => c.Seat < 0 && !c.IsClosing && c.TurnedAway == null) > MaxUnseated) TurnAway(connection, RefuseReason.Crowded);
        }

        /// <summary>Plays every tick that is due. Call it more often than 30 times a second.</summary>
        /// <param name="nowMs">Milliseconds from any starting point. May never go back.</param>
        /// <returns>How many ticks of the clock passed. 0 means that nothing was done.</returns>
        public int Advance(long nowMs)
        {
            _startMs ??= nowMs;
            int done = 0;
            while (State != HostState.Done && nowMs >= DueMs)
            {
                if (done == MaxTicksPerAdvance)
                {
                    _startMs += nowMs - DueMs;
                    break;
                }
                Beat(nowMs);
                done++;
            }
            return done;
        }

        /// <summary>Ends the match without a winner, because the server has to go. Keep calling <see cref="Advance"/> until Done.</summary>
        public void Stop() => Finish(MatchOutcome.Void, FinishReason.ServerFault);

        private long DueMs => _startMs!.Value + _beat * 1000 / Simulation.TicksPerSecond;

        private void Beat(long nowMs)
        {
            _beat++;
            var arrived = new List<StampedCommand>();
            if (State == HostState.Waiting || State == HostState.Playing) Look();
            foreach (var connection in _connections.ToArray())
            {
                try { Read(connection, nowMs, arrived); }
                catch (Exception e) { Drop(connection, Describe(e)); }
            }

            if (State == HostState.Waiting && _seats.Count(s => s != null) >= _settings.StartPlayers)
            {
                State = HostState.Playing;
                for (int seat = 0; seat < _seats.Length; seat++) _played[seat] = _seats[seat] != null;
                _log("The match starts.");
            }
            if (State == HostState.Playing) Step(arrived);
            if (State == HostState.Waiting || State == HostState.Playing) TellWhoIsWho();
            if (State == HostState.Waiting || State == HostState.Playing) TellScores();
            if ((State == HostState.Waiting || State == HostState.Playing) && _beat % TicksPerSnapshot == 0) SendSnapshots(isLast: false);
            if (State != HostState.Ending) return;
            // Whoever keeps coming cannot keep the server from ending.
            if (_beat - _endBeat > CloseTicks) foreach (var connection in _connections.ToArray()) Drop(connection, null);
            if (_connections.Count == 0) State = HostState.Done;
        }

        private void Read(Connection from, long nowMs, List<StampedCommand> arrived)
        {
            from.Channel.Poll(nowMs);
            if (from.IsClosing)
            {
                if (from.Channel.State == ChannelState.Closed || _beat - from.Since > CloseTicks) Drop(from, null);
                return;
            }

            if (from.TurnedAway is RefuseReason why)
            {
                if (from.Channel.State == ChannelState.Open) Refuse(from, why);
                else if (from.Channel.State == ChannelState.Closed || _beat - from.Since > JoinTicks) Drop(from, why.ToString());
                return;
            }
            from.Replies = Math.Min(ReplyBurst, from.Replies + 1);

            int read = 0;
            while (read < MaxMessagesPerTick && from.Channel.TryReceive(out var message))
            {
                read++;
                var reason = Handle(from, message.Payload.Span, arrived);
                from.Heard = _beat;
                if (reason == null) continue;
                Refuse(from, reason.Value);
                return;
            }

            from.FullTicks = read == MaxMessagesPerTick ? from.FullTicks + 1 : 0;
            if (from.FullTicks >= FloodTicks) Refuse(from, RefuseReason.Flood);
            else if (from.Channel.State == ChannelState.Closed && read < MaxMessagesPerTick) Drop(from, $"gone ({from.Channel.CloseReason})");
            else if (from.Seat < 0 && _beat - from.Since > JoinTicks) Refuse(from, RefuseReason.NotJoined);
        }

        // Null when the message was fine.
        private RefuseReason? Handle(Connection from, ReadOnlySpan<byte> bytes, List<StampedCommand> arrived)
        {
            var refusal = MessageCodec.Decode(bytes, MessageSender.Client, out var message);
            if (refusal != MessageRefusal.None)
            {
                _log($"{from.Name}: the message is refused: {refusal}");
                return refusal == MessageRefusal.WrongVersion && from.Seat < 0 ? RefuseReason.WrongProtocol : RefuseReason.BadMessage;
            }
            return message switch
            {
                JoinMessage join => from.Seat < 0 ? Join(from, join) : RefuseReason.BadMessage,
                CommandMessage command => from.Seat < 0 ? RefuseReason.NotJoined : Take(from, command, arrived),
                SnapshotAckMessage ack => from.Seat < 0 ? RefuseReason.NotJoined : Take(from, ack),
                _ => RefuseReason.BadMessage,
            };
        }

        private RefuseReason? Join(Connection from, JoinMessage join)
        {
            if (join.Build != GameVersion.Build) return RefuseReason.WrongBuild;
            if (join.RulesHash != GameVersion.RulesHash) return RefuseReason.WrongRules;
            if (join.MatchId != _settings.MatchId) return RefuseReason.WrongMatch;
            if (_seats.All(s => s != null)) return RefuseReason.MatchFull;
            if (!SeatToken.TryRead(join.Token.Span, out int seat)) return RefuseReason.BadToken;
            if (_seats[seat] != null) return RefuseReason.SeatTaken;

            _seats[seat] = from;
            from.Seat = seat;
            from.Since = _beat;
            from.FirstSequence = _lastSequence[seat];
            _names[seat] = join.Name.Length > 0 ? join.Name : $"Player {seat + 1}";
            _log($"{from.Name} takes seat {seat}");
            from.Told = WhoIsWho();
            if (TryEncode(new SeatMessage(seat, from.Told), out int length)) Send(from, ChannelLane.Reliable, length);
            return null;
        }

        private LineUp WhoIsWho()
        {
            var bots = BotSeats;
            return new LineUp(Enumerable.Range(0, WorldState.SeatCount).Select(seat => _seats[seat] != null ? new SeatEntry(_heroes[seat], SeatHolder.Player, _names[seat])
                : new SeatEntry(_heroes[seat], bots[seat] ? SeatHolder.Bot : SeatHolder.Nobody)).ToArray(), _isPractice);
        }

        // Whoever was told something else, or nothing of what changed on this beat.
        private void TellWhoIsWho()
        {
            var now = WhoIsWho();
            foreach (var to in _seats)
            {
                if (to == null || to.Told!.IsSame(now)) continue;
                to.Told = now;
                if (!TryEncode(new LineUpMessage(now), out int length)) return;
                Send(to, ChannelLane.Reliable, length);
            }
        }

        // Whoever has just come, and everybody of a team when something in its own table has changed. That the other one's has would betray a last hit of a
        // foe whom nobody sees. A duel has no table.
        private void TellScores()
        {
            if (!_hasUnits) return;
            foreach (var to in _seats)
            {
                if (to == null) continue;
                var now = _scoresNow[(int)World.Heroes[to.Seat].Team];
                if (to.ToldScores == now) continue;
                to.ToldScores = now;
                if (!TryEncode(now, out int length)) return;
                Send(to, ChannelLane.Reliable, length);
            }
        }

        private static RefuseReason? Take(Connection from, SnapshotAckMessage ack)
        {
            from.Baselines.Take(ack);
            return null;
        }

        private RefuseReason? Take(Connection from, CommandMessage message, List<StampedCommand> arrived)
        {
            if (message.MatchId != _settings.MatchId) return RefuseReason.WrongMatch;
            long highest = SpareCommands + CommandsPerTick * (_beat - from.Since);
            foreach (var intent in message.Commands)
            {
                if (intent.Sequence > highest || (long)from.FirstSequence + intent.Sequence > int.MaxValue) return RefuseReason.SequenceJump;
            }
            // Before the start nothing can answer a command. The client repeats it until then.
            if (State != HostState.Playing) return null;

            foreach (var intent in message.Commands)
            {
                // Every connection counts from 1. The seat goes on where the connection before it stopped.
                int sequence = from.FirstSequence + intent.Sequence;
                if (sequence <= _lastSequence[from.Seat]) continue;
                if (World.Heroes[from.Seat].IsAlive) _played[from.Seat] = true;
                _lastSequence[from.Seat] = sequence;
                // The numbers of minions are his team's own. Whether he may attack who it is, the rules decide.
                // A lane, an item or a setting is nobody, though it has the number of a hero.
                int target = intent.Verb == Verb.PingLane || intent.Verb == Verb.HitBack || ShopOrder.Is(intent.Verb) ? intent.TargetId : _views[(int)World.Heroes[from.Seat].Team].IdOf(intent.TargetId);
                arrived.Add(new StampedCommand(World.Tick, new Command(from.Seat, sequence, intent.ClientTick, intent.Verb, target, intent.AimXMm, intent.AimYMm)));
            }
            return null;
        }

        private void Look(IReadOnlyList<UnitDeath>? deaths = null)
        {
            foreach (var view in _views) view.Look(World, _wasAlive, deaths);
        }

        // Whoever is not there holds no button. A connection counts as lost only after ten seconds, and a claim takes two. As an order of his own it is in the
        // replay too.
        private void LetGoForTheLost(List<StampedCommand> arrived)
        {
            foreach (var claim in World.SmithMemory.Claims)
            {
                int seat = claim.HeroId - EntityIds.FirstHero;
                var held = _seats[seat];
                if (held != null ? _beat - held.Heard < SilentTicks : BotSeats[seat]) continue;
                // The number is one that he did not use himself. When he is heard again, his next one comes after it.
                if (held != null) held.FirstSequence++;
                arrived.Add(new StampedCommand(World.Tick, new Command(seat, ++_lastSequence[seat], 0, Verb.LetGo, EntityIds.None, 0, 0)));
            }
        }

        // Whether his hero hits back was his own choice. A bot decides every blow itself. When he returns, his client says it again, as after every join.
        private void ForgetSettingsOfTheGone(List<StampedCommand> arrived)
        {
            for (int seat = 0; seat < WorldState.SeatCount; seat++)
                if (BotSeats[seat] && World.Seats[seat].HitsBack)
                    arrived.Add(new StampedCommand(World.Tick, new Command(seat, ++_lastSequence[seat], 0, Verb.HitBack, EntityIds.None, 0, 0)));
        }

        private void Step(List<StampedCommand> arrived)
        {
            if (_bots != null)
            {
                foreach (var order in _bots.Think(World, TakenSeats))
                {
                    // A player who comes back counts on from here.
                    _lastSequence[order.Command.Seat] = order.Command.Sequence;
                    arrived.Add(order);
                }
            }
            ForgetSettingsOfTheGone(arrived);
            LetGoForTheLost(arrived);
            TickData tick;
            var before = World.Status;
            try
            {
                tick = _recorder.Step(arrived);
            }
            catch (Exception e)
            {
                _log(Invariant($"Tick {_recorder.Fault?.Tick ?? World.Tick} failed: {Describe(e)}"));
                if (_recorder.Fault is RecorderFault fault) LogCommands(fault);
                // The heroes have half moved, and the last snapshot shows them there.
                Look();
                Finish(MatchOutcome.Void, FinishReason.ServerFault);
                return;
            }

            _attacks.Take(World, tick.Events);
            _scores.Add(World, tick);
            Look(tick.Deaths);
            for (int team = 0; team < _scoresNow.Length; team++)
            {
                _scores.Look(World, _views[team]);
                var now = _scores.For((Team)team);
                if (!now.IsSame(_scoresNow[team])) _scoresNow[team] = now;
            }
            foreach (var rejection in tick.Rejections) TellRefused(rejection.Seat, rejection.Sequence, OrderRefusedMessage.ReasonOf(rejection.Reason));
            foreach (var refusal in tick.CastRefusals) TellRefused(refusal.Seat, refusal.Sequence, OrderRefusedMessage.ReasonOf(refusal.Reason));
            foreach (var refusal in tick.ShopRefusals) TellRefused(refusal.Seat, refusal.Sequence, OrderRefusedMessage.ReasonOf(refusal.Reason));
            foreach (var simEvent in tick.Events)
            {
                Tally.Add(CombatEventMessage.From(simEvent));
                foreach (var view in _views)
                {
                    if (!(view.Tell(simEvent) is CombatEventMessage told)) continue;
                    if (!TryEncode(told, out int length)) return;
                    foreach (var hero in World.Heroes)
                        if (hero.Team == view.Team && _seats[hero.Seat] is Connection to) Send(to, ChannelLane.Reliable, length);
                }
            }

            foreach (var said in tick.SmithEvents)
            {
                foreach (var view in _views)
                {
                    if (!(view.Tell(said, World.Tick - 1) is SmithEventMessage told)) continue;
                    if (!TryEncode(told, out int length)) return;
                    foreach (var hero in World.Heroes)
                        if (hero.Team == view.Team && _seats[hero.Seat] is Connection to) Send(to, ChannelLane.Reliable, length);
                }
            }

            foreach (var announcement in tick.Announcements)
            {
                foreach (var hero in World.Heroes)
                {
                    // Also counted for an empty seat, so that whoever sits down there later goes on in the same numbers.
                    if (!(_views[(int)hero.Team].Tell(announcement, hero.Seat) is AnnouncementMessage told)) continue;
                    if (!(_seats[hero.Seat] is Connection to)) continue;
                    if (!TryEncode(told, out int length)) return;
                    Send(to, ChannelLane.Reliable, length);
                }
            }

            _emptyTicks = _seats.All(s => s == null) ? _emptyTicks + 1 : 0;
            // With gates and cores the rules say who has won, and a dead hero comes back.
            bool blueLost = !_hasUnits && HasLost(Team.Blue), redLost = !_hasUnits && HasLost(Team.Red);
            NoteWhoLives();
            if (World.IsOver) Finish(OutcomeOf(World.Status), ReasonOf(before));
            else if (blueLost && redLost) Finish(MatchOutcome.Draw, FinishReason.HeroDefeated);
            else if (blueLost) Finish(MatchOutcome.RedWins, FinishReason.HeroDefeated);
            else if (redLost) Finish(MatchOutcome.BlueWins, FinishReason.HeroDefeated);
            else if (World.Tick >= _settings.TickLimit) Finish(MatchOutcome.Draw, FinishReason.TimeLimit);
            else if (_emptyTicks >= _settings.AbandonTicks) Finish(MatchOutcome.Void, FinishReason.Abandoned);
        }

        private static MatchOutcome OutcomeOf(MatchStatus status) => status switch
        {
            MatchStatus.BlueWins => MatchOutcome.BlueWins,
            MatchStatus.RedWins => MatchOutcome.RedWins,
            MatchStatus.Draw => MatchOutcome.Draw,
            _ => throw new ArgumentOutOfRangeException(nameof(status), status, "The match goes on."),
        };

        // Structures take no damage any more in overtime, so whoever wins then has the ring.
        private FinishReason ReasonOf(MatchStatus before)
        {
            if (Array.Exists(World.Structures, s => s.Kind == UnitKind.Core && !s.IsAlive)) return FinishReason.CoreDestroyed;
            if (World.Status == MatchStatus.Draw) return FinishReason.OvertimeDraw;
            return before == MatchStatus.Overtime ? FinishReason.RingCaptured : FinishReason.TimeScore;
        }

        // They are not in the replay. Played to its end and then given these, it gets the crash again.
        private void LogCommands(RecorderFault fault)
        {
            if (fault.Commands.Count == 0) _log("No command arrived for that tick.");
            for (int i = 0; i < fault.Commands.Count; i++)
            {
                var c = fault.Commands[i].Command;
                _log(Invariant($"command {i + 1} of {fault.Commands.Count}: arrival tick {fault.Commands[i].AcceptedTick}, seat {c.Seat}, sequence {c.Sequence}, client tick {c.ClientTick}, ")
                    + Invariant($"verb {c.Verb} ({(int)c.Verb}), target {c.TargetId}, aim {c.AimXMm} {c.AimYMm}"));
            }
        }

        // Only to the player who gave the order, in the numbers of the connection he gave it on.
        private void TellRefused(int seat, int seatSequence, OrderRefusal reason)
        {
            var to = _seats[seat];
            int sequence = to == null ? 0 : seatSequence - to.FirstSequence;
            // Below 1: an order from before a rejoin, such as a cast that was kept for later.
            if (to == null || sequence < 1 || to.Replies == 0) return;
            to.Replies--;
            if (TryEncode(new OrderRefusedMessage(sequence, reason), out int length)) Send(to, ChannelLane.Reliable, length);
        }

        // Only a living hero that someone has played keeps a team in the match. Without one it has lost when such a hero is dead,
        // or when one dies whose seat is held, even if that player never gave an order. The others stand at their start as targets.
        private bool HasLost(Team team)
        {
            bool anyone = false;
            foreach (var hero in World.Heroes)
            {
                if (hero.Team != team) continue;
                if (_played[hero.Seat])
                {
                    if (hero.IsAlive) return false;
                    anyone = true;
                }
                else if (!hero.IsAlive && _wasAlive[hero.Seat] && _seats[hero.Seat] != null) anyone = true;
            }
            return anyone;
        }

        private void NoteWhoLives()
        {
            foreach (var hero in World.Heroes) _wasAlive[hero.Seat] = hero.IsAlive;
        }

        private void Fault(string problem)
        {
            _log(problem);
            Finish(MatchOutcome.Void, FinishReason.ServerFault);
        }

        private void Finish(MatchOutcome outcome, FinishReason reason)
        {
            if (Result != null) return;
            Result = new FinishMessage(_settings.MatchId, outcome, reason, World.Tick, ResultsVersion);
            State = HostState.Ending;
            _endBeat = _beat;
            _log($"The match ends on tick {World.Tick}: {outcome}, {reason}");

            // The last state first and on the same lane, so whoever knows the result also knows the final HP.
            SendSnapshots(isLast: true);
            if (_hasUnits && TryEncode(_scores.Final(World), out int all)) SendToSeated(ChannelLane.Reliable, all);
            if (TryEncode(Result, out int length)) SendToSeated(ChannelLane.Reliable, length);
            foreach (var connection in _connections.ToArray())
            {
                if (connection.Seat >= 0 || connection.IsClosing) Close(connection);
                else TurnAway(connection, RefuseReason.MatchOver);
            }
        }

        // The last one is full and reliable, so that nothing it needs can be missing.
        private void SendSnapshots(bool isLast)
        {
            for (int seat = 0; seat < _seats.Length; seat++)
            {
                var to = _seats[seat];
                if (to == null) continue;
                // The client gets its own numbers back, not those of the seat. It is the highest one read, not proof of those below it.
                int answered = Math.Max(0, World.Seats[seat].LastSequence - to.FirstSequence);
                bool isUrgent = isLast;
                var view = _views[(int)World.Heroes[seat].Team].Show(World, seat, answered, _hasUnits);
                if (!isLast) view = to.Baselines.Next(view, out isUrgent);
                if (!TryEncode(view, out int length)) return;
                Send(to, isUrgent ? ChannelLane.Reliable : ChannelLane.Unreliable, length);
            }
        }

        private void SendToSeated(ChannelLane lane, int length)
        {
            foreach (var seated in _seats)
            {
                if (seated != null) Send(seated, lane, length);
            }
        }

        private void Send(Connection to, ChannelLane lane, int length)
        {
            try
            {
                // Not open is fine: the next read finds out why.
                if (to.Channel.Send(lane, _buffer.AsSpan(0, length)) == ChannelSendResult.QueueFull) Refuse(to, RefuseReason.TooSlow);
            }
            catch (Exception e)
            {
                Drop(to, Describe(e));
            }
        }

        // A message the codec refuses is a mistake in the rules or in the host, and no client's fault.
        private bool TryEncode(Message message, out int length)
        {
            var refusal = MessageCodec.Encode(message, _buffer, out length);
            if (refusal == MessageRefusal.None) return true;
            Fault($"A {message.Type} message for tick {World.Tick} cannot be sent: {refusal}");
            return false;
        }

        private void Refuse(Connection connection, RefuseReason reason)
        {
            _log($"{connection.Name} refused: {reason}");
            if (connection.Seat < 0 && AnswerFor(reason) is JoinRefusal answer && TryEncode(new JoinRefusedMessage(answer), out int length))
                Send(connection, ChannelLane.Reliable, length);
            Close(connection);
        }

        // For a connection that nobody has read yet. Its channel may not be open, so the next reads find out when it can be told.
        private void TurnAway(Connection connection, RefuseReason reason)
        {
            connection.TurnedAway = reason;
            if (_connections.Count > MaxConnections) Drop(connection, reason.ToString());
        }

        // Null for what no honest client does. Whoever does that is not owed an answer.
        private static JoinRefusal? AnswerFor(RefuseReason reason) => reason switch
        {
            RefuseReason.WrongProtocol => JoinRefusal.WrongVersion,
            RefuseReason.WrongBuild => JoinRefusal.WrongVersion,
            RefuseReason.WrongRules => JoinRefusal.WrongRules,
            RefuseReason.WrongMatch => JoinRefusal.WrongMatch,
            RefuseReason.BadToken => JoinRefusal.BadToken,
            RefuseReason.SeatTaken => JoinRefusal.SeatTaken,
            RefuseReason.MatchFull => JoinRefusal.MatchFull,
            RefuseReason.MatchOver => JoinRefusal.MatchOver,
            RefuseReason.Crowded => JoinRefusal.ServerBusy,
            _ => null,
        };

        private void Close(Connection connection)
        {
            if (connection.IsClosing) return;
            FreeSeat(connection);
            connection.IsClosing = true;
            connection.Since = _beat;
            try { connection.Channel.Close(); }
            catch (Exception e) { Drop(connection, Describe(e)); }
        }

        private void Drop(Connection connection, string? why)
        {
            if (why != null) _log($"{connection.Name} dropped: {why}");
            FreeSeat(connection);
            connection.IsClosing = true;
            _connections.Remove(connection);
            try { connection.Channel.Dispose(); }
            catch (Exception e) { _log($"{connection.Name} did not go quietly: {Describe(e)}"); }
        }

        private void FreeSeat(Connection connection)
        {
            if (connection.Seat >= 0 && _seats[connection.Seat] == connection) _seats[connection.Seat] = null;
        }

        private static string Invariant(FormattableString text) => text.ToString(CultureInfo.InvariantCulture);

        private static string Describe(Exception e) => $"{e.GetType().Name}: {e.Message}";

        private sealed class Connection
        {
            public Connection(IChannel channel, int number, long since)
            {
                Channel = channel;
                Name = $"client {number}";
                Since = since;
            }

            public IChannel Channel { get; }
            public string Name { get; }

            /// <summary>-1 before the join.</summary>
            public int Seat { get; set; } = -1;

            /// <summary>The beat on which it arrived, then of its join, then of its close.</summary>
            public long Since { get; set; }

            /// <summary>The beat on which its last message was read.</summary>
            public long Heard { get; set; }

            /// <summary>Who is who, as it was told last. Null before the join.</summary>
            public LineUp? Told { get; set; }

            /// <summary>The table it was told last.</summary>
            public ScoresMessage? ToldScores { get; set; }

            /// <summary>What the seat had counted to before this connection, and one more for each order that the host gave in its place.</summary>
            public int FirstSequence { get; set; }

            /// <summary>New for each connection, so whoever rejoins starts with a full view.</summary>
            public Baselines Baselines { get; } = new Baselines();

            /// <summary>Ticks in a row with more waiting than was read.</summary>
            public int FullTicks { get; set; }

            /// <summary>Set when it will not get a seat, whatever it asks for.</summary>
            public RefuseReason? TurnedAway { get; set; }

            /// <summary>Refused orders it can still be told about now.</summary>
            public int Replies { get; set; } = ReplyBurst;

            public bool IsClosing { get; set; }
        }
    }
}
