using System;
using System.Collections.Generic;
using System.Linq;
using Relay.Protocol;
using Relay.Sim;

namespace Relay.Client
{
    public enum ClientStatus
    {
        /// <summary>The channel is not open yet.</summary>
        Connecting = 0,

        /// <summary>Asked for the seat. The answer or the first snapshot is not here yet.</summary>
        Joining = 1,

        /// <summary>In the match. Orders are accepted. The match itself may still wait for other players: then the tick stays 0.</summary>
        Playing = 2,

        /// <summary>The server ended the match, see <see cref="ClientState.Result"/>.</summary>
        Finished = 3,

        /// <summary>
        /// The server gave no seat. <see cref="ClientState.JoinRefusal"/> says why. It is null when the server closed
        /// the connection without a word, and when this client left by itself: then there is a <see cref="ClientState.UnknownHero"/>.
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
        private readonly List<OwnOrder> _orders = new List<OwnOrder>(); // not sent yet
        private CommandMessage? _packet;
        private int _newInPacket; // How many orders went out for the first time in the last packet.
        private long _nextPacket;
        private int? _sentTick;
        private readonly int _wantedSeat;
        private readonly string _playerName;
        private readonly ReadOnlyMemory<byte> _token;
        private readonly OwnHeroRules? _rules;
        private bool _joinSent;
        private long _joinSentMs, _nowMs;
        private OwnOrder? _claim; // the last press of F
        private int _claimReadTick; // of the first snapshot that knows it, 0 before
        private Verb? _late; // F went down or up while there was no room for it

        /// <param name="channel">Fresh, may still be connecting. The caller disposes it.</param>
        /// <param name="matchId">The match the server runs.</param>
        /// <param name="seat">The wanted seat, 0 to 5. The server decides.</param>
        /// <param name="rules">What the match is played with. Without it there is no <see cref="Own"/>.</param>
        /// <param name="playerName">What the others see. What is not allowed in a name is left out, see <see cref="PlayerName"/>.</param>
        public MatchClient(IChannel channel, ulong matchId, int seat, OwnHeroRules? rules = null, string playerName = "") : this(channel, matchId, seat, SeatToken.For(seat), rules, playerName) { }

        /// <summary>
        /// For a match of the room service. Its token gives the seat and the name, once. To come back after a lost connection it takes a new token, a new channel and a new client.
        /// </summary>
        /// <param name="channel">Fresh, may still be connecting. The caller disposes it.</param>
        /// <param name="matchId">The match the server runs.</param>
        /// <param name="seat">The seat that the service has named with the token.</param>
        /// <param name="token">What the service has handed out. It is sent once and never shown.</param>
        /// <param name="rules">What the match is played with. Without it there is no <see cref="Own"/>.</param>
        public MatchClient(IChannel channel, ulong matchId, int seat, ReadOnlyMemory<byte> token, OwnHeroRules? rules) : this(channel, matchId, seat, token, rules, "") { }

        private MatchClient(IChannel channel, ulong matchId, int seat, ReadOnlyMemory<byte> token, OwnHeroRules? rules, string playerName)
        {
            if (token.Length < 1 || token.Length > JoinMessage.MaxTokenBytes) throw new ArgumentException($"A token has 1 to {JoinMessage.MaxTokenBytes} bytes.", nameof(token));
            _token = token.ToArray();
            if (seat < 0 || seat >= WorldState.SeatCount) throw new ArgumentOutOfRangeException(nameof(seat));
            _channel = channel ?? throw new ArgumentNullException(nameof(channel));
            _matchId = matchId;
            _history = new CommandHistory(matchId);
            _wantedSeat = seat;
            _playerName = PlayerName.Clean(playerName);
            _rules = rules;
            Heroes = rules?.Heroes;
            State = new ClientState(matchId);
            Own = rules == null ? null : new OwnHero(rules);
        }

        /// <summary>The wanted one until the server has answered, then the one it gave.</summary>
        public int Seat => State.Seat ?? _wantedSeat;

