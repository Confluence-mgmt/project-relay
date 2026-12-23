using Relay.DevNet;
using Relay.Protocol;

namespace Relay.Protocol.Tests.Channels
{
    /// <summary>What every IChannel promises. Each part runs on a fresh pair of each kind.</summary>
    public class ChannelTests
    {
        [Theory]
        [InlineData("memory")]
        [InlineData("udp")]
        public void Contract(string kind)
        {
            foreach (var part in new Action<ChannelPair>[]
            {
                Opens_then_carries_both_lanes_both_ways, Refuses_what_does_not_fit, Copies_what_it_is_given,
                Fills_up_and_recovers, Close_still_delivers_what_was_accepted, Close_drops_what_was_not_read,
                Both_sides_may_close_at_once, Dispose_closes_the_other_side, Silence_is_a_lost_connection,
                Time_never_goes_back,
            })
            {
                using var pair = ChannelPair.Create(kind);
                part(pair);
            }
        }

        private static void Opens_then_carries_both_lanes_both_ways(ChannelPair pair)
        {
            Assert.Equal(ChannelState.Connecting, pair.Client.State);
            Assert.Equal(ChannelSendResult.NotOpen, pair.Client.Send(ChannelLane.Reliable, new byte[] { 1 }));
            pair.Opened();
            Assert.Equal(ChannelCloseReason.None, pair.Client.CloseReason);

            foreach (var (from, to) in new[] { (pair.Client, pair.Server), (pair.Server, pair.Client) })
            {
                Assert.False(to.TryReceive(out _));
                for (byte i = 0; i < 100; i++)
                {
                    Assert.Equal(ChannelSendResult.Accepted, from.Send(ChannelLane.Reliable, new byte[] { i, 7 }));
                    Assert.Equal(ChannelSendResult.Accepted, from.Send(ChannelLane.Unreliable, new byte[] { i }));
                }
                var got = new List<(ChannelLane Lane, byte[] Bytes)>();
                pair.Until(() => { got.AddRange(to.Drain()); return got.Count(m => m.Lane == ChannelLane.Reliable) == 100; });

                Assert.Equal(Enumerable.Range(0, 100).Select(i => new[] { (byte)i, (byte)7 }), got.Where(m => m.Lane == ChannelLane.Reliable).Select(m => m.Bytes));
                var unreliable = got.Where(m => m.Lane == ChannelLane.Unreliable).Select(m => (int)m.Bytes.Single()).ToArray();
                Assert.NotEmpty(unreliable);
                Assert.Equal(unreliable.Distinct().Order(), unreliable);
            }
        }

        private static void Refuses_what_does_not_fit(ChannelPair pair)
        {
            pair.Opened();
            Assert.Equal(1100, ChannelLimits.MaxUnreliableBytes);
            Assert.Throws<ArgumentException>(() => pair.Client.Send(ChannelLane.Reliable, Array.Empty<byte>()));
            foreach (var lane in new[] { ChannelLane.Unreliable, ChannelLane.Reliable })
            {
                var largest = Enumerable.Range(0, ChannelLimits.MaxBytes(lane)).Select(i => (byte)(i * 31 % 251)).ToArray();
                Assert.Equal(ChannelSendResult.TooLarge, pair.Client.Send(lane, new byte[largest.Length + 1]));
                Assert.Equal(ChannelSendResult.Accepted, pair.Client.Send(lane, largest));
                var got = new List<(ChannelLane Lane, byte[] Bytes)>();
                pair.Until(() => { got.AddRange(pair.Server.Drain()); return got.Count > 0; });
                Assert.Equal(lane, got.Single().Lane);
                Assert.Equal(largest, got.Single().Bytes);
            }
        }

        private static void Copies_what_it_is_given(ChannelPair pair)
        {
            pair.Opened();
            var buffer = new byte[] { 1, 2, 3 };
            pair.Client.Send(ChannelLane.Reliable, buffer);
            buffer[0] = 99;
            var got = new List<(ChannelLane Lane, byte[] Bytes)>();
            pair.Until(() => { got.AddRange(pair.Server.Drain()); return got.Count > 0; });
            Assert.Equal(new byte[] { 1, 2, 3 }, got.Single().Bytes);
        }

