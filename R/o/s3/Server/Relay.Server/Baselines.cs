using System.Collections.Generic;
using Relay.Protocol;
using Relay.Sim;

namespace Relay.Server
{
    /// <summary>
    /// Decides for one connection whether a snapshot goes out in full or as what changed since a full one (SPEC sections 21 and 39).
    /// Only a full one that this client says it has is built on. Until it says so, all are full.
    /// </summary>
    internal sealed class Baselines
    {
        /// <summary>Two seconds.</summary>
        public const int FullEveryTicks = 2 * Simulation.TicksPerSecond;

        // An answer that takes longer than this many full ones comes too late, and a newer one will do.
        private const int MaxWaiting = 64;
        private const int ReliableEveryTicks = Simulation.TicksPerSecond;

        private readonly List<SnapshotMessage> _waiting = new List<SnapshotMessage>(); // sent in full and not acknowledged, oldest first
        private SnapshotMessage? _held;
        private int _lastFullTick;
        private int? _lastReliableTick;

        /// <param name="now">The full view of the player.</param>
        /// <param name="isUrgent">True when it should go on the reliable lane: the client has nothing to build on.</param>
        public SnapshotMessage Next(SnapshotMessage now, out bool isUrgent)
        {
            isUrgent = false;
            // Before the start the tick stands still, and so does everything else.
            if (_held != null && _held.Tick < now.Tick && now.Tick - _lastFullTick < FullEveryTicks)
            {
                var delta = now.DeltaFrom(_held);
                // In the biggest fights nearly everything has changed, and saying so on top can make it longer than a full one.
                if (MessageCodec.Fits(delta)) return delta;
            }

            if (_held == null && (_lastReliableTick == null || now.Tick - _lastReliableTick >= ReliableEveryTicks))
            {
                isUrgent = true;
                _lastReliableTick = now.Tick;
            }
            _lastFullTick = now.Tick;
            if (_waiting.Count > 0 && _waiting[_waiting.Count - 1].Tick == now.Tick || _held?.Tick == now.Tick) return now;
            if (_waiting.Count == MaxWaiting) _waiting.RemoveAt(0);
            _waiting.Add(now);
            return now;
        }

        /// <summary>The client may say anything. All it can change is which of the snapshots it was sent the next ones build on.</summary>
        public void Take(SnapshotAckMessage ack)
        {
            if (ack.Tick == SnapshotAckMessage.NeedsFull)
            {
                _held = null;
                return;
            }
            int index = _waiting.FindIndex(s => s.Tick == ack.Tick);
            if (index < 0) return;
            _held = _waiting[index];
            _waiting.RemoveRange(0, index + 1);
        }
    }
}