        /// <summary>The entity id of this player's own hero.</summary>
        public int HeroId => Seat + 1;

        public ClientState State { get; }

        /// <summary>
        /// The kit of every seat. With <see cref="OwnHeroRules.IsNamedByServer"/> those of the server from its answer on. Null for a client without rules
        /// that has no answer yet, or one with a hero that it does not know.
        /// </summary>
        public IReadOnlyList<HeroDef>? Heroes { get; private set; }

        /// <summary>
        /// Where to draw the player's own hero. It answers to orders at once. Null when this client was made without the rules.
        /// Orders only start to count when the match runs, so before tick 1 the hero stands still.
        /// </summary>
        public OwnHero? Own { get; }

        public ClientStatus Status
        {
            get
            {
                if (State.Result != null) return ClientStatus.Finished;
                if (State.JoinRefusal != null || State.UnknownHero != null) return ClientStatus.Refused;
                if (_channel.State == ChannelState.Closing || _channel.State == ChannelState.Closed)
                    return State.Newest == null && _channel.CloseReason == ChannelCloseReason.Remote ? ClientStatus.Refused : ClientStatus.Disconnected;
                if (State.Newest != null && State.Seat != null) return ClientStatus.Playing;
                return _joinSent ? ClientStatus.Joining : ClientStatus.Connecting;
            }
        }

        /// <summary>Receives, joins, and sends what is due. Keep calling it after the match until the channel is closed.</summary>
        /// <param name="nowMs">Milliseconds from any starting point. May never go back.</param>
        public void Update(long nowMs)
        {
            _nowMs = nowMs;
            Own?.Advance(nowMs);
            _channel.Poll(nowMs);
            while (_channel.TryReceive(out var message))
            {
                if (Receive(message.Payload.Span)) continue;
                // A server that talks nonsense cannot be trusted with the rest either.
                _channel.Close();
                return;
            }

            if (_channel.State != ChannelState.Open || State.JoinRefusal != null || State.UnknownHero != null) return;
            if (!_joinSent)
            {
                Send(ChannelLane.Reliable, new JoinMessage(GameVersion.Build, GameVersion.RulesHash, _matchId, _token, _playerName));
                _joinSent = true;
                _joinSentMs = nowMs;
            }
            if (State.TryTakeAck(out var ack)) Send(ChannelLane.Unreliable, ack!);
            if (_late is Verb late) SayF(late);
            SendPacket(nowMs);
        }

        /// <summary>
        /// Walk to a point. Points far outside the map are brought within the limits of the protocol.
        /// The server still refuses a point off the map, so clamp to <see cref="Crossroads"/> first if the hero should walk to the edge.
        /// All orders answer false when they cannot be given now. An order replaces the one just before it if that has not been
        /// sent yet, but never a cast. One that was taken goes out with the next packet or the one after it, and then once more.
        /// </summary>
        public bool Move(Vec2 to) => Give(Verb.Move, EntityIds.None, new Vec2(
            Math.Max(-CommandIntent.MaxAimXMm, Math.Min(CommandIntent.MaxAimXMm, to.X)),
            Math.Max(-CommandIntent.MaxAimYMm, Math.Min(CommandIntent.MaxAimYMm, to.Y))));

        /// <summary>
        /// Attack a hero, minion, gate or camp, and follow it when it is out of range. False also for one that does not exist or is not seen now.
        /// When the hero loses sight of it, it walks to the place where it was last seen, and the order is over.
        /// </summary>
        public bool Attack(int entityId) =>
            State.Newest?.Shows(entityId) == true && Give(Verb.AttackTarget, entityId, default);

        public bool Stop() => Give(Verb.Stop, EntityIds.None, default);

        /// <summary>
        /// Home, after standing still for five seconds (<see cref="RecallStage"/>). Pressed again it does nothing. Only in a match with a field.
        /// <see cref="HeroSnapshot.RecallStartTick"/> says how far it is.
        /// </summary>
        public bool Recall() => Give(Verb.Recall, EntityIds.None, default);

