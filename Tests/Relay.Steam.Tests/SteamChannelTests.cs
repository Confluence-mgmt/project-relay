using Relay.Protocol;

namespace Relay.Steam.Tests
{
    public class SteamChannelTests
    {
        private const int Port = 3;
        private const ulong Server = 0x0140000100000009; // not a player's account: a server without one

        private readonly PretendSteam _steam = new();
        private readonly PretendSteam.Side _server, _mia;
        private readonly SteamHub _here, _there;
        private long _now = 1000;

        public SteamChannelTests()
        {
            (_server, _mia) = (_steam.Open(Server), _steam.Open(PretendSteam.Player(1)));
            (_here, _there) = (new SteamHub(_server), new SteamHub(_mia));
            _here.Listen(Port);
        }

        private (SteamChannel Client, SteamChannel Server) Pair()
        {
            var client = _there.Connect(Server, Port);
            Assert.Equal((ChannelState.Connecting, ChannelSendResult.NotOpen), (client.State, client.Send(ChannelLane.Reliable, new byte[] { 1 })));
            Assert.True(_here.TryAccept(out var server));
            Step(client, server);
            Assert.Equal((ChannelState.Open, ChannelState.Open), (client.State, server.State));
            return (client, server);
        }

        private void Step(params SteamChannel[] all)
        {
            _now += 5;
            foreach (var channel in all) channel.Poll(_now);
        }

        private static List<(ChannelLane Lane, byte[] Bytes)> Drain(IChannel channel)
        {
            var all = new List<(ChannelLane, byte[])>();
            while (channel.TryReceive(out var m)) all.Add((m.Lane, m.Payload.ToArray()));
            return all;
        }

        [Fact]
        public void Each_side_knows_the_other()
        {
            var (client, server) = Pair();
            Assert.Equal((Server, PretendSteam.Player(1)), (client.Other, server.Other));
        }

        [Fact]
        public void Carries_both_lanes_both_ways()
        {
            (_steam.Lost, _steam.Late) = (10, 30);
            var (client, server) = Pair();
            foreach (var (from, to) in new[] { (client, server), (server, client) })
            {
                var got = new List<(ChannelLane Lane, byte[] Bytes)>();
                for (int i = 0; i < 2000; i++)
                {
                    Assert.Equal(ChannelSendResult.Accepted, from.Send(ChannelLane.Reliable, BitConverter.GetBytes(i)));
                    Assert.Equal(ChannelSendResult.Accepted, from.Send(ChannelLane.Unreliable, BitConverter.GetBytes(i)));
                    if (i % 7 != 0) continue;
                    Step(client, server);
                    got.AddRange(Drain(to));
                }
                Step(client, server);
                got.AddRange(Drain(to));
                Assert.Equal(Enumerable.Range(0, 2000), got.Where(m => m.Lane == ChannelLane.Reliable).Select(m => BitConverter.ToInt32(m.Bytes)));
                var loose = got.Where(m => m.Lane == ChannelLane.Unreliable).Select(m => BitConverter.ToInt32(m.Bytes)).ToArray();
                Assert.InRange(loose.Length, 1000, 1950);
                Assert.Equal(loose.Distinct().Order(), loose);
            }
        }

        [Fact]
        public void Refuses_what_does_not_fit()
        {
            var (client, server) = Pair();
            Assert.Throws<ArgumentException>(() => client.Send(ChannelLane.Reliable, Array.Empty<byte>()));
            foreach (var lane in new[] { ChannelLane.Unreliable, ChannelLane.Reliable })
            {
                int most = ChannelLimits.MaxBytes(lane);
                Assert.Equal(ChannelSendResult.TooLarge, client.Send(lane, new byte[most + 1]));
                Assert.Equal(ChannelSendResult.Accepted, client.Send(lane, new byte[most]));
                Assert.Equal(most, Drain(server).Single().Bytes.Length);
                // Somebody with a program of his own does not care about our limits.
                _mia.Send(client.Line, new byte[most + 1], lane == ChannelLane.Reliable);
                Assert.Empty(Drain(server));
            }
            int sent = 0;
            while (client.Send(ChannelLane.Reliable, new byte[ChannelLimits.MaxReliableBytes]) == ChannelSendResult.Accepted) Assert.InRange(++sent, 1, 100);
            Assert.Equal(ChannelSendResult.QueueFull, client.Send(ChannelLane.Reliable, new byte[ChannelLimits.MaxReliableBytes]));
            Assert.Equal(ChannelSendResult.Accepted, client.Send(ChannelLane.Unreliable, new byte[1100])); // lost, and that is allowed
            Assert.Equal(sent, Drain(server).Count(m => m.Lane == ChannelLane.Reliable));
            Assert.Equal(ChannelSendResult.Accepted, client.Send(ChannelLane.Reliable, new byte[1]));
        }

