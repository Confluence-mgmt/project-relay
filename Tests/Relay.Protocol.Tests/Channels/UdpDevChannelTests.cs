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

            // Changing the caller's address object after Connect must not move the channel.
            // 127.0.0.2 stands for another machine, so a failing run still sends nothing out.
            Connects_after(target => target.Address = IPAddress.Parse("127.0.0.2"));
            Connects_after(target => target.Port = 9);
#pragma warning disable CS0618 // The old setter is the one way to change an IPAddress in place.
            Connects_after(target => target.Address.Address = IPAddress.Parse("127.0.0.2").Address);
#pragma warning restore CS0618
        }

        private static void Connects_after(Action<IPEndPoint> change)
        {
            using var listener = new UdpDevListener(AnyPort);
            var target = new IPEndPoint(new IPAddress(new byte[] { 127, 0, 0, 1 }), listener.LocalEndPoint.Port);
            using var client = UdpDevChannel.Connect(target);
            change(target);
            client.Poll(0);
            UdpDevChannel? server = null;
            Assert.True(SpinWait.SpinUntil(() => listener.TryAccept(out server), 10_000), $"The channel followed the caller's object to {target}.");
            using (server)
            {
                Assert.True(SpinWait.SpinUntil(() => { client.Poll(0); return client.State == ChannelState.Open; }, 10_000), "The answer was ignored.");
            }
        }

        /// <summary>The same without luck: all of it lies there before anybody reads.</summary>
        [Fact]
        public void What_is_too_much_waits_for_the_next_round_or_is_not_heard()
        {
            const int many = 3 * UdpDevListener.MostNew + 8;
            using (var listener = new UdpDevListener(AnyPort))
            {
                Shout(listener);
                Assert.Equal(new[] { UdpDevListener.MostNew, UdpDevListener.MostNew, UdpDevListener.MostNew, 8, 0 }, Enumerable.Range(0, 5).Select(_ => Round(listener).Count));
            }
            using (var listener = new UdpDevListener(AnyPort))
            {
                Shout(listener);
                Assert.True(listener.TryAccept(out var first));
                // Each poll reads on, while nobody takes the new ones.
                for (int i = 0; i < 10; i++) first.Poll(0);
                Assert.Equal(new[] { UdpDevListener.MostNew - 1, 1, 0 }, Enumerable.Range(0, 3).Select(_ => Round(listener).Count));
            }

            static void Shout(UdpDevListener listener)
            {
                using var port = new UdpClient(AnyPort);
                for (uint id = 1; id <= many; id++) port.Send(BitConverter.GetBytes(id).Prepend((byte)1).ToArray(), listener.LocalEndPoint);
            }

            static List<UdpDevChannel> Round(UdpDevListener listener)
            {
                var all = new List<UdpDevChannel>();
                while (listener.TryAccept(out var channel)) all.Add(channel);
                return all;
            }
        }

        /// <summary>Somebody sends faster than we read. Each call still ends, nothing piles up, and an honest client gets in.</summary>
        [Fact]
        public void A_flood_does_not_hold_up_the_listener()
        {
            using var listener = new UdpDevListener(AnyPort);
            bool isOver = false;
            var flood = new Thread(() =>
            {
                using var port = new UdpClient(AnyPort);
                // 1 is "hello", and then a number that is new each time.
                for (uint id = 1; !Volatile.Read(ref isOver); id++)
                {
                    try { port.Send(BitConverter.GetBytes(id).Prepend((byte)1).ToArray(), listener.LocalEndPoint); }
                    catch (SocketException) { }
                }
            });
            flood.Start();
            var accepted = new List<UdpDevChannel>();
            using var honest = UdpDevChannel.Connect(listener.LocalEndPoint);
            try
            {
                var clock = System.Diagnostics.Stopwatch.StartNew();
                while (honest.State != ChannelState.Open)
                {
                    Assert.True(clock.ElapsedMilliseconds < 20_000, "He never got in.");
                    int inARow = 0;
                    while (listener.TryAccept(out var channel))
                    {
                        accepted.Add(channel);
                        Assert.InRange(++inARow, 1, UdpDevListener.MostNew);
                    }
                    foreach (var channel in accepted) channel.Poll(clock.ElapsedMilliseconds);
                    foreach (var gone in accepted.Where(c => c.State == ChannelState.Closed).ToArray())
                    {
                        gone.Dispose();
                        accepted.Remove(gone);
                    }
                    honest.Poll(clock.ElapsedMilliseconds);
                }
            }
            finally
            {
                Volatile.Write(ref isOver, true);
                flood.Join();
                foreach (var channel in accepted) channel.Dispose();
            }
        }

        [Fact]
        public void Same_port_new_connection()
        {
            using var listener = new UdpDevListener(AnyPort);
            using var port = new UdpClient(AnyPort);
            byte[] oldId = { 1, 1, 1, 1 }, newId = { 2, 2, 2, 2 };
            void Send(byte kind, byte[] id, params byte[] rest)
            {
                var datagram = new[] { kind }.Concat(id).Concat(rest).ToArray();
                port.Send(datagram, datagram.Length, listener.LocalEndPoint);
            }
            UdpDevChannel Accept()
            {
                UdpDevChannel? channel = null;
                Assert.True(SpinWait.SpinUntil(() => listener.TryAccept(out channel), 10_000), "The hello opened nothing.");
                return channel!;
            }

            Send(1, oldId); // 1 is a hello
            using var before = Accept();
            Assert.Equal(ChannelState.Open, before.State);

            Send(1, newId);
            using var after = Accept();
            Assert.NotSame(before, after);
            Assert.Equal(ChannelState.Open, after.State);
            Assert.Equal(ChannelState.Closed, before.State);
            Assert.Equal(ChannelCloseReason.Remote, before.CloseReason);

            // Cleaning up the old one leaves the new one working, and a late datagram for the old one goes nowhere.
            before.Dispose();
            Send(6, oldId, 0, 0, 0, 0, 77); // 6 is a reliable message, here number 0
            Send(6, newId, 0, 0, 0, 0, 88);
            var heard = new List<byte>();
            Assert.True(SpinWait.SpinUntil(() =>
            {
                after.Poll(0);
                heard.AddRange(after.Drain().Select(m => m.Bytes.Single()));
                return heard.Count > 0;
            }, 10_000), "The new connection heard nothing.");
            Assert.Equal(new byte[] { 88 }, heard);
            Assert.Equal(ChannelState.Open, after.State);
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
