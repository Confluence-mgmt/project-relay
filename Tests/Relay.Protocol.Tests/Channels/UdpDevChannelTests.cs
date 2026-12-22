using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using Relay.DevNet;
using Relay.Protocol;

namespace Relay.Protocol.Tests.Channels
{
    public class UdpDevChannelTests
    {
        private static readonly IPEndPoint AnyPort = new IPEndPoint(IPAddress.Loopback, 0);

        [Fact]
        public void Loopback_only()
        {
            foreach (var address in new[] { "0.0.0.0", "127.0.0.2", "10.0.0.1", "192.168.1.10", "8.8.8.8", "255.255.255.255", "::", "::1", "::ffff:127.0.0.1" })
            {
                Assert.Throws<ArgumentException>(() => new UdpDevListener(new IPEndPoint(IPAddress.Parse(address), 0)));
                Assert.Throws<ArgumentException>(() => UdpDevChannel.Connect(new IPEndPoint(IPAddress.Parse(address), 5000)));
            }

            using var listener = new UdpDevListener(AnyPort);
            Assert.Equal(IPAddress.Loopback, listener.LocalEndPoint.Address);
            Assert.NotEqual(0, listener.LocalEndPoint.Port);

            // What the operating system says is really open.
            var open = IPGlobalProperties.GetIPGlobalProperties().GetActiveUdpListeners().Where(e => e.Port == listener.LocalEndPoint.Port);
            Assert.Contains(open, e => e.Address.Equals(IPAddress.Loopback));
            Assert.DoesNotContain(open, e => e.Address.Equals(IPAddress.Any) || e.Address.Equals(IPAddress.IPv6Any));
        }

        [Fact]
        public void Reliable_survives_real_datagrams_going_missing()
        {
            using var listener = new UdpDevListener(AnyPort);
            using var relay = new LossyRelay(listener.LocalEndPoint);
            using var client = UdpDevChannel.Connect(relay.EndPoint);
            UdpDevChannel? server = null;
            var up = new List<int>();
            var down = new List<int>();
            var sent = 0;
            long now = 0;
            for (var i = 0; i < 20_000 && (up.Count < 300 || down.Count < 300); i++)
            {
                now += 5;
                client.Poll(now);
                relay.Pump();
                if (server == null) listener.TryAccept(out server);
                server?.Poll(now);
                relay.Pump();
                if (sent < 300 && client.State == ChannelState.Open)
                {
                    client.Send(ChannelLane.Reliable, BitConverter.GetBytes(sent));
                    server!.Send(ChannelLane.Reliable, BitConverter.GetBytes(sent++));
                }
                if (server != null) up.AddRange(server.Drain().Select(m => BitConverter.ToInt32(m.Bytes)));
                down.AddRange(client.Drain().Select(m => BitConverter.ToInt32(m.Bytes)));
                Thread.Sleep(1);
            }
            Assert.True(relay.Dropped > 50, $"The relay only dropped {relay.Dropped}.");
            Assert.Equal(Enumerable.Range(0, 300), up);
            Assert.Equal(Enumerable.Range(0, 300), down);
        }

        [Fact]
        public void One_listener_serves_six_clients_apart()
        {
            using var listener = new UdpDevListener(AnyPort);
            var clients = Enumerable.Range(0, 6).Select(_ => UdpDevChannel.Connect(listener.LocalEndPoint)).ToArray();
            var servers = new List<UdpDevChannel>();
            var heard = new Dictionary<UdpDevChannel, List<byte>>();
            var sent = new bool[6];
            long now = 0;
            for (var i = 0; i < 5000 && (heard.Count < 6 || heard.Values.Any(h => h.Count == 0)); i++)
            {
                now += 5;
                for (byte c = 0; c < 6; c++)
                {
                    clients[c].Poll(now);
                    if (!sent[c]) sent[c] = clients[c].Send(ChannelLane.Reliable, new[] { c }) == ChannelSendResult.Accepted;
                }
                while (listener.TryAccept(out var s)) { servers.Add(s); heard.Add(s, new List<byte>()); }
                foreach (var s in servers)
                {
                    s.Poll(now);
                    heard[s].AddRange(s.Drain().Select(m => m.Bytes.Single()));
                }
                Thread.Sleep(1);
            }
            Assert.Equal(6, servers.Count);
            Assert.All(heard.Values, h => Assert.Single(h));
            Assert.Equal(new byte[] { 0, 1, 2, 3, 4, 5 }, heard.Values.Select(h => h.Single()).Order());
            foreach (var c in clients) c.Dispose();
        }

