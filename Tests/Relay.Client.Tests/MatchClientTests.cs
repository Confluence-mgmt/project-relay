using Relay.Protocol;
using Relay.Sim;

namespace Relay.Client.Tests
{
    public class MatchClientTests
    {
        private const ulong MatchId = 7;

        private static (MatchClient Client, FakeChannel Channel) Playing(int hp = 1200)
        {
            var channel = new FakeChannel();
            var client = new MatchClient(channel, MatchId, 0);
            client.Update(0);
            channel.FromServer(new SeatMessage(0));
            channel.FromServer(Snapshots.At(1, hp));
            client.Update(1);
            Assert.Equal(ClientStatus.Playing, client.Status);
            channel.Sent.Clear();
            return (client, channel);
        }

        [Fact]
        public void It_joins_once_when_the_channel_opens()
        {
            var channel = new FakeChannel { State = ChannelState.Connecting };
            var client = new MatchClient(channel, MatchId, 4);
            client.Update(0);
            Assert.Equal(ClientStatus.Connecting, client.Status);
            Assert.Empty(channel.Sent);

            channel.State = ChannelState.Open;
            for (int now = 10; now < 500; now += 10) client.Update(now);
            Assert.Equal(ClientStatus.Joining, client.Status);
            var sent = Assert.Single(channel.Sent);
            Assert.Equal(ChannelLane.Reliable, sent.Lane);
            var join = Assert.IsType<JoinMessage>(FakeChannel.Read(sent.Bytes));
            Assert.Equal(MatchId, join.MatchId);
            Assert.Equal(new byte[] { 4 }, join.Token.ToArray());
        }

        [Fact]
        public void The_newest_packet_goes_out_30_times_a_second()
        {
            var (client, channel) = Playing();
            Assert.True(client.Move(new Vec2(1000, 0)));
            for (int now = 2; now <= 1001; now++) client.Update(now);

            var packets = channel.Commands.ToList();
            Assert.InRange(packets.Count, 30, 31);
            Assert.All(packets, p => Assert.Equal(1, Assert.Single(p.Message.Commands).Sequence));
            Assert.All(channel.Sent, s => Assert.Equal(ChannelLane.Unreliable, s.Lane));
        }

        [Fact]
        public void A_long_frame_does_not_cause_a_burst()
        {
            var (client, channel) = Playing();
            client.Stop();
            client.Update(5_000);
            client.Update(5_001);
            Assert.InRange(channel.Sent.Count, 1, 2);
        }

        [Fact]
        public void The_last_order_between_two_packets_wins()
        {
            var (client, channel) = Playing();
            client.Move(new Vec2(1000, 0));
            client.Hold();
            client.Attack(4);
            client.Update(100);
            var command = Assert.Single(Assert.Single(channel.Commands).Message.Commands);
            Assert.Equal((Verb.AttackTarget, 4, 1), (command.Verb, command.TargetId, command.Sequence));

            client.Stop();
            client.Update(200);
            Assert.Equal(new[] { 1, 2 }, channel.Commands.Last().Message.Commands.Select(c => c.Sequence));
        }

        [Fact]
        public void A_cast_is_not_swallowed_by_the_order_after_it()
        {
            var (client, channel) = Playing();
            Assert.True(client.Move(new Vec2(1000, 0)));
            Assert.True(client.Cast(AbilitySlot.Q, new Vec2(5, -6)));
            Assert.True(client.Hold());
            Assert.True(client.Move(new Vec2(2000, 0)));
            // Three new ones is all that a packet holds.
            Assert.False(client.Cast(AbilitySlot.W, default));
            client.Update(100);
            var packet = Assert.Single(channel.Commands).Message;
            Assert.Equal(new[] { (1, Verb.Move, 1000, 0), (2, Verb.CastQ, 5, -6), (3, Verb.Move, 2000, 0) },
                packet.Commands.Select(c => (c.Sequence, c.Verb, c.AimXMm, c.AimYMm)));

            foreach (var (slot, verb) in new[] { (AbilitySlot.W, Verb.CastW), (AbilitySlot.E, Verb.CastE), (AbilitySlot.R, Verb.CastR) })
            {
                Assert.True(client.Cast(slot, default));
                client.Update(200 + 100 * (int)slot);
                Assert.Equal(verb, channel.Commands.Last().Message.Commands[^1].Verb);
            }
            Assert.False(client.Cast((AbilitySlot)4, default));
            Assert.False(client.Cast((AbilitySlot)(-1), default));
        }

