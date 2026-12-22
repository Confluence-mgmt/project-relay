using Relay.DevNet;
using Relay.Protocol;
using Relay.Sim;

namespace Relay.Server.Tests
{
    /// <summary>Sends whatever the test wants, also what no honest client would, and keeps every answer.</summary>
    internal sealed class RawClient
    {
        public RawClient(MatchHost host, LinkConditions? link = null, ulong seed = 1)
        {
            var (client, server) = MemoryChannel.CreatePair(link ?? LinkConditions.Perfect, seed);
            Channel = client;
            host.Add(server);
        }

        public MemoryChannel Channel { get; }
        public List<Message> Received { get; } = new();
        public IEnumerable<SnapshotMessage> Snapshots => Received.OfType<SnapshotMessage>();
        public FinishMessage? Finish => Received.OfType<FinishMessage>().SingleOrDefault();
        public bool IsClosed => Channel.State == ChannelState.Closed;

        /// <summary>Sent as soon as the channel is open.</summary>
        public Message? Join { get; set; }

        /// <summary>Called on every update once the channel is open.</summary>
        public Action<RawClient>? EachUpdate { get; set; }

        public static JoinMessage JoinFor(int seat, ulong match = 7) => new(HostVersion.Build, HostVersion.RulesHash, match, new[] { (byte)seat });

        public void Update(long now)
        {
            Channel.Poll(now);
            while (Channel.TryReceive(out var message))
            {
                Assert.Equal(MessageRefusal.None, MessageCodec.Decode(message.Payload.Span, MessageSender.Server, out var read));
                Received.Add(read!);
            }
            if (Channel.State != ChannelState.Open) return;
            if (Join != null)
            {
                Send(Join, ChannelLane.Reliable);
                Join = null;
            }
            EachUpdate?.Invoke(this);
        }

        public void Send(Message message, ChannelLane lane = ChannelLane.Unreliable)
        {
            var buffer = new byte[MessageCodec.MaxMessageBytes];
            Assert.Equal(MessageRefusal.None, MessageCodec.Encode(message, buffer, out int length));
            Channel.Send(lane, buffer.AsSpan(0, length));
        }

        public void Order(int sequence, Verb verb, int target = 0, int x = 0, int y = 0, ulong match = 7) =>
            Send(new CommandMessage(match, new[] { new CommandIntent(sequence, 0, verb, target, x, y) }));
    }

    /// <summary>A host, its clients and a pretend clock.</summary>
    internal sealed class HostRig
    {
        public HostRig(MatchSettings? settings = null, Simulation? simulation = null) =>
            Host = new MatchHost(settings ?? new MatchSettings { MatchId = 7, StartPlayers = 1 }, Log.Add, simulation);

        public MatchHost Host { get; }
        public List<string> Log { get; } = new();
        public List<RawClient> Clients { get; } = new();
        public long Now { get; private set; }

        public RawClient Connect(Message? join, LinkConditions? link = null)
        {
            var client = new RawClient(Host, link, (ulong)Clients.Count + 1) { Join = join };
            Clients.Add(client);
            return client;
        }

        public RawClient Seat(int seat)
        {
            var client = Connect(RawClient.JoinFor(seat));
            Run(300);
            Assert.False(client.IsClosed);
            Assert.NotEmpty(client.Snapshots);
            return client;
        }

        public void Run(int ms)
        {
            for (long end = Now + ms; Now < end;)
            {
                Now += 5;
                foreach (var client in Clients) client.Update(Now);
                Host.Advance(Now);
            }
        }
    }
}
