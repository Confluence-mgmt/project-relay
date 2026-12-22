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

        private readonly ulong _matchId;
        private readonly List<SnapshotMessage> _recent = new List<SnapshotMessage>();
        private readonly Queue<CombatEventMessage> _events = new Queue<CombatEventMessage>();
        private readonly Queue<OrderRefusedMessage> _refusals = new Queue<OrderRefusedMessage>();
        private int _lastEventNumber;

        public ClientState(ulong matchId) => _matchId = matchId;

        /// <summary>The seat the server gave to this player. Null until it answered.</summary>
        public int? Seat { get; private set; }

        /// <summary>Why the server gave no seat. Null when it did, or did not say.</summary>
        public JoinRefusal? JoinRefusal { get; private set; }

        /// <summary>The truth as far as this client knows, HP included. Null before the first one.</summary>
        public SnapshotMessage? Newest => _recent.Count == 0 ? null : _recent[_recent.Count - 1];

        /// <summary>
        /// The last few snapshots, oldest first, for drawing movement between two of them (SPEC section 21: 2 snapshots behind).
        /// Lost ones are missing, so go by <see cref="SnapshotMessage.Tick"/>, not by position in the list.
        /// </summary>
        public IReadOnlyList<SnapshotMessage> Recent => _recent;

        /// <summary>Null until the server ends the match.</summary>
        public FinishMessage? Result { get; private set; }

        /// <summary>The first answer to the join counts. False for any other.</summary>
        public bool Apply(SeatMessage seat)
        {
            if (Seat != null || JoinRefusal != null) return false;
            Seat = seat.Seat;
            return true;
        }

        /// <summary>The first answer to the join counts. False for any other.</summary>
        public bool Apply(JoinRefusedMessage refused)
        {
            if (Seat != null || JoinRefusal != null) return false;
            JoinRefusal = refused.Reason;
            return true;
        }

        public void Apply(OrderRefusedMessage refused)
        {
            if (_refusals.Count == MaxWaitingRefusals) _refusals.Dequeue();
            _refusals.Enqueue(refused);
        }

        /// <summary>False when it is not newer than what is known. Then nothing changes.</summary>
        public bool Apply(SnapshotMessage snapshot)
        {
            if (Newest != null && snapshot.Tick <= Newest.Tick) return false;
            if (_recent.Count == RecentCount) _recent.RemoveAt(0);
            _recent.Add(snapshot);
            return true;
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
        /// Takes the next order the server did not carry out, for a sound or a message. Each one comes out once.
        /// A player who gives refused orders very fast is not told about all of them, so never wait for one:
        /// <see cref="SnapshotMessage.LastSequence"/> says how far the server has read. It is only the highest number read, whether
        /// that order was carried out or refused. It does not prove that every order below it arrived: when two packets in a row
        /// are lost, those that were only in them never do.
        /// </summary>
        public bool TryTakeRefusal(out OrderRefusedMessage? refused) => _refusals.TryDequeue(out refused);
    }
}
