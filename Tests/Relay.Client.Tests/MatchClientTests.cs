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
            // Those three have to go out once more before there is room again.
            client.Update(150);

            foreach (var (slot, verb) in new[] { (AbilitySlot.W, Verb.CastW), (AbilitySlot.E, Verb.CastE), (AbilitySlot.R, Verb.CastR) })
            {
                Assert.True(client.Cast(slot, default));
                client.Update(200 + 100 * (int)slot);
                Assert.Equal(verb, channel.Commands.Last().Message.Commands[^1].Verb);
            }
            Assert.False(client.Cast((AbilitySlot)4, default));
            Assert.False(client.Cast((AbilitySlot)(-1), default));
        }

        /// <summary>
        /// Every press is a cast with an aim of its own, so none replaces another and each can be told apart.
        /// presses[i] is how often a button goes down before update i. Answers with the aims that were taken, each with the packet that came next.
        /// </summary>
        private static (List<(int Aim, int Packet)> Taken, List<CommandMessage> Packets, int Refused) Press(IEnumerable<int> presses)
        {
            var (client, channel) = Playing();
            var taken = new List<(int, int)>();
            int now = 100, aim = 0, refused = 0;
            // The packets at the end carry nothing new. They are the second send of what came last.
            foreach (int count in presses.Concat(new[] { 0, 0, 0 }))
            {
                for (int i = 0; i < count; i++)
                {
                    if (client.Cast((AbilitySlot)(aim % 4), new Vec2(++aim, 0))) taken.Add((aim, channel.Sent.Count));
                    else refused++;
                }
                client.Update(now += 40);
            }
            return (taken, channel.Commands.Select(c => c.Message).ToList(), refused);
        }

        // What the server makes of the packets that arrive: it reads every number above the highest one so far.
        private static List<int> Read(IEnumerable<CommandMessage> packets)
        {
            var read = new List<int>();
            int last = 0;
            foreach (var command in packets.SelectMany(p => p.Commands).Where(c => c.Sequence > last))
            {
                last = command.Sequence;
                read.Add(command.AimXMm);
            }
            return read;
        }

        // Every way to press 0 to 4 times before each of four packets, then a long wild one.
        private static IEnumerable<int[]> Patterns()
        {
            for (int n = 0; n < 5 * 5 * 5 * 5; n++) yield return new[] { n % 5, n / 5 % 5, n / 25 % 5, n / 125 };
            var random = new Random(36);
            yield return Enumerable.Range(0, 200).Select(_ => random.Next(6)).ToArray();
        }

        [Fact]
        public void One_lost_packet_loses_no_order()
        {
            foreach (var presses in Patterns())
            {
                var (taken, packets, _) = Press(presses);
                var aims = taken.Select(t => t.Aim).ToList();
                var name = string.Join(",", presses.Take(8));
                Assert.True(aims.SequenceEqual(Read(packets)), name);
                foreach (int aim in aims) Assert.True(packets.Count(p => p.Commands.Any(c => c.AimXMm == aim)) >= 2, $"{name}: {aim}");
                for (int lost = 0; lost < packets.Count; lost++)
                    Assert.True(aims.SequenceEqual(Read(packets.Where((_, i) => i != lost))), $"{name}: without packet {lost}");
            }

            // The case that was found: a walk after each cast pushed the first cast out after one send.
            var (client, channel) = Playing();
            Assert.True(client.Cast(AbilitySlot.Q, default) && client.Move(new Vec2(1, 0)));
            client.Update(100);
            Assert.True(client.Cast(AbilitySlot.E, default) && client.Move(new Vec2(2, 0)));
            for (int now = 140; now < 300; now += 40) client.Update(now);
            var read = channel.Commands.Skip(1).SelectMany(p => p.Message.Commands).DistinctBy(c => c.Sequence).OrderBy(c => c.Sequence);
            Assert.Equal(new[] { Verb.CastQ, Verb.Move, Verb.CastE, Verb.Move }, read.Select(c => c.Verb));
        }

        [Fact]
        public void Waiting_orders_are_bounded()
        {
            int late = 0, refusedAtAll = 0;
            foreach (var presses in Patterns())
            {
                var (taken, packets, refused) = Press(presses);
                foreach (var (aim, packet) in taken)
                {
                    int delay = packets.FindIndex(p => p.Commands.Any(c => c.AimXMm == aim)) - packet;
                    Assert.InRange(delay, 0, 1);
                    late += delay;
                }
                refusedAtAll += refused;
            }
            Assert.True(late > 0 && refusedAtAll > 0, $"{late} late, {refusedAtAll} refused");

            // However often a button goes down between two packets. The player hears of the rest at once.
            var (client, channel) = Playing();
            Assert.Equal(CommandMessage.MaxCommands, Enumerable.Range(0, 1000).Count(_ => client.Cast(AbilitySlot.Q, default)));
            client.Update(100);
            Assert.Equal(CommandMessage.MaxCommands, Enumerable.Range(0, 1000).Count(_ => client.Cast(AbilitySlot.W, default)));
            for (int now = 140; now < 400; now += 40) client.Update(now);
            Assert.Equal(2 * CommandMessage.MaxCommands, channel.Commands.Last().Message.Commands[^1].Sequence);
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
        public void An_enemy_out_of_sight_cannot_be_attacked()
        {
            var (client, channel) = Playing();
            Assert.True(client.Attack(4));
            var all = Snapshots.At(5);
            channel.FromServer(new SnapshotMessage(5, 0, all.Heroes.Where(h => h.EntityId != 4).ToArray(), all.Own!));
            client.Update(50);
            Assert.False(client.Attack(4));
            Assert.True(client.Attack(5));
        }

        [Fact]
        public void Full_snapshots_are_acknowledged()
        {
            var (client, channel) = Playing();
            channel.FromServer(Snapshots.At(5), ChannelLane.Unreliable);
            channel.FromServer(Snapshots.At(7).DeltaFrom(Snapshots.At(5)), ChannelLane.Unreliable);
            client.Update(50);
            client.Update(51);
            var sent = Assert.Single(channel.Sent);
            Assert.Equal((ChannelLane.Unreliable, 5), (sent.Lane, Assert.IsType<SnapshotAckMessage>(FakeChannel.Read(sent.Bytes)).Tick));
            Assert.Equal(7, client.State.Newest!.Tick);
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
