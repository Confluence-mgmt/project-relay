using System;

namespace Relay.DevNet
{
    /// <summary>How bad the pretend internet is. Applied to each direction on its own.</summary>
    public sealed class LinkConditions
    {
        public static readonly LinkConditions Perfect = new LinkConditions();

        /// <param name="delayMs">One way. A 140 ms round trip is 70 here.</param>
        /// <param name="jitterMs">Up to this much extra delay, different each time. On its own it keeps the order.</param>
        /// <param name="lossPerThousand">Datagrams dropped out of every 1,000. 2% is 20.</param>
        /// <param name="reorderPerThousand">Datagrams held back out of every 1,000, so later ones can pass them.</param>
        /// <param name="reorderHoldMs">How long a held datagram waits on top of its delay.</param>
        public LinkConditions(int delayMs = 0, int jitterMs = 0, int lossPerThousand = 0, int reorderPerThousand = 0, int reorderHoldMs = 50)
        {
            DelayMs = InRange(delayMs, 60_000, nameof(delayMs));
            JitterMs = InRange(jitterMs, 60_000, nameof(jitterMs));
            LossPerThousand = InRange(lossPerThousand, 1000, nameof(lossPerThousand));
            ReorderPerThousand = InRange(reorderPerThousand, 1000, nameof(reorderPerThousand));
            ReorderHoldMs = InRange(reorderHoldMs, 60_000, nameof(reorderHoldMs));
        }

        public int DelayMs { get; }
        public int JitterMs { get; }
        public int LossPerThousand { get; }
        public int ReorderPerThousand { get; }
        public int ReorderHoldMs { get; }

        private static int InRange(int value, int max, string name) =>
            value >= 0 && value <= max ? value : throw new ArgumentOutOfRangeException(name, value, $"Must be 0 to {max}.");
    }
}
