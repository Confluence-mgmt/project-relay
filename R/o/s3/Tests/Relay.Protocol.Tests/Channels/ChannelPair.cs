using System.Net;
using Relay.DevNet;
using Relay.Protocol;

namespace Relay.Protocol.Tests.Channels
{
    /// <summary>Two joined ends and a made-up clock. Works the same for both kinds of channel.</summary>
    internal sealed class ChannelPair : IDisposable
    {
        private const int StepMs = 5;
        private readonly UdpDevListener? _listener;
        private IChannel? _server;

        private ChannelPair(IChannel client, IChannel? server, UdpDevListener? listener)
        {
            Client = client;
            _server = server;
            _listener = listener;
        }

        public IChannel Client { get; }
        public IChannel Server => _server ?? throw new InvalidOperationException("No client was accepted yet.");
        public long Now { get; private set; } = 1_000_000;

        public static ChannelPair Create(string kind) => kind == "memory" ? Memory(LinkConditions.Perfect, 1) : Udp();

        public static ChannelPair Memory(LinkConditions conditions, ulong seed)
        {
            var (client, server) = MemoryChannel.CreatePair(conditions, seed);
            return new ChannelPair(client, server, null);
        }

        public static ChannelPair Udp()
        {
            var listener = new UdpDevListener(new IPEndPoint(IPAddress.Loopback, 0));
            return new ChannelPair(UdpDevChannel.Connect(listener.LocalEndPoint), null, listener);
        }

        public ChannelPair Opened()
        {
            Until(() => Client.State == ChannelState.Open && _server?.State == ChannelState.Open);
            return this;
        }

        public void Step(int ms = StepMs)
        {
            Now += ms;
            Client.Poll(Now);
            if (_server == null && _listener!.TryAccept(out var accepted)) _server = accepted;
            _server?.Poll(Now);

            // Real sockets get a little real time. No test depends on how long this takes.
            if (_listener != null) Thread.Sleep(1);
        }

        /// <summary>Steps until it is true. A fault fails here instead of hanging.</summary>
        public void Until(Func<bool> done)
        {
            for (var i = 0; !done(); i++)
            {
                Assert.True(i < 20_000, "It never happened.");
                Step();
            }
        }

        public void Dispose()
        {
            Client.Dispose();
            _server?.Dispose();
            _listener?.Dispose();
        }
    }

    internal static class ChannelExtensions
    {
        public static List<(ChannelLane Lane, byte[] Bytes)> Drain(this IChannel channel)
        {
            var all = new List<(ChannelLane, byte[])>();
            while (channel.TryReceive(out var m)) all.Add((m.Lane, m.Payload.ToArray()));
            return all;
        }
    }
}
