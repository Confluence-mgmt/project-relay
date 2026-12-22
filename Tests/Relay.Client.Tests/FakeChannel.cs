using Relay.Protocol;
using Relay.Sim;

namespace Relay.Client.Tests
{
    /// <summary>A channel the test plays the server of. It delivers at once.</summary>
    internal sealed class FakeChannel : IChannel
    {
        private readonly Queue<ChannelMessage> _inbox = new();

        public List<(long At, ChannelLane Lane, byte[] Bytes)> Sent { get; } = new();
        public ChannelState State { get; set; } = ChannelState.Open;
        public ChannelCloseReason CloseReason { get; set; }
        public ChannelSendResult Answer { get; set; } = ChannelSendResult.Accepted;
        public bool Disposed { get; private set; }
        private long _now;

        public IEnumerable<(long At, CommandMessage Message)> Commands =>
            Sent.Select(s => (s.At, Message: Read(s.Bytes))).Where(s => s.Message is CommandMessage).Select(s => (s.At, (CommandMessage)s.Message));

        public static Message Read(byte[] bytes)
        {
            Assert.Equal(MessageRefusal.None, MessageCodec.Decode(bytes, MessageSender.Client, out var message));
            return message!;
        }

        public void FromServer(Message message, ChannelLane lane = ChannelLane.Reliable)
        {
            var buffer = new byte[MessageCodec.MaxMessageBytes];
            Assert.Equal(MessageRefusal.None, MessageCodec.Encode(message, buffer, out int length));
            FromServer(buffer.AsSpan(0, length).ToArray(), lane);
        }

        public void FromServer(byte[] bytes, ChannelLane lane = ChannelLane.Reliable) => _inbox.Enqueue(new ChannelMessage(lane, bytes));

        public void Poll(long nowMs) => _now = nowMs;

        public ChannelSendResult Send(ChannelLane lane, ReadOnlySpan<byte> message)
        {
            if (State != ChannelState.Open) return ChannelSendResult.NotOpen;
            if (Answer == ChannelSendResult.Accepted) Sent.Add((_now, lane, message.ToArray()));
            return Answer;
        }

        public bool TryReceive(out ChannelMessage message) => _inbox.TryDequeue(out message);

        public void Close()
        {
            _inbox.Clear();
            State = ChannelState.Closed;
            CloseReason = ChannelCloseReason.Local;
        }

        public void Dispose() => Disposed = true;
    }

    internal static class Snapshots
    {
        /// <summary>A match where the hero of seat 3 has this HP and stands at this x.</summary>
        public static SnapshotMessage At(int tick, int hp = 1200, int lastSequence = 0, int x = 0)
        {
            var world = new WorldState(1, Enumerable.Repeat(HeroDef.Jinwoo, WorldState.SeatCount).ToArray()) { Tick = tick };
            world.Heroes[3].Hp = hp;
            world.Heroes[3].Position = new Vec2(x, 0);
            return new SnapshotMessage(tick, lastSequence, world.Heroes.Select(h => HeroSnapshot.From(h, 0, 0)).ToArray(), OwnSnapshot.From(world.Heroes[0], 0, 0));
        }

        public static CombatEventMessage Hit(int number, int amount = 100, int tick = 5, SimEventFlags flags = SimEventFlags.None) =>
            new(tick, number, 1, 1, 4, SimEventKind.Damage, amount, flags);
    }
}
