using Relay.DevNet;
using Relay.Protocol;

namespace Relay.Protocol.Tests.Channels
{
    public class MemoryChannelTests
    {
        private static readonly LinkConditions Bad = new LinkConditions(delayMs: 40, jitterMs: 30, lossPerThousand: 100, reorderPerThousand: 200);

        [Fact]
        public void Same_seed_same_delivery()
        {
            var first = Trace(Bad, 7);
            Assert.True(first.Count > 300, $"Only {first.Count} deliveries.");
            Assert.Equal(first, Trace(Bad, 7));
            Assert.NotEqual(first, Trace(Bad, 8));
        }

        // Every delivery on both ends: when, where, lane and content.
        private static List<string> Trace(LinkConditions conditions, ulong seed)
        {
            using var pair = ChannelPair.Memory(conditions, seed).Opened();
            var trace = new List<string>();
            for (var i = 0; i < 600; i++)
            {
                if (i < 200)
                {
                    pair.Client.Send(ChannelLane.Unreliable, BitConverter.GetBytes(i));
                    pair.Server.Send(i % 2 == 0 ? ChannelLane.Reliable : ChannelLane.Unreliable, BitConverter.GetBytes(i));
                }
                pair.Step();
                foreach (var m in pair.Client.Drain()) trace.Add($"{pair.Now} client {m.Lane} {BitConverter.ToInt32(m.Bytes)}");
                foreach (var m in pair.Server.Drain()) trace.Add($"{pair.Now} server {m.Lane} {BitConverter.ToInt32(m.Bytes)}");
            }
            return trace;
        }

        [Fact]
        public void Reliable_survives_loss()
        {
            // 140 ms round trip at 2% loss, then far worse, over many seeds.
            var duel = new LinkConditions(delayMs: 70, lossPerThousand: 20);
            var awful = new LinkConditions(delayMs: 70, jitterMs: 60, lossPerThousand: 300, reorderPerThousand: 300, reorderHoldMs: 100);
            foreach (var conditions in new[] { duel, awful })
            {
                for (ulong seed = 0; seed < 20; seed++)
                {
                    using var pair = ChannelPair.Memory(conditions, seed).Opened();
                    var up = new List<int>();
                    var down = new List<int>();
                    var sent = 0;
                    pair.Until(() =>
                    {
                        if (sent < 500)
                        {
                            Assert.Equal(ChannelSendResult.Accepted, pair.Client.Send(ChannelLane.Reliable, BitConverter.GetBytes(sent)));
                            Assert.Equal(ChannelSendResult.Accepted, pair.Server.Send(ChannelLane.Reliable, BitConverter.GetBytes(sent)));
                            sent++;
                        }
                        up.AddRange(pair.Server.Drain().Select(m => BitConverter.ToInt32(m.Bytes)));
                        down.AddRange(pair.Client.Drain().Select(m => BitConverter.ToInt32(m.Bytes)));
                        return up.Count >= 500 && down.Count >= 500;
                    });
                    for (var i = 0; i < 400; i++) pair.Step();
                    Assert.Empty(pair.Server.Drain());
                    Assert.Empty(pair.Client.Drain());
                    Assert.Equal(Enumerable.Range(0, 500), up);
                    Assert.Equal(Enumerable.Range(0, 500), down);
                }
            }
        }

        [Fact]
        public void A_bad_link_still_closes_cleanly()
        {
            for (ulong seed = 0; seed < 50; seed++)
            {
                using var pair = ChannelPair.Memory(new LinkConditions(delayMs: 70, lossPerThousand: 200, reorderPerThousand: 200), seed).Opened();
                for (byte i = 0; i < 40; i++) pair.Server.Send(ChannelLane.Reliable, new[] { i });
                pair.Server.Close();
                var start = pair.Now;
                pair.Until(() => pair.Client.State == ChannelState.Closed && pair.Server.State == ChannelState.Closed);
                Assert.True(pair.Now - start < DevChannel.LostAfterMs, "Closing waited for the timeout.");
                Assert.Equal(ChannelCloseReason.Remote, pair.Client.CloseReason);
                Assert.Equal(40, pair.Client.Drain().Count);
            }
        }

        [Fact]
        public void Delay_is_one_way_and_exact()
        {
            using var pair = ChannelPair.Memory(new LinkConditions(delayMs: 70), 1).Opened();
            pair.Client.Send(ChannelLane.Unreliable, new byte[] { 1 });
            var sentAt = pair.Now;
            pair.Until(() => pair.Server.TryReceive(out _));
            Assert.Equal(70, pair.Now - sentAt);
        }

        [Fact]
        public void Loss_drops_about_the_asked_share()
        {
            var got = CountUnreliable(new LinkConditions(lossPerThousand: 20), out _);
            Assert.InRange(got, 9_700, 9_900);
        }

        [Fact]
        public void Jitter_keeps_order_and_reorder_breaks_it()
        {
            // The unreliable lane drops anything older than what it already gave out, so passing shows up as a gap.
            Assert.Equal(10_000, CountUnreliable(new LinkConditions(delayMs: 20, jitterMs: 40), out _));
            var got = CountUnreliable(new LinkConditions(delayMs: 20, reorderPerThousand: 100), out var inOrder);
            Assert.InRange(got, 8_700, 9_300);
            Assert.True(inOrder);
        }

        private static int CountUnreliable(LinkConditions conditions, out bool inOrder)
        {
            using var pair = ChannelPair.Memory(conditions, 3).Opened();
            var got = new List<int>();
            for (var i = 0; i < 10_100; i++)
            {
                if (i < 10_000) pair.Client.Send(ChannelLane.Unreliable, BitConverter.GetBytes(i));
                pair.Step();
                got.AddRange(pair.Server.Drain().Select(m => BitConverter.ToInt32(m.Bytes)));
            }
            inOrder = got.Zip(got.Skip(1)).All(p => p.First < p.Second);
            return got.Count;
        }

        [Fact]
        public void Impossible_conditions_are_refused()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new LinkConditions(delayMs: -1));
            Assert.Throws<ArgumentOutOfRangeException>(() => new LinkConditions(lossPerThousand: 1001));
        }
    }
}