        [Fact]
        public void Garbage_opens_nothing_and_breaks_nothing()
        {
            using var listener = new UdpDevListener(AnyPort);
            using var stranger = new UdpClient(AnyPort);
            var random = new Random(5);
            for (var i = 0; i < 500; i++)
            {
                var junk = new byte[random.Next(0, 40)];
                random.NextBytes(junk);
                if (junk.Length > 0 && junk[0] == 1) junk[0] = 0; // 1 is a real hello
                stranger.Send(junk, junk.Length, listener.LocalEndPoint);
                Assert.False(listener.TryAccept(out _));
            }

            // Then the same stranger says a proper hello and sends junk inside its own connection.
            var id = new byte[] { 9, 9, 9, 9 };
            stranger.Send(new byte[] { 1 }.Concat(id).ToArray(), 5, listener.LocalEndPoint);
            UdpDevChannel? channel = null;
            Assert.True(SpinWait.SpinUntil(() => listener.TryAccept(out channel), 10_000));
            for (var i = 0; i < 20_000; i++)
            {
                var junk = new byte[random.Next(0, 40)];
                random.NextBytes(junk);
                junk = new[] { (byte)random.Next(5, 9) }.Concat(id).Concat(junk).ToArray();
                if (junk[0] == 7) junk[0] = 0; // 7 is a real close
                stranger.Send(junk, junk.Length, listener.LocalEndPoint);
                channel!.Poll(i / 100);
            }
            Assert.Equal(ChannelState.Open, channel!.State);
        }

        [Fact]
        public void A_silent_server_is_reported_as_lost()
        {
            using var nobody = new UdpClient(AnyPort);
            using var client = UdpDevChannel.Connect((IPEndPoint)nobody.Client.LocalEndPoint!);
            for (long now = 0; now <= DevChannel.LostAfterMs; now += 100) client.Poll(now);
            Assert.Equal(ChannelState.Closed, client.State);
            Assert.Equal(ChannelCloseReason.Lost, client.CloseReason);
        }

        /// <summary>Stands between two real sockets and throws away every fifth datagram.</summary>
        private sealed class LossyRelay : IDisposable
        {
            private readonly UdpClient _front = new UdpClient(AnyPort), _back = new UdpClient(AnyPort);
            private readonly IPEndPoint _server;
            private IPEndPoint? _client;
            private int _seen;

            public LossyRelay(IPEndPoint server) => _server = server;

            public IPEndPoint EndPoint => (IPEndPoint)_front.Client.LocalEndPoint!;
            public int Dropped { get; private set; }

            public void Pump()
            {
                var from = new IPEndPoint(IPAddress.Any, 0);
                while (_front.Available > 0)
                {
                    var datagram = _front.Receive(ref from);
                    _client = from;
                    if (Keep()) _back.Send(datagram, datagram.Length, _server);
                }
                while (_back.Available > 0)
                {
                    var datagram = _back.Receive(ref from);
                    if (Keep()) _front.Send(datagram, datagram.Length, _client);
                }
            }

            private bool Keep()
            {
                if (++_seen % 5 != 0) return true;
                Dropped++;
                return false;
            }

            public void Dispose() { _front.Dispose(); _back.Dispose(); }
        }
    }
}