        public bool Hold() => Give(Verb.Hold, EntityIds.None, default);

        /// <summary>
        /// F went down. Next to the kneeling Smith the hero stands still and claims him for as long as F is held, see <see cref="SmithSnapshot.Claims"/>. Pressed
        /// up to four ticks too early it waits for him, earlier it does nothing (ruling R27): holding F is not enough, neither then nor after something broke the claim.
        /// The own hero is not predicted to do any of it: the server says.
        /// </summary>
        public bool Claim()
        {
            if (Status != ClientStatus.Playing) return false;
            SayF(Verb.Claim);
            return true;
        }

        /// <summary>F came up. It ends the claim. Always call it, or the hero goes on claiming.</summary>
        public bool LetGo()
        {
            if (Status != ClientStatus.Playing) return false;
            SayF(Verb.LetGo);
            return true;
        }

        /// <summary>
        /// He claims the Smith, or may do so any moment: from the press of F on, not only from the answer, until the server says that there is no claim (any more). As long as it is
        /// true, 1 and 2 belong to the rams.
        /// </summary>
        public bool IsClaiming
        {
            get
            {
                if (Status != ClientStatus.Playing || !(State.Newest is SnapshotMessage newest)) return false;
                if (newest.Smith?.Claims.Any(c => c.HeroId == HeroId) == true) return true;
                if (_late == Verb.Claim) return true; // pressed, and not on its way yet
                if (_claim == null) return false;
                // A press a moment before he kneels waits at the server (ruling R27).
                return _claimReadTick == 0 || newest.Smith != null && newest.Smith.IsHere && newest.Tick <= _claimReadTick + CastingStage.BufferTicks;
            }
        }

        /// <summary>
        /// Chooses a spec, or one of the two upgrades of the spec he has. Only while it is offered (<see cref="ChoiceClock"/>), and it is final. The answer is in
        /// <see cref="MatchSnapshot.Specs"/>, or a refusal.
        /// </summary>
        public bool Choose(ChoiceTier tier, ChoiceSide side) =>
            (side == ChoiceSide.Left || side == ChoiceSide.Right) && Give(Verb.Choose, (tier == ChoiceTier.Upgrade ? 2 : 0) + (int)side, default);

        private IReadOnlyList<HeroDef>? _kitsOf;
        private HeroDef[] _kits = Array.Empty<HeroDef>();
        private SnapshotMessage? _kitsAt;

        /// <summary>The kit of this hero with the spec he was last seen with. As <see cref="Heroes"/>, it is null as long as nobody knows who he is.</summary>
        public HeroDef? KitOf(int heroId)
        {
            if (Heroes == null || !EntityIds.IsHero(heroId)) return null;
            // Asked many times a frame, and it changes twice in a match.
            if (_kitsOf != Heroes) (_kitsOf, _kits, _kitsAt) = (Heroes, Heroes.ToArray(), null);
            if (_kitsAt != State.Newest && State.Newest is SnapshotMessage newest)
            {
                _kitsAt = newest;
                foreach (var seen in newest.Heroes)
                {
                    int seat = seen.EntityId - EntityIds.FirstHero;
                    _kits[seat] = SpecKits.Of(Heroes[seat], OwnHero.SpecOf(Heroes[seat], seen));
                }
            }
            return _kits[heroId - EntityIds.FirstHero];
        }

        /// <summary>The rams of the claim should go this way. It only counts during a claim, and the last one does. Everybody sees it.</summary>
        public bool PingLane(SmithLane lane) => (lane == SmithLane.Upper || lane == SmithLane.Lower) && Give(Verb.PingLane, (int)lane, default);

        /// <summary>
        /// The shop. Whether it works, the server decides (<see cref="OrderRefusedMessage.ShopReasonOf"/>), and the next snapshot shows it
        /// (<see cref="MatchSnapshot.Bag"/>): nothing of it is guessed here.
        /// </summary>
        public bool Buy(ItemId item) => Give(Verb.Buy, (int)item, default);