        private static void Fills_up_and_recovers(ChannelPair pair)
        {
            pair.Opened();
            for (var i = 0; i < DevChannel.MaxWaitingReliable; i++)
                Assert.Equal(ChannelSendResult.Accepted, pair.Client.Send(ChannelLane.Reliable, BitConverter.GetBytes(i)));
            Assert.Equal(ChannelSendResult.QueueFull, pair.Client.Send(ChannelLane.Reliable, new byte[] { 1 }));

            var got = new List<int>();
            pair.Until(() => { got.AddRange(pair.Server.Drain().Select(m => BitConverter.ToInt32(m.Bytes))); return got.Count >= DevChannel.MaxWaitingReliable; });
            Assert.Equal(Enumerable.Range(0, DevChannel.MaxWaitingReliable), got);
            pair.Until(() => pair.Client.Send(ChannelLane.Reliable, new byte[] { 1 }) == ChannelSendResult.Accepted);
        }

        private static void Close_still_delivers_what_was_accepted(ChannelPair pair)
        {
            pair.Opened();
            for (byte i = 0; i < 100; i++) pair.Server.Send(ChannelLane.Reliable, new[] { i });
            pair.Server.Close();
            Assert.NotEqual(ChannelState.Open, pair.Server.State);
            Assert.Equal(ChannelCloseReason.Local, pair.Server.CloseReason);
            Assert.Equal(ChannelSendResult.NotOpen, pair.Server.Send(ChannelLane.Reliable, new byte[] { 1 }));

            pair.Until(() => pair.Client.State == ChannelState.Closed && pair.Server.State == ChannelState.Closed);
            Assert.Equal(ChannelCloseReason.Remote, pair.Client.CloseReason);
            Assert.Equal(ChannelCloseReason.Local, pair.Server.CloseReason);
            Assert.Equal(ChannelSendResult.NotOpen, pair.Client.Send(ChannelLane.Unreliable, new byte[] { 1 }));
            Assert.Equal(Enumerable.Range(0, 100), pair.Client.Drain().Select(m => (int)m.Bytes.Single()));

            pair.Client.Close();
            pair.Step();
            Assert.Equal(ChannelState.Closed, pair.Client.State);
            Assert.Equal(ChannelCloseReason.Remote, pair.Client.CloseReason);
        }

        private static void Close_drops_what_was_not_read(ChannelPair pair)
        {
            pair.Opened();
            pair.Client.Send(ChannelLane.Reliable, new byte[] { 1 });
            for (var i = 0; i < 20; i++) pair.Step();
            pair.Server.Close();
            Assert.False(pair.Server.TryReceive(out _));
        }

        private static void Both_sides_may_close_at_once(ChannelPair pair)
        {
            pair.Opened();
            pair.Client.Send(ChannelLane.Reliable, new byte[] { 1 });
            pair.Server.Send(ChannelLane.Reliable, new byte[] { 2 });
            pair.Client.Close();
            pair.Server.Close();
            var start = pair.Now;
            pair.Until(() => pair.Client.State == ChannelState.Closed && pair.Server.State == ChannelState.Closed);
            Assert.True(pair.Now - start < DevChannel.LostAfterMs, "Closing waited for the timeout.");
        }

        private static void Dispose_closes_the_other_side(ChannelPair pair)
        {
            pair.Opened();
            pair.Client.Dispose();
            Assert.Equal(ChannelState.Closed, pair.Client.State);
            Assert.Equal(ChannelSendResult.NotOpen, pair.Client.Send(ChannelLane.Reliable, new byte[] { 1 }));
            pair.Client.Dispose();
            pair.Until(() => pair.Server.State == ChannelState.Closed);
            Assert.Equal(ChannelCloseReason.Remote, pair.Server.CloseReason);
        }

        private static void Silence_is_a_lost_connection(ChannelPair pair)
        {
            pair.Opened();

            // Quiet but polled is fine for as long as it takes.
            for (var i = 0; i < 100; i++) pair.Step(500);
            Assert.Equal(ChannelState.Open, pair.Client.State);
            Assert.Equal(ChannelState.Open, pair.Server.State);

            // Then the client is never polled again.
            var now = pair.Now;
            for (var i = 0; i < 100; i++) pair.Server.Poll(now += 500);
            Assert.Equal(ChannelState.Closed, pair.Server.State);
            Assert.Equal(ChannelCloseReason.Lost, pair.Server.CloseReason);
        }

        private static void Time_never_goes_back(ChannelPair pair)
        {
            pair.Opened();
            Assert.Throws<ArgumentOutOfRangeException>(() => pair.Client.Poll(pair.Now - 1));
        }
    }
}