        [Fact]
        public void A_far_aim_keeps_its_direction()
        {
            var (client, channel) = Playing();
            Assert.True(client.Cast(AbilitySlot.R, new Vec2(int.MinValue, int.MinValue)));
            client.Update(100);
            var command = Assert.Single(Assert.Single(channel.Commands).Message.Commands);
            Assert.Equal(command.AimXMm, command.AimYMm);
            Assert.InRange(command.AimXMm, -CommandIntent.MaxAimYMm, -1000);
        }

        [Fact]
        public void Orders_that_cannot_be_sent_are_refused_or_brought_in_range()
        {
            var (client, channel) = Playing();
            Assert.False(client.Attack(0));
            Assert.False(client.Attack(7));
            Assert.False(client.Attack(int.MinValue));
            Assert.True(client.Move(new Vec2(int.MaxValue, int.MinValue)));
            client.Update(100);
            var command = Assert.Single(Assert.Single(channel.Commands).Message.Commands);
            Assert.Equal((CommandIntent.MaxAimXMm, -CommandIntent.MaxAimYMm), (command.AimXMm, command.AimYMm));
        }

        [Fact]
        public void No_orders_before_the_first_snapshot()
        {
            var channel = new FakeChannel();
            var client = new MatchClient(channel, MatchId, 0);
            client.Update(0);
            Assert.False(client.Move(default));
            client.Update(1000);
            Assert.Empty(channel.Commands);
        }

        [Fact]
        public void A_closed_door_before_the_first_snapshot_means_refused()
        {
            var channel = new FakeChannel();
            var client = new MatchClient(channel, MatchId, 0);
            client.Update(0);
            channel.State = ChannelState.Closed;
            channel.CloseReason = ChannelCloseReason.Remote;
            client.Update(1);
            Assert.Equal(ClientStatus.Refused, client.Status);
        }

        [Fact]
        public void The_result_is_read_even_when_the_server_already_closed()
        {
            var (client, channel) = Playing();
            channel.FromServer(Snapshots.At(20, 0));
            channel.FromServer(new FinishMessage(MatchId, MatchOutcome.BlueWins, FinishReason.HeroDefeated, 20, 1));
            channel.State = ChannelState.Closed;
            channel.CloseReason = ChannelCloseReason.Remote;
            client.Update(50);
            Assert.Equal(ClientStatus.Finished, client.Status);
            Assert.Equal(0, client.State.Newest!.Heroes[3].Hp);
            Assert.False(client.Stop());
        }

        [Fact]
        public void A_lost_connection_is_not_a_result()
        {
            var (client, channel) = Playing();
            channel.State = ChannelState.Closed;
            channel.CloseReason = ChannelCloseReason.Lost;
            client.Update(50);
            Assert.Equal(ClientStatus.Disconnected, client.Status);
        }

        [Fact]
        public void Nonsense_from_the_server_ends_the_connection()
        {
            var (client, channel) = Playing();
            channel.FromServer(new byte[] { 1, 2, 3 });
            channel.FromServer(Snapshots.At(50, 5));
            client.Update(50);
            Assert.Equal(ChannelState.Closed, channel.State);
            Assert.Equal(ClientStatus.Disconnected, client.Status);
            Assert.Equal(1, client.State.Newest!.Tick);
        }
    }
}