        /// <summary>A program of somebody else can send what it wants, and as fast as it can.</summary>
        [Fact]
        public void A_flood_and_empty_messages()
        {
            var (client, server) = Pair();
            for (int i = 0; i < 5000; i++) _mia.Send(client.Line, i % 2 == 0 ? Array.Empty<byte>() : new byte[ChannelLimits.MaxUnreliableBytes + 1], isReliable: i % 2 == 0);
            int before = _server.Waiting;
            Step(server);
            Assert.Equal(1024, before - _server.Waiting);
            Assert.False(server.TryReceive(out _));
            Assert.Equal(2048, before - _server.Waiting);
            while (_server.Waiting > 0) Step(server);
            Assert.False(server.TryReceive(out _));

            // Good ones that nobody reads: the rest stays with Steam, and Steam holds the other side back.
            for (int i = 0; i < 3000; i++) client.Send(ChannelLane.Reliable, BitConverter.GetBytes(i));
            for (int i = 0; i < 5; i++) Step(server);
            Assert.Equal(3000 - 1024, _server.Waiting);
            Assert.Equal(Enumerable.Range(0, 3000), Drain(server).Select(m => BitConverter.ToInt32(m.Bytes)));
        }

        /// <summary>Steam promises that it is the one who was meant. If it ever is not, nothing is said to him.</summary>
        [Fact]
        public void Another_one_answers()
        {
            _steam.Impostor = PretendSteam.Player(66);
            var client = _there.Connect(Server, Port);
            Assert.True(_here.TryAccept(out var server));
            Step(client);
            Assert.Equal((ChannelState.Closed, ChannelCloseReason.Lost), (client.State, client.CloseReason));
            server.Dispose();
            Assert.Equal((0, 0), (_server.Lines, _mia.Lines));
        }

        [Fact]
        public void Goodbyes()
        {
            // What was accepted before Close still arrives.
            var (client, server) = Pair();
            for (byte i = 0; i < 100; i++) server.Send(ChannelLane.Reliable, new[] { i });
            client.Send(ChannelLane.Reliable, new byte[] { 1 });
            Step(server);
            server.Close();
            Assert.False(server.TryReceive(out _));
            Assert.Equal((ChannelState.Closing, ChannelSendResult.NotOpen), (server.State, server.Send(ChannelLane.Reliable, new byte[] { 1 })));
            Step(server, client);
            Assert.Equal((ChannelState.Closed, ChannelCloseReason.Local), (server.State, server.CloseReason));
            Assert.Equal((ChannelState.Closed, ChannelCloseReason.Remote), (client.State, client.CloseReason));
            Assert.Equal(Enumerable.Range(0, 100), Drain(client).Select(m => (int)m.Bytes[0]));
            client.Close();
            client.Dispose();
            Assert.Equal(ChannelCloseReason.Remote, client.CloseReason);

            // It waits for the other side to confirm, but not for ever.
            (client, server) = Pair();
            _steam.IsStuck = true;
            server.Close();
            Step(server);
            _now += SteamChannel.ClosingMs - 10;
            Step(server);
            Assert.Equal(ChannelState.Closing, server.State);
            Step(server);
            Assert.Equal(ChannelState.Closed, server.State);
            _steam.IsStuck = false;
            Step(client);

            // Both at once, thrown away, and a cut cable.
            (client, server) = Pair();
            client.Close();
            server.Close();
            Step(client, server);
            Step(client, server);
            Assert.Equal((ChannelCloseReason.Local, ChannelCloseReason.Local), (client.CloseReason, server.CloseReason));
            (client, server) = Pair();
            client.Dispose();
            client.Dispose();
            Step(client, server);
            Assert.Equal((ChannelState.Closed, ChannelCloseReason.Remote), (server.State, server.CloseReason));
            (client, server) = Pair();
            _mia.Cut();
            Step(client);
            Assert.Equal((ChannelState.Closed, ChannelCloseReason.Lost), (client.State, client.CloseReason));
            server.Dispose();

            // Nothing stays behind in Steam.
            Assert.Equal((0, 0), (_server.Lines, _mia.Lines));
            Assert.Throws<ArgumentOutOfRangeException>(() => client.Poll(_now - 1));
        }

