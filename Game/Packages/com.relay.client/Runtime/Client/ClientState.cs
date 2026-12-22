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

        private readonly ulong _matchId;
        private readonly List<SnapshotMessage> _recent = new List<SnapshotMessage>();
        private readonly Queue<CombatEventMessage> _events = new Queue<CombatEventMessage>();
        private int _lastEventNumber;

        public ClientState(ulong matchId) => _matchId = matchId;

        /// <summary>The truth as far as this client knows, HP included. Null before the first one.</summary>
        public SnapshotMessage? Newest => _recent.Count == 0 ? null : _recent[_recent.Count - 1];

        /// <summary>
        /// The last few snapshots, oldest first, for drawing movement between two of them (SPEC section 21: 2 snapshots behind).
        /// Lost ones are missing, so go by <see cref="SnapshotMessage.Tick"/>, not by position in the list.
        /// </summary>
        public IReadOnlyList<SnapshotMessage> Recent => _recent;

        /// <summary>Null until the server ends the match.</summary>
        public FinishMessage? Result { get; private set; }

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
    }
}
