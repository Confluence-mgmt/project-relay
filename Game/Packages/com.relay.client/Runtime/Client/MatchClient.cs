using System;
using Relay.Protocol;
using Relay.Sim;

namespace Relay.Client
{
    public enum ClientStatus
    {
        /// <summary>The channel is not open yet.</summary>
        Connecting = 0,

        /// <summary>Asked for the seat, no snapshot yet.</summary>
        Joining = 1,

        /// <summary>In the match. Orders are accepted. The match itself may still wait for other players: then the tick stays 0.</summary>
        Playing = 2,

        /// <summary>The server ended the match, see <see cref="ClientState.Result"/>.</summary>
        Finished = 3,

        /// <summary>
        /// The server closed the connection before the first snapshot: seat taken, match full or another version.
        /// The protocol has no message that says which one. The server's log does.
        /// </summary>
        Refused = 4,

        /// <summary>The connection ended without a result. Rejoin with a new channel and a new client.</summary>
        Disconnected = 5,
    }

    /// <summary>
    /// One player's side of a match, over any channel. Call <see cref="Update"/> every frame, read <see cref="State"/>, give orders.
    /// No clock, no threads, no engine. For a new connection make a new one.
    /// </summary>
    public sealed class MatchClient
    {
        // SPEC section 21: 30 input sends a second. Counted in thirds of a millisecond, so that it comes out even.
        private const int ThirdsPerMs = 3;
        private const int ThirdsPerPacket = 1000 * ThirdsPerMs / Simulation.TicksPerSecond;

        private readonly IChannel _channel;
        private readonly ulong _matchId;
        private readonly CommandHistory _history;
        private readonly byte[] _buffer = new byte[MessageCodec.MaxMessageBytes];
        private (Verb Verb, int Target, Vec2 Aim)? _order;
        private CommandMessage? _packet;
        private long _nextPacket;
        private bool _joinSent;

        /// <param name="channel">Fresh, may still be connecting. The caller disposes it.</param>
        /// <param name="matchId">The match the server runs.</param>
        /// <param name="seat">The wanted seat, 0 to 5. The server decides.</param>
        public MatchClient(IChannel channel, ulong matchId, int seat)
        {
            if (seat < 0 || seat >= WorldState.SeatCount) throw new ArgumentOutOfRangeException(nameof(seat));
            _channel = channel ?? throw new ArgumentNullException(nameof(channel));
            _matchId = matchId;
            _history = new CommandHistory(matchId);
            Seat = seat;
            State = new ClientState(matchId);
        }

        public int Seat { get; }

        /// <summary>The entity id of this player's own hero.</summary>
        public int HeroId => Seat + 1;

        public ClientState State { get; }

        public ClientStatus Status
        {
            get
            {
                if (State.Result != null) return ClientStatus.Finished;
                if (_channel.State == ChannelState.Closing || _channel.State == ChannelState.Closed)
                    return State.Newest == null && _channel.CloseReason == ChannelCloseReason.Remote ? ClientStatus.Refused : ClientStatus.Disconnected;
                if (State.Newest != null) return ClientStatus.Playing;
                return _joinSent ? ClientStatus.Joining : ClientStatus.Connecting;
            }
        }

        /// <summary>Receives, joins, and sends what is due. Keep calling it after the match until the channel is closed.</summary>
        /// <param name="nowMs">Milliseconds from any starting point. May never go back.</param>
        public void Update(long nowMs)
        {
            _channel.Poll(nowMs);
            while (_channel.TryReceive(out var message))
            {
                if (Receive(message.Payload.Span)) continue;
                // A server that talks nonsense cannot be trusted with the rest either.
                _channel.Close();
                return;
            }

            if (_channel.State != ChannelState.Open) return;
            if (!_joinSent)
            {
                // The Phase 1 token is the wanted seat in one byte. Relay.Server.MatchHost reads it.
                Send(ChannelLane.Reliable, new JoinMessage(ClientVersion.Build, ClientVersion.RulesHash, _matchId, new[] { (byte)Seat }));
                _joinSent = true;
            }
            SendPacket(nowMs);
        }

        /// <summary>
        /// Walk to a point. Points far outside the map are brought within the limits of the protocol.
        /// The server still refuses a point off the map, so clamp to <see cref="Crossroads"/> first if the hero should walk to the edge.
        /// All four orders answer false when they cannot be given now. An order replaces one that has not been sent yet.
        /// </summary>
        public bool Move(Vec2 to) => Give(Verb.Move, EntityIds.None, new Vec2(
            Math.Max(-CommandIntent.MaxAimXMm, Math.Min(CommandIntent.MaxAimXMm, to.X)),
            Math.Max(-CommandIntent.MaxAimYMm, Math.Min(CommandIntent.MaxAimYMm, to.Y))));

        /// <summary>Attack a hero, and follow it when it is out of range. False also for an entity that does not exist.</summary>
        public bool Attack(int entityId) =>
            entityId >= 1 && entityId <= (State.Newest?.Heroes.Count ?? 0) && Give(Verb.AttackTarget, entityId, default);

        public bool Stop() => Give(Verb.Stop, EntityIds.None, default);

        public bool Hold() => Give(Verb.Hold, EntityIds.None, default);

        /// <summary>Leaves. Keep calling <see cref="Update"/> until the channel is closed, then dispose the channel.</summary>
        public void Close() => _channel.Close();

        private bool Give(Verb verb, int target, Vec2 aim)
        {
            if (Status != ClientStatus.Playing) return false;
            _order = (verb, target, aim);
            return true;
        }

        private bool Receive(ReadOnlySpan<byte> bytes)
        {
            if (MessageCodec.Decode(bytes, MessageSender.Server, out var message) != MessageRefusal.None) return false;
            switch (message)
            {
                case SnapshotMessage snapshot: State.Apply(snapshot); break;
                case CombatEventMessage combatEvent: State.Apply(combatEvent); break;
                case FinishMessage finish: State.Apply(finish); break;
            }
            return true;
        }

        private void SendPacket(long nowMs)
        {
            long now = nowMs * ThirdsPerMs;
            if (Status != ClientStatus.Playing || now < _nextPacket) return;
            if (_order.HasValue)
            {
                var (verb, target, aim) = _order.Value;
                _packet = _history.Add(State.Newest!.Tick, verb, target, aim.X, aim.Y);
                _order = null;
            }
            // Without a new order the same packet goes out again: that saves the last order when its packet was lost.
            if (_packet == null) return;
            Send(ChannelLane.Unreliable, _packet);
            _nextPacket = now - _nextPacket < ThirdsPerPacket ? _nextPacket + ThirdsPerPacket : now + ThirdsPerPacket;
        }

        private void Send(ChannelLane lane, Message message)
        {
            var refusal = MessageCodec.Encode(message, _buffer, out int length);
            if (refusal != MessageRefusal.None) throw new InvalidOperationException($"A {message.Type} message was made wrong: {refusal}.");
            _channel.Send(lane, _buffer.AsSpan(0, length));
        }
    }
}