        public bool Sell(int slot) => slot >= 0 && slot < ItemTable.SlotCount && Give(Verb.Sell, slot, default);

        public bool UndoTrade() => Give(Verb.UndoTrade, EntityIds.None, default);

        /// <summary>The next step of what is recommended. Two quick presses buy two different things, so this and not <see cref="Buy"/> belongs on the one key.</summary>
        public bool BuyNext(bool isSwapped) => Give(Verb.BuyNext, isSwapped ? 1 : 0, default);

        /// <summary>
        /// Presses one of the four buttons. The server decides whether it works, see <see cref="ClientState.TryTakeRefusal"/>.
        /// </summary>
        /// <param name="slot">The button.</param>
        /// <param name="aim">The way from the hero to the cursor, not a point on the map. Zero means where the hero already faces.</param>
        public bool Cast(AbilitySlot slot, Vec2 aim)
        {
            if (slot < AbilitySlot.Q || slot > AbilitySlot.R) return false;
            // Only the direction counts, so a way that is too long for the protocol gets shorter on both axes alike.
            while (aim.X < -CommandIntent.MaxAimXMm || aim.X > CommandIntent.MaxAimXMm || aim.Y < -CommandIntent.MaxAimYMm || aim.Y > CommandIntent.MaxAimYMm)
                aim = new Vec2(aim.X / 2, aim.Y / 2);
            return Give(Verb.CastQ + (int)slot, EntityIds.None, aim);
        }

        /// <summary>
        /// The same toward a point of the map, usually the cursor. It is aimed from where the own hero is when the server reads it, which is a little ahead of
        /// the snapshots, and not from where he is drawn while a correction glides. Whoever has a cursor should use this one.
        /// </summary>
        public bool CastAt(AbilitySlot slot, Vec2 cursor)
        {
            Vec2? from = Own != null && Own.IsKnown ? Own.TruePlace : State.Newest?.Find(HeroId)?.Position;
            return from is Vec2 place && Cast(slot, cursor - place);
        }

        /// <summary>Leaves. Keep calling <see cref="Update"/> until the channel is closed, then dispose the channel.</summary>
        public void Close() => _channel.Close();

        // What the button does may not get lost, or a hero would claim for ever. The newest counts.
        private void SayF(Verb verb) => _late = Give(verb, EntityIds.None, default) ? (Verb?)null : verb;

        // Such a one takes the place of the order before it. A cast does not, nor does anything that is no order to the hero.
        private static bool IsReplaceable(Verb verb) => AbilitySlots.Of(verb) == null && !IsNoOrder(verb);

        private static bool IsNoOrder(Verb verb) => verb == Verb.Claim || verb == Verb.LetGo || verb == Verb.PingLane || verb == Verb.Choose || ShopOrder.Is(verb);

        private bool Give(Verb verb, int target, Vec2 aim)
        {
            if (Status != ClientStatus.Playing) return false;
            bool isReplacing = _orders.Count > 0 && IsReplaceable(verb) && IsReplaceable(_orders[_orders.Count - 1].Verb);
            if (isReplacing)
            {
                Own?.Withdraw(_orders[_orders.Count - 1]);
                _orders.RemoveAt(_orders.Count - 1);
            }
            // Two packets in a row have room for this many new ones, so nothing that is taken waits longer than one packet more.
            if (_orders.Count == CommandMessage.MaxCommands) return false;
            var order = new OwnOrder(verb, target, aim);
            _orders.Add(order);
            if (!IsNoOrder(verb)) Own?.Give(order);
            else if (verb == Verb.Claim)
            {
                (_claim, _claimReadTick) = (order, 0);
                Own?.PressF(order);
            }
            return true;
        }

