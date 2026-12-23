using System;
using System.Collections.Generic;
using System.Linq;
using Relay.Protocol;

namespace Relay.Service
{
    /// <summary>
    /// Stands between the network and the match. The match believes whoever names a seat (<see cref="SeatToken"/>). Here he has to show a token from the
    /// service first, and then this says his seat for him. A token works once, for its seat, until its time is over.
    /// </summary>
    internal sealed class SeatGate
    {
        private sealed record Ticket(int Seat, string Name, long EndsAt);

        private readonly Dictionary<string, Ticket> _tickets = new(); // by the hash of the token
        private readonly Dictionary<int, Channel> _holders = new();
        private readonly byte[] _buffer = new byte[MessageCodec.MaxMessageBytes];
        private long _now;

        /// <summary>A new one for a seat replaces the one before.</summary>
        public void Expect(int seat, string name, string hash, long lifeMs, long nowMs)
        {
            foreach (string old in _tickets.Where(t => t.Value.Seat == seat).Select(t => t.Key).ToArray()) _tickets.Remove(old);
            _tickets[hash] = new Ticket(seat, name, nowMs + lifeMs);
        }

        public IChannel Guard(IChannel channel) => new Channel(this, channel);

        /// <summary>The same join as the match wants it, or one that it refuses.</summary>
        private byte[]? Check(ReadOnlySpan<byte> message, Channel from)
        {
            // Whatever else comes first, the match knows how to refuse.
            if (MessageCodec.Decode(message, MessageSender.Client, out var decoded) != MessageRefusal.None || decoded is not JoinMessage join) return null;
            byte[] seatToken = Array.Empty<byte>();
            string name = "";
            if (_tickets.Remove(Secrets.HashOf(join.Token.Span), out var ticket) && _now < ticket.EndsAt)
            {
                // Whoever comes back is the same person, so the connection before is over (SPEC section 22).
                if (_holders.TryGetValue(ticket.Seat, out var before))
                {
                    before.CutOff();
                    from.WaitsFor = before;
                }
                _holders[ticket.Seat] = from;
                (seatToken, name) = (SeatToken.For(ticket.Seat), ticket.Name);
            }
            var checkedJoin = new JoinMessage(join.Build, join.RulesHash, join.MatchId, seatToken, name);
            return MessageCodec.Encode(checkedJoin, _buffer, out int length) == MessageRefusal.None ? _buffer.AsSpan(0, length).ToArray() : null;
        }

        private sealed class Channel : IChannel
        {
            private readonly SeatGate _gate;
            private readonly IChannel _inner;
            private bool _isPast, _isCutOff, _isDisposed;
            private ChannelMessage? _held;

            public Channel(SeatGate gate, IChannel inner) => (_gate, _inner) = (gate, inner);

            /// <summary>The match has to notice first that this one is gone, or the seat is still taken.</summary>
            public Channel? WaitsFor { get; set; }

            public ChannelState State => _isCutOff ? ChannelState.Closed : _inner.State;
            public ChannelCloseReason CloseReason => _isCutOff ? ChannelCloseReason.Local : _inner.CloseReason;

            public void CutOff() => _isCutOff = true;

            public void Poll(long nowMs)
            {
                _gate._now = Math.Max(_gate._now, nowMs);
                _inner.Poll(nowMs);
            }

            public ChannelSendResult Send(ChannelLane lane, ReadOnlySpan<byte> message) => _isCutOff ? ChannelSendResult.NotOpen : _inner.Send(lane, message);

            public bool TryReceive(out ChannelMessage message)
            {
                message = default;
                if (_isCutOff) return false;
                if (_held == null)
                {
                    if (!_inner.TryReceive(out message)) return false;
                    // Only the first one can be a join. The match refuses another.
                    if (_isPast) return true;
                    _isPast = true;
                    _held = _gate.Check(message.Payload.Span, this) is byte[] join ? new ChannelMessage(message.Lane, join) : message;
                }
                if (WaitsFor is { _isDisposed: false })
                {
                    message = default;
                    return false;
                }
                (message, _held, WaitsFor) = (_held.Value, null, null);
                return true;
            }

            public void Close() => _inner.Close();

            public void Dispose()
            {
                _isDisposed = true;
                foreach (var (seat, holder) in _gate._holders)
                {
                    if (holder != this) continue;
                    _gate._holders.Remove(seat);
                    break;
                }
                _inner.Dispose();
            }
        }
    }
}
