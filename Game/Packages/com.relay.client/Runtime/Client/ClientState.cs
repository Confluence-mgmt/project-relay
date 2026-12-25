using System.Collections.Generic;
using Relay.Protocol;

namespace Relay.Client
{
    /// <summary>
    /// The match as this client was told it. It only stores what the server sent: nothing here works out HP, hits or results,
    /// and a combat event never changes a snapshot.
    /// </summary>
    public sealed class ClientState
    {
        /// <summary>How many snapshots <see cref="Recent"/> keeps: half a second.</summary>
        public const int RecentCount = 8;

        /// <summary>Events that wait to be taken. After that the oldest are dropped.</summary>
        public const int MaxWaitingEvents = 1024;

        /// <summary>Refusals that wait to be taken. After that the oldest are dropped.</summary>
        public const int MaxWaitingRefusals = 32;

        /// <summary>Announcements that wait to be taken. After that the oldest are dropped.</summary>
        public const int MaxWaitingAnnouncements = 256;

        /// <summary>Events of the Smith that wait to be taken. After that the oldest are dropped.</summary>
        public const int MaxWaitingSmithEvents = 64;

        // Full snapshots that a delta may build on. The server goes on to a newer one as soon as it knows that this client has it.
        private const int MaxBaselines = 64;

        private readonly ulong _matchId;
        private readonly List<SnapshotMessage> _baselines = new List<SnapshotMessage>(); // oldest first
        private int? _ack;
        private readonly SnapshotPool _pool = new SnapshotPool();
        private readonly List<SnapshotMessage> _recent = new List<SnapshotMessage>();
        private readonly Queue<CombatEventMessage> _events = new Queue<CombatEventMessage>();
        private readonly Queue<OrderRefusedMessage> _refusals = new Queue<OrderRefusedMessage>();
        private readonly Queue<AnnouncementMessage> _announcements = new Queue<AnnouncementMessage>();
        private readonly Queue<SmithEventMessage> _smithEvents = new Queue<SmithEventMessage>();
        private int _lastEventNumber, _lastAnnouncementNumber, _lastSmithNumber;

        public ClientState(ulong matchId) => _matchId = matchId;

        /// <summary>The seat the server gave to this player. Null until it answered.</summary>
        public int? Seat { get; private set; }

        /// <summary>Who is who, as the server said last. Null until it answered the join.</summary>
        public LineUp? LineUp { get; private set; }

        /// <summary>What everybody did, as the server said last. Null before that, and in a duel.</summary>
        public ScoresMessage? Scores { get; private set; }

        /// <summary>Why the server gave no seat. Null when it did, or did not say.</summary>
        public JoinRefusal? JoinRefusal { get; private set; }

        /// <summary>
        /// The number of a hero in the match that this game does not know, 0 when the server did not say who somebody is. Then this client has left again,
        /// because it would draw and predict the wrong hero. Null when all is well.
        /// </summary>
        public int? UnknownHero { get; private set; }

        /// <summary>
        /// The truth as far as this client knows, HP included. Null before the first one. Always full, however it was sent.
        /// An enemy who is not seen now is not in it.
        /// </summary>
        public SnapshotMessage? Newest => _recent.Count == 0 ? null : _recent[_recent.Count - 1];

        /// <summary>
        /// The last few snapshots, oldest first, for drawing movement between two of them (SPEC section 21: 2 snapshots behind).
        /// Lost ones are missing, so go by <see cref="SnapshotMessage.Tick"/>, not by position in the list.
        /// <para>One that has left this list is written over by a later one. Whoever keeps one for longer than a frame takes a <see cref="SnapshotMessage.Copy"/>.</para>
        /// </summary>
        public IReadOnlyList<SnapshotMessage> Recent => _recent;

        /// <summary>Null until the server ends the match.</summary>
        public FinishMessage? Result { get; private set; }

        /// <summary>The first answer to the join counts. False for any other.</summary>
        public bool Apply(SeatMessage seat)
        {
            if (Seat != null || JoinRefusal != null || UnknownHero != null) return false;
            Seat = seat.Seat;
            LineUp = seat.LineUp;
            return true;
        }

        /// <summary>The first answer to the join counts. False for any other.</summary>
        public bool Apply(JoinRefusedMessage refused)
        {
            if (Seat != null || JoinRefusal != null || UnknownHero != null) return false;
            JoinRefusal = refused.Reason;
            return true;
        }

        /// <summary>The match has a hero that this game does not know, so the seat is given up again.</summary>
        internal void GiveUpSeat(int hero)
        {
            Seat = null;
            UnknownHero = hero;
        }

        /// <summary>False when it comes before the seat, or names other heroes: nobody changes his hero during a match.</summary>
        public bool Apply(LineUpMessage change)
        {
            if (LineUp == null || Seat == null || !LineUp.HasSameHeroes(change.LineUp)) return false;
            LineUp = change.LineUp;
            return true;
        }

        /// <summary>False when it comes before the seat, or after the final one.</summary>
        public bool Apply(ScoresMessage scores)
        {
            if (Seat == null || Scores?.IsFinal == true) return false;
            Scores = scores;
            return true;
        }

        public void Apply(OrderRefusedMessage refused)
        {
            if (_refusals.Count == MaxWaitingRefusals) _refusals.Dequeue();
            _refusals.Enqueue(refused);
        }

        /// <summary>
        /// False when it is not newer than what is known, or when what it builds on is not here. Then what is known stays.
        /// See <see cref="TryTakeAck"/> for what to answer.
        /// </summary>
        public bool Apply(SnapshotMessage snapshot)
        {
            bool isNew = TryApply(snapshot);
            Drop(snapshot); // a delta has done its work, and a late one may be of no use
            return isNew;
        }

