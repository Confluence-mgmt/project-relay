using System;
using System.Collections.Generic;
using System.Linq;
using Relay.Protocol;

namespace Relay.Service
{
    /// <summary>
    /// Stands between the network and the match. The match believes whoever names a seat (<see cref="SeatToken"/>). Here he has to show a token from the
    /// service first, and then this says his seat for him. A token works once, for its seat, until its time is over.
    /// <para>Whoever has shown none never gets as far as the match. So he can neither fill it up nor make it write into the log.</para>
    /// </summary>
    internal sealed class SeatGate
    {
        /// <summary>More than these have not said anything yet: the oldest go. An honest one waits for a few hundredths of a second.</summary>
        public const int MostWaiting = 256;

        private const long SilentMs = 5_000, GoodbyeMs = 2_000;

        private sealed record Ticket(int Seat, string Name, long EndsAt, ulong Steam);

        private sealed record Stranger(IChannel Channel, long Since, bool IsRefused, ulong Steam);

        private readonly Dictionary<string, Ticket> _tickets = new(); // by the hash of the token
        private readonly HashSet<ulong> _expected = new();
        private readonly Holder?[] _holders = new Holder?[Relay.Sim.WorldState.SeatCount];
        private readonly List<Stranger> _strangers = new(); // the oldest first
        private readonly List<Holder> _next = new();
        private readonly byte[] _buffer = new byte[MessageCodec.MaxMessageBytes];
        private int _count;

        public int WaitingCount => _strangers.Count;

        /// <summary>A new one for a seat replaces the one before.</summary>
        /// <param name="steam">Only this Steam account may use it. 0 in a match without Steam.</param>
        public void Expect(int seat, string name, string hash, long lifeMs, long nowMs, ulong steam = 0)
        {
            if (steam != 0) _expected.Add(steam);
            foreach (string old in _tickets.Where(t => t.Value.Seat == seat).Select(t => t.Key).ToArray()) _tickets.Remove(old);
            _tickets[hash] = new Ticket(seat, name, nowMs + lifeMs, steam);
        }

        /// <summary>Whether this Steam account plays here. Nobody else needs to be let near.</summary>
        public bool IsExpected(ulong steam) => _expected.Contains(steam);

        /// <param name="steam">Whose connection this is, by the word of Steam. 0 when nobody vouches for it.</param>
        public void Add(IChannel channel, long nowMs, ulong steam = 0)
        {
            _strangers.Add(new Stranger(channel, nowMs, false, steam));
            if (_strangers.Count <= MostWaiting) return;
            _strangers[0].Channel.Dispose();
            _strangers.RemoveAt(0);
        }

        /// <summary>Listens to those who wait. Call it as often as the match.</summary>
        /// <returns>Who may go on to the match now.</returns>
        public IReadOnlyList<IChannel> LetIn(long nowMs)
        {
            for (int i = _strangers.Count - 1; i >= 0; i--)
            {
                var stranger = _strangers[i];
                stranger.Channel.Poll(nowMs);
                bool isOver = nowMs - stranger.Since > (stranger.IsRefused ? GoodbyeMs : SilentMs);
                if (!stranger.IsRefused && stranger.Channel.TryReceive(out var message))
                {
                    if (Check(message, stranger, nowMs, out var why) is Holder holder)
                    {
                        _strangers.RemoveAt(i);
                        _next.Add(holder);
                        continue;
                    }
                    if (why != null && MessageCodec.Encode(new JoinRefusedMessage(why.Value), _buffer, out int length) == MessageRefusal.None)
                        stranger.Channel.Send(ChannelLane.Reliable, _buffer.AsSpan(0, length));
                    stranger.Channel.Close();
                    _strangers[i] = stranger with { Since = nowMs, IsRefused = true };
                }
                else if (isOver || stranger.Channel.State == ChannelState.Closed)
                {
                    _strangers.RemoveAt(i);
                    stranger.Channel.Dispose();
                }
            }
            // The match has to notice first that the one before is gone, or the seat is still taken.
            var ready = _next.Where(h => h.After is not { IsGone: false }).ToArray();
            foreach (var holder in ready)
            {
                _next.Remove(holder);
                holder.IsIn = true;
            }
            return ready;
        }

        /// <summary>Another number for each connection that has had this seat. 0 when nobody has shown a token for it who is still there.</summary>
        public int NumberOf(int seat) => _holders[seat] is { IsIn: true } holder ? holder.Number : 0;

        /// <param name="why">Null for whoever is not owed an answer.</param>
        private Holder? Check(ChannelMessage message, Stranger from, long nowMs, out JoinRefusal? why)
        {
            why = null;
            var refusal = MessageCodec.Decode(message.Payload.Span, MessageSender.Client, out var decoded);
            if (refusal == MessageRefusal.WrongVersion) why = JoinRefusal.WrongVersion;
            if (refusal != MessageRefusal.None || decoded is not JoinMessage join) return null;
            why = JoinRefusal.BadToken;
            string hash = Secrets.HashOf(join.Token.Span);
            // The token of somebody else opens nothing, and stays good for him.
            if (!_tickets.TryGetValue(hash, out var ticket) || ticket.Steam != from.Steam) return null;
            _tickets.Remove(hash);
            if (nowMs >= ticket.EndsAt) return null;

            var said = new JoinMessage(join.Build, join.RulesHash, join.MatchId, SeatToken.For(ticket.Seat), ticket.Name);
            if (MessageCodec.Encode(said, _buffer, out int length) != MessageRefusal.None) return null;
            // Whoever comes back is the same person, so the connection before is over (SPEC section 22).
            var before = _holders[ticket.Seat];
            before?.CutOff();
            return _holders[ticket.Seat] = new Holder(this, from.Channel, ticket.Seat, ++_count, before, new ChannelMessage(message.Lane, _buffer.AsSpan(0, length).ToArray()));
        }

        /// <summary>The connection of somebody who has shown a token. The match hears his join first, in the words of the service.</summary>
        private sealed class Holder : IChannel
        {
            private readonly SeatGate _gate;
            private readonly IChannel _inner;
            private readonly int _seat;
            private ChannelMessage? _join;
            private bool _isCutOff;

            public Holder(SeatGate gate, IChannel inner, int seat, int number, Holder? after, ChannelMessage join) =>
                (_gate, _inner, _seat, Number, After, _join) = (gate, inner, seat, number, after, join);

            public int Number { get; }

            /// <summary>Who has had the seat before him.</summary>
            public Holder? After { get; private set; }

            /// <summary>The match has him.</summary>
            public bool IsIn { get; set; }

            /// <summary>And has let him go again.</summary>
            public bool IsGone { get; private set; }

            public ChannelState State => _isCutOff ? ChannelState.Closed : _inner.State;
            public ChannelCloseReason CloseReason => _isCutOff ? ChannelCloseReason.Local : _inner.CloseReason;

            public void CutOff() => _isCutOff = true;
            public void Poll(long nowMs) => _inner.Poll(nowMs);
            public ChannelSendResult Send(ChannelLane lane, ReadOnlySpan<byte> message) => _isCutOff ? ChannelSendResult.NotOpen : _inner.Send(lane, message);
            public void Close() => _inner.Close();

            public bool TryReceive(out ChannelMessage message)
            {
                message = default;
                if (_isCutOff) return false;
                if (_join is not ChannelMessage join) return _inner.TryReceive(out message);
                (message, _join) = (join, null);
                return true;
            }

            public void Dispose()
            {
                (IsGone, After) = (true, null);
                if (_gate._holders[_seat] == this) _gate._holders[_seat] = null;
                _inner.Dispose();
            }
        }
    }
}
