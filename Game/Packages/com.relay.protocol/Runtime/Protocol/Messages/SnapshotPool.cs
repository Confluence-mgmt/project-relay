using System;
using System.Collections.Generic;
using Relay.Sim;

namespace Relay.Protocol
{
    /// <summary>
    /// Snapshots to be used again, for a client that reads fifteen a second. Whoever takes one out of it decides when nobody looks at it any more and gives it
    /// back. After that it is written over. To keep something longer, take <see cref="SnapshotMessage.Copy"/>.
    /// </summary>
    public sealed class SnapshotPool
    {
        // The one that has waited longest comes first. So whoever holds on to one a moment too long still sees the old one, mostly.
        private readonly Queue<SnapshotMessage> _free = new Queue<SnapshotMessage>();
        private readonly SnapshotAckMessage _ack = new SnapshotAckMessage(0);

        /// <summary>How many it has ever made. It stays the same when all of them come back.</summary>
        public int Made { get; private set; }

        /// <summary>One with nothing of its own in it yet.</summary>
        internal SnapshotMessage Take()
        {
            if (_free.Count > 0) return _free.Dequeue().TakenFrom(this);
            Made++;
            return new SnapshotMessage().WithRoom().TakenFrom(this);
        }

        /// <summary>The full snapshot that this delta stands for, in one of these. Give it back too.</summary>
        public SnapshotMessage Apply(SnapshotMessage delta, SnapshotMessage baseline) => delta.ApplyTo(baseline, Take());

        /// <summary>Nobody looks at it any more. Does nothing for one that was not taken from here.</summary>
        public void GiveBack(SnapshotMessage snapshot)
        {
            if (snapshot.LeaveTo(this)) _free.Enqueue(snapshot);
        }

        private BagSnapshot _bag = BagSnapshot.Empty;

        /// <summary>The same object as last time when nothing in it is different: only a purchase makes a new one.</summary>
        internal BagSnapshot BagOf(IReadOnlyList<ItemId> slots, int spentGold, int undoCount) => _bag.Is(slots, spentGold, undoCount) ? _bag : _bag = new BagSnapshot(slots, spentGold, undoCount);

        /// <summary>The one answer of this client, written over by the next call: send it at once.</summary>
        public SnapshotAckMessage AckOf(int tick) => _ack.With(tick);
    }
}