        [Fact]
        public void A_quiet_window_keeps_its_connection()
        {
            var (client, server) = Pair();
            for (int i = 0; i < 100; i++) server.Poll(_now += 500);
            Assert.Equal(ChannelState.Open, server.State);
            server.Send(ChannelLane.Reliable, new byte[] { 5 });
            client.Poll(_now);
            Assert.Single(Drain(client));
        }

        [Fact]
        public void Nobody_at_home()
        {
            var client = _there.Connect(PretendSteam.Player(77), Port);
            Step(client);
            Assert.Equal((ChannelState.Closed, ChannelCloseReason.Lost), (client.State, client.CloseReason));
            // The right server and the wrong port.
            client = _there.Connect(Server, Port + 1);
            Step(client);
            Assert.Equal(ChannelState.Closed, client.State);
            Assert.Equal(0, _mia.Lines);
            Assert.Throws<ArgumentOutOfRangeException>(() => _there.Connect(0, Port));
        }

        [Fact]
        public void Who_may_come()
        {
            // Only accounts of players, only those who are wanted, and nobody without Steam's word for who he is.
            using var stranger = new SteamHub(_steam.Open(0x0140000100000055));
            AssertTurnedAway(stranger.Connect(Server, Port));
            _here.MayCome = id => id != PretendSteam.Player(1);
            AssertTurnedAway(_there.Connect(Server, Port));
            _here.MayCome = null;
            _steam.IsSafe = false;
            var unsafeOne = _there.Connect(Server, Port);
            Assert.False(_here.TryAccept(out _));
            Step(unsafeOne);
            Assert.Equal((ChannelState.Closed, ChannelCloseReason.Lost), (unsafeOne.State, unsafeOne.CloseReason));
            _steam.IsSafe = true;
            Assert.Equal((0, 0), (_server.Lines, _mia.Lines));

            void AssertTurnedAway(SteamChannel client)
            {
                Assert.False(_here.TryAccept(out _));
                Step(client);
                Assert.Equal((ChannelState.Closed, ChannelCloseReason.Remote), (client.State, client.CloseReason));
            }
        }

        [Fact]
        public void Nobody_can_fill_the_door()
        {
            // One player with many connections.
            var many = Enumerable.Range(0, 20).Select(_ => _there.Connect(Server, Port)).ToArray();
            var inside = new List<SteamChannel>();
            Accept();
            Assert.Equal(SteamHub.MostOfOne, inside.Count);
            // He can come back as soon as one is gone.
            inside[0].Dispose();
            many = many.Append(_there.Connect(Server, Port)).ToArray();
            Accept();
            Assert.Equal(SteamHub.MostOfOne + 1, inside.Count);

            // Many players at once, and nobody looks after them.
            var crowd = Enumerable.Range(100, 200).Select(i => new SteamHub(_steam.Open(PretendSteam.Player((uint)i)))).Select(h => h.Connect(Server, Port)).ToArray();
            _here.Pump();
            _here.Pump();
            Assert.InRange(_server.Lines, SteamHub.MostWaiting, SteamHub.MostWaiting + SteamHub.MostOfOne);

            // Those who went again before anybody looked are not handed out.
            foreach (var one in crowd) one.Dispose();
            _here.Pump();
            int before = inside.Count;
            Accept();
            Assert.Equal(before, inside.Count);

            void Accept()
            {
                for (int i = 0; i < 3; i++)
                    while (_here.TryAccept(out var channel)) inside.Add(channel);
            }
        }
    }
}
