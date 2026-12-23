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
        private SnapshotMessage lastFull;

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

        /// <summary>What the player is told about his own hero from now on. As it is at the start, until a test sets it.</summary>
        public OwnSnapshot Mine { get; set; } = Own();

        /// <summary>A full snapshot.</summary>
        public void Show(int tick, params HeroSnapshot[] heroes) => Tell(lastFull = new SnapshotMessage(tick, Orders.Count, heroes, Mine));

        /// <summary>The same as only what is different from the last full one, which is what the real server sends most of the time.</summary>
        public void ShowChanges(int tick, params HeroSnapshot[] heroes) => Tell(new SnapshotMessage(tick, Orders.Count, heroes, Mine).DeltaFrom(lastFull));

        public void RefuseOrder(int sequence, OrderRefusal why) => Tell(new OrderRefusedMessage(sequence, why));

        public void Happen(int tick, int castId, int source, int target, SimEventKind kind, int amount = 0, bool isLethal = false) =>
            Tell(new CombatEventMessage(tick, ++lastEvent, castId, source, target, kind, amount, isLethal ? SimEventFlags.Lethal : SimEventFlags.None));

        public void Finish(MatchOutcome outcome, int tick) => Tell(new FinishMessage(MatchId, outcome, FinishReason.HeroDefeated, tick, 1));

        /// <summary>The server closes the connection.</summary>
        public void Hang()
        {
            State = ChannelState.Closed;
            CloseReason = ChannelCloseReason.Remote;
        }

        /// <summary>A full snapshot of just these.</summary>
        public static SnapshotMessage View(int tick, params HeroSnapshot[] heroes) => new SnapshotMessage(tick, 0, heroes, Own());

        /// <summary>What a player is told about his own hero.</summary>
        /// <param name="change">Null: everything as at the start of a practice match.</param>
        public static OwnSnapshot Own(Action<HeroState> change = null)
        {
            HeroState hero = new WorldState(1, Enumerable.Repeat(JinwooKit.Practice, WorldState.SeatCount).ToArray()).Heroes[0];
            change?.Invoke(hero);
            return OwnSnapshot.From(hero, 1, hero.OrderTargetId);
        }

        /// <summary>All six, at their starts or where they are put. The ids go from 1 to 6, and 1 to 3 are blue.</summary>
        public static HeroSnapshot[] Six(params HeroSnapshot[] moved) =>
            Enumerable.Range(1, WorldState.SeatCount)
                .Select(id => moved.Any(m => m.EntityId == id) ? moved.First(m => m.EntityId == id) : Hero(id, id <= 3 ? -68_000 : 68_000, id * 1_000))
                .ToArray();

        public static HeroSnapshot Hero(int id, int x, int y, int hp = 1_200, int faceX = 1, int faceY = 0, WindupSnapshot? windup = null) =>
            new HeroSnapshot(id, id <= 3 ? Team.Blue : Team.Red, new Vec2(x, y), Direction.From(new Vec2(faceX, faceY)), hp, 1_200, windup);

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
