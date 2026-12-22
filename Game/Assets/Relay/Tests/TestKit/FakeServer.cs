using System;
using System.Collections.Generic;
using System.Linq;
using Relay.Protocol;
using Relay.Sim;

namespace Relay.Game.TestKit
{
    /// <summary>
    /// Stands in for a server: the client's end of a connection, and the words to answer with. Everything goes through the real
    /// codec, so a test cannot say anything that the real server could not.
    /// </summary>
    public sealed class FakeServer : IChannel
    {
        public const ulong MatchId = 1;

        private readonly Queue<ChannelMessage> toClient = new Queue<ChannelMessage>();
        private readonly byte[] buffer = new byte[MessageCodec.MaxMessageBytes];
        private int lastEvent;

        public ChannelState State { get; private set; } = ChannelState.Open;
        public ChannelCloseReason CloseReason { get; private set; }

        /// <summary>Every different order the client has sent, oldest first.</summary>
        public List<CommandIntent> Orders { get; } = new List<CommandIntent>();

        public void GiveSeat(int seat) => Tell(new SeatMessage(seat));

        public void Refuse(JoinRefusal why)
        {
            Tell(new JoinRefusedMessage(why));
            Hang();
        }

        public void Show(int tick, params HeroSnapshot[] heroes) => Tell(new SnapshotMessage(tick, Orders.Count, heroes));

        public void Happen(int tick, int castId, int source, int target, SimEventKind kind, int amount = 0, bool isLethal = false) =>
            Tell(new CombatEventMessage(tick, ++lastEvent, castId, source, target, kind, amount, isLethal ? SimEventFlags.Lethal : SimEventFlags.None));

        public void Finish(MatchOutcome outcome, int tick) => Tell(new FinishMessage(MatchId, outcome, FinishReason.HeroDefeated, tick, 1));

        /// <summary>The server closes the connection.</summary>
        public void Hang()
        {
            State = ChannelState.Closed;
            CloseReason = ChannelCloseReason.Remote;
        }

        /// <summary>All six, at their starts or where they are put. The ids go from 1 to 6, and 1 to 3 are blue.</summary>
        public static HeroSnapshot[] Six(params HeroSnapshot[] moved) =>
            Enumerable.Range(1, WorldState.SeatCount)
                .Select(id => moved.Any(m => m.EntityId == id) ? moved.First(m => m.EntityId == id) : Hero(id, id <= 3 ? -68_000 : 68_000, id * 1_000))
                .ToArray();

        public static HeroSnapshot Hero(int id, int x, int y, int hp = 1_200, int faceX = 1, int faceY = 0) =>
            new HeroSnapshot(id, id <= 3 ? Team.Blue : Team.Red, new Vec2(x, y), Direction.From(new Vec2(faceX, faceY)), hp, 1_200, null);

        void IChannel.Poll(long nowMs) { }

        ChannelSendResult IChannel.Send(ChannelLane lane, ReadOnlySpan<byte> message)
        {
            var refusal = MessageCodec.Decode(message, MessageSender.Client, out var decoded);
            if (refusal != MessageRefusal.None) throw new InvalidOperationException($"The client sent nonsense: {refusal}.");
            if (decoded is CommandMessage packet)
                foreach (var order in packet.Commands)
                    if (Orders.All(o => o.Sequence != order.Sequence)) Orders.Add(order);
            return ChannelSendResult.Accepted;
        }

        bool IChannel.TryReceive(out ChannelMessage message) => toClient.TryDequeue(out message);

        void IChannel.Close()
        {
            State = ChannelState.Closed;
            CloseReason = ChannelCloseReason.Local;
        }

        void IDisposable.Dispose() => ((IChannel)this).Close();

        private void Tell(Message message)
        {
            var refusal = MessageCodec.Encode(message, buffer, out int length);
            if (refusal != MessageRefusal.None) throw new InvalidOperationException($"The test made a wrong message: {refusal}.");
            toClient.Enqueue(new ChannelMessage(ChannelLane.Reliable, buffer.AsSpan(0, length).ToArray()));
        }
    }
}