        private bool Receive(ReadOnlySpan<byte> bytes)
        {
            var refusal = MessageCodec.Decode(bytes, MessageSender.Server, out var message);
            // Nothing else in it can be read, but this much is clear. Once there is a seat it is nonsense like any other.
            if (refusal == MessageRefusal.WrongVersion) State.Apply(new JoinRefusedMessage(JoinRefusal.WrongVersion));
            if (refusal != MessageRefusal.None) return false;
            switch (message)
            {
                case SnapshotMessage snapshot:
                    if (!State.Apply(snapshot)) break;
                    if (State.Seat is int seat) Own?.Take(State.Newest!, seat);
                    if (_claim != null && _claimReadTick == 0 && _claim.Sequence > 0 && _claim.Sequence <= State.Newest!.LastSequence) _claimReadTick = State.Newest.Tick;
                    break;
                case CombatEventMessage combatEvent: State.Apply(combatEvent); break;
                case AnnouncementMessage announcement: State.Apply(announcement); break;
                case SmithEventMessage said: State.Apply(said); break;
                case SeatMessage answer:
                    if (!State.Apply(answer)) break;
                    int unknown = 0;
                    if (_rules == null || _rules.IsNamedByServer) Heroes = answer.LineUp.Kits(out unknown);
                    if (_rules != null && Heroes == null)
                    {
                        State.GiveUpSeat(unknown);
                        return false;
                    }
                    if (_rules != null && _rules.IsNamedByServer) Own!.Play(Heroes!);
                    Own?.HeardJoinAnswer(OwnHero.ClockOf(_nowMs - _joinSentMs));
                    break;
                case LineUpMessage change: State.Apply(change); break;
                case ScoresMessage scores: State.Apply(scores); break;
                case JoinRefusedMessage refused: State.Apply(refused); break;
                case OrderRefusedMessage refused:
                    State.Apply(refused);
                    Own?.Hear(refused);
                    break;
                case FinishMessage finish:
                    if (State.Apply(finish)) Own?.Finish();
                    break;
            }
            return true;
        }

        private void SendPacket(long nowMs)
        {
            long now = nowMs * ThirdsPerMs;
            if (Status != ClientStatus.Playing) return;
            // The own hero counts the same 30 a second, and sending when its tick begins makes every order take equally long. When
            // it waits for a silent server, the packets go on by the clock.
            int? tick = Own?.SendTick;
            bool isDue = tick == null ? now >= _nextPacket : tick != _sentTick || now >= _nextPacket + ThirdsPerPacket;
            if (!isDue) return;
            _sentTick = tick;
            // A packet holds the newest three. Those that were new in the last one must still be in this one, so that every order
            // goes out at least twice. The rest wait for the next packet.
            _newInPacket = Math.Min(_orders.Count, CommandMessage.MaxCommands - _newInPacket);
            for (int i = 0; i < _newInPacket; i++)
            {
                var order = _orders[i];
                _packet = _history.Add(State.Newest!.Tick, order.Verb, order.TargetId, order.Aim.X, order.Aim.Y);
                order.Sequence = _packet.Commands[_packet.Commands.Count - 1].Sequence;
            }
            _orders.RemoveRange(0, _newInPacket);
            // Also while there was never anything to send. Otherwise the first order of a match would be overdue: it would go out at once and not when its
            // tick begins here, so the server would carry it out a tick before this client does.
            _nextPacket = now - _nextPacket < ThirdsPerPacket ? _nextPacket + ThirdsPerPacket : now + ThirdsPerPacket;
            // Without a new order the same packet goes out again: that is the second send of the last orders.
            if (_packet != null) Send(ChannelLane.Unreliable, _packet);
        }

        private void Send(ChannelLane lane, Message message)
        {
            var refusal = MessageCodec.Encode(message, _buffer, out int length);
            if (refusal != MessageRefusal.None) throw new InvalidOperationException($"A {message.Type} message was made wrong: {refusal}.");
            _channel.Send(lane, _buffer.AsSpan(0, length));
        }
    }
}
