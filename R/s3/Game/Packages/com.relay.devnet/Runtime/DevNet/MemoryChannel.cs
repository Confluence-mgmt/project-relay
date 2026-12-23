using System;
using System.Collections.Generic;

namespace Relay.DevNet
{
    /// <summary>
    /// Two joined channels inside one program, with a pretend bad connection between them.
    /// The same conditions, seed and calls always give the same delivery.
    /// </summary>
    public sealed class MemoryChannel : DevChannel
    {
        private readonly MemoryLink _out, _in;

        private MemoryChannel(bool startsConnection, MemoryLink outgoing, MemoryLink incoming) : base(1, startsConnection)
        {
            _out = outgoing;
            _in = incoming;
        }

        /// <summary>
        /// Both ends must be polled with the same clock. They start as Connecting, and connecting takes
        /// one round trip, like a real connection.
        /// </summary>
        public static (MemoryChannel Client, MemoryChannel Server) CreatePair(LinkConditions conditions, ulong seed)
        {
            if (conditions == null) throw new ArgumentNullException(nameof(conditions));
            var random = new DevRandom(seed);
            var up = new MemoryLink(conditions, random.Next());
            var down = new MemoryLink(conditions, random.Next());
            return (new MemoryChannel(true, up, down), new MemoryChannel(false, down, up));
        }

        private protected override void Transmit(byte[] datagram) => _out.Add(datagram, Now);

        private protected override void Pump()
        {
            while (_in.TryTake(Now, out var datagram)) OnDatagram(datagram);
        }

        /// <summary>One direction. It has its own random stream, so the other direction cannot disturb it.</summary>
        private sealed class MemoryLink
        {
            private readonly LinkConditions _conditions;
            private readonly DevRandom _random;
            private readonly List<(long Due, byte[] Datagram)> _travelling = new List<(long, byte[])>();
            private long _lastDue = long.MinValue;

            public MemoryLink(LinkConditions conditions, ulong seed)
            {
                _conditions = conditions;
                _random = new DevRandom(seed);
            }

            public void Add(byte[] datagram, long now)
            {
                // Always three draws, so changing one condition does not reshuffle the others.
                var lost = _random.Below(1000) < _conditions.LossPerThousand;
                var held = _random.Below(1000) < _conditions.ReorderPerThousand;
                var due = now + _conditions.DelayMs + _random.Below(_conditions.JitterMs + 1);
                if (lost) return;

                due = Math.Max(due, _lastDue);
                if (held) due += _conditions.ReorderHoldMs;
                else _lastDue = due;

                var at = _travelling.Count;
                while (at > 0 && _travelling[at - 1].Due > due) at--;
                _travelling.Insert(at, (due, datagram));
            }

            public bool TryTake(long now, out byte[] datagram)
            {
                datagram = Array.Empty<byte>();
                if (_travelling.Count == 0 || _travelling[0].Due > now) return false;
                datagram = _travelling[0].Datagram;
                _travelling.RemoveAt(0);
                return true;
            }
        }

        /// <summary>SplitMix64. Only for the pretend network. The simulation has its own.</summary>
        private sealed class DevRandom
        {
            private ulong _state;

            public DevRandom(ulong seed) => _state = seed;

            public ulong Next()
            {
                unchecked
                {
                    _state += 0x9E3779B97F4A7C15UL;
                    var z = _state;
                    z = (z ^ (z >> 30)) * 0xBF58476D1CE4E5B9UL;
                    z = (z ^ (z >> 27)) * 0x94D049BB133111EBUL;
                    return z ^ (z >> 31);
                }
            }

            public int Below(int limit) => (int)(Next() % (ulong)limit);
        }
    }
}