        /// <summary>For <see cref="MessageCodec.Decode(System.ReadOnlySpan{byte}, MessageSender, SnapshotPool, out Message)"/>.</summary>
        internal SnapshotPool Pool => _pool;

        // Only one that is in neither list may be written over.
        private void Drop(SnapshotMessage snapshot)
        {
            if (!_recent.Contains(snapshot) && !_baselines.Contains(snapshot)) _pool.GiveBack(snapshot);
        }

        private void DropFirst(List<SnapshotMessage> list)
        {
            var first = list[0];
            list.RemoveAt(0);
            Drop(first);
        }

        private bool TryApply(SnapshotMessage snapshot)
        {
            // A full one that comes late can still be built on.
            if (snapshot.IsFull) Remember(snapshot);
            if (Newest != null && snapshot.Tick <= Newest.Tick) return false;
            if (!snapshot.IsFull)
            {
                SnapshotMessage? baseline = null;
                foreach (var one in _baselines)
                    if (one.Tick == snapshot.BaseTick) baseline = one;
                if (baseline == null)
                {
                    _ack = SnapshotAckMessage.NeedsFull;
                    return false;
                }
                while (_baselines[0].Tick < baseline.Tick) DropFirst(_baselines);
                // The server does not know yet that there is a newer one here. The answer was lost, or is on its way.
                int newest = _baselines[_baselines.Count - 1].Tick;
                if (newest > baseline.Tick) _ack = newest;
                snapshot = _pool.Apply(snapshot, baseline);
            }
            if (_recent.Count == RecentCount) DropFirst(_recent);
            _recent.Add(snapshot);
            return true;
        }

        private void Remember(SnapshotMessage full)
        {
            int place = _baselines.Count;
            while (place > 0 && _baselines[place - 1].Tick >= full.Tick) place--;
            // Only before the start does a tick come twice, and then nothing has changed.
            if (place == _baselines.Count || _baselines[place].Tick != full.Tick) _baselines.Insert(place, full);
            if (_baselines.Count > MaxBaselines) DropFirst(_baselines);
            _ack = _baselines[_baselines.Count - 1].Tick;
        }

        /// <summary>What to tell the server about the snapshots that arrived since the last call. False when there is nothing to say. Send it at once: the next call writes over it.</summary>
        public bool TryTakeAck(out SnapshotAckMessage? ack)
        {
            ack = _ack is int tick ? _pool.AckOf(tick) : null;
            _ack = null;
            return ack != null;
        }

        /// <summary>False for a copy. The reliable lane keeps the order, so a number that is not higher was here before.</summary>
        public bool Apply(CombatEventMessage combatEvent)
        {
            if (combatEvent.Number <= _lastEventNumber) return false;
            _lastEventNumber = combatEvent.Number;
            if (_events.Count == MaxWaitingEvents) _events.Dequeue();
            _events.Enqueue(combatEvent);
            return true;
        }

        /// <summary>False for a copy, as for the combat events.</summary>
        public bool Apply(AnnouncementMessage announcement)
        {
            if (announcement.Number <= _lastAnnouncementNumber) return false;
            _lastAnnouncementNumber = announcement.Number;
            if (_announcements.Count == MaxWaitingAnnouncements) _announcements.Dequeue();
            _announcements.Enqueue(announcement);
            return true;
        }

        /// <summary>False for a copy, as for the combat events.</summary>
        public bool Apply(SmithEventMessage said)
        {
            if (said.Number <= _lastSmithNumber) return false;
            _lastSmithNumber = said.Number;
            if (_smithEvents.Count == MaxWaitingSmithEvents) _smithEvents.Dequeue();
            _smithEvents.Enqueue(said);
            return true;
        }

        /// <summary>
        /// Takes the next thing the Smith did, for its sound and its moment on screen. Each one comes out once, in order. How he is now, his line, his seals
        /// and who claims him, is in <see cref="SnapshotMessage.Smith"/> of <see cref="Newest"/>, also for somebody who has just come.
        /// </summary>
        public bool TryTakeSmithEvent(out SmithEventMessage? said) => _smithEvents.TryDequeue(out said);

        /// <summary>False for another match, or when the result is already known.</summary>
        public bool Apply(FinishMessage finish)
        {
            if (Result != null || finish.MatchId != _matchId) return false;
            Result = finish;
            return true;
        }

        /// <summary>Takes the next thing to show or to play a sound for. Each one comes out once.</summary>
        public bool TryTakeEvent(out CombatEventMessage? combatEvent) => _events.TryDequeue(out combatEvent);

        /// <summary>
        /// Takes the next thing to announce: a fallen hero, gold for a kill, a camp that wakes. Each one comes out once, in order.
        /// Never count gold or levels from these: <see cref="Newest"/> has them.
        /// </summary>
        public bool TryTakeAnnouncement(out AnnouncementMessage? announcement) => _announcements.TryDequeue(out announcement);

        /// <summary>
        /// Takes the next order the server did not carry out, for a sound or a message. Each one comes out once.
        /// A player who gives refused orders very fast is not told about all of them, so never wait for one:
        /// <see cref="SnapshotMessage.LastSequence"/> says how far the server has read. It is only the highest number read, whether
        /// that order was carried out or refused. It does not prove that every order below it arrived: when two packets in a row
        /// are lost, those that were only in them never do.
        /// </summary>
        public bool TryTakeRefusal(out OrderRefusedMessage? refused) => _refusals.TryDequeue(out refused);
    }
}
