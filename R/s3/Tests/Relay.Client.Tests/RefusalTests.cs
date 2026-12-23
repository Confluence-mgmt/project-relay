using Relay.Protocol;
using Relay.Sim;

namespace Relay.Client.Tests
{
    /// <summary>What the player's game knows after the server said no. The server's side is in Relay.Server.Tests.</summary>
    public class RefusalTests
    {
        private const ulong MatchId = 7;

        private static (MatchClient Client, FakeChannel Channel) Asking(int seat = 0)
        {
            var channel = new FakeChannel();
            var client = new MatchClient(channel, MatchId, seat);
            client.Update(0);
            Assert.Equal(ClientStatus.Joining, client.Status);
            channel.Sent.Clear();
            return (client, channel);
        }

        [Fact]
        public void Join_reason_reaches_the_client()
        {
            foreach (var reason in Enum.GetValues<JoinRefusal>())
            {
                var (client, channel) = Asking();
                Assert.Null(client.State.JoinRefusal);
                channel.FromServer(new JoinRefusedMessage(reason));
                client.Update(1);
                Assert.Equal((ClientStatus.Refused, reason), (client.Status, client.State.JoinRefusal));

                // Still so once the server has closed, and nothing that comes later turns it around.
                channel.FromServer(new JoinRefusedMessage(JoinRefusal.WrongMatch));
                channel.FromServer(new SeatMessage(0));
                channel.FromServer(Snapshots.At(1));
                channel.State = ChannelState.Closed;
                channel.CloseReason = ChannelCloseReason.Remote;
                client.Update(100);
                Assert.Equal((ClientStatus.Refused, reason), (client.Status, client.State.JoinRefusal));
                Assert.Null(client.State.Seat);
                Assert.False(client.Stop());
                Assert.Empty(channel.Sent);
            }
        }

        [Fact]
        public void A_full_server_can_answer_before_it_is_asked()
        {
            var channel = new FakeChannel();
            var client = new MatchClient(channel, MatchId, 0);
            channel.FromServer(new JoinRefusedMessage(JoinRefusal.ServerBusy));
            client.Update(0);
            Assert.Equal((ClientStatus.Refused, JoinRefusal.ServerBusy), (client.Status, client.State.JoinRefusal));
            Assert.Empty(channel.Sent);
        }

        [Fact]
        public void A_server_with_another_protocol_means_wrong_version()
        {
            var (client, channel) = Asking();
            // Nothing after the first byte can be understood, and that is enough.
            channel.FromServer(new byte[] { MessageCodec.ProtocolVersion + 1, 99, 1, 2, 3 });
            client.Update(1);
            Assert.Equal((ClientStatus.Refused, JoinRefusal.WrongVersion), (client.Status, client.State.JoinRefusal));
            Assert.Equal(ChannelState.Closed, channel.State);
        }

        [Fact]
        public void Seat_is_confirmed()
        {
            var (client, channel) = Asking(seat: 2);
            Assert.Null(client.State.Seat);

            // The first snapshot may overtake the answer. Whose hero it is, is not sure until then.
            channel.FromServer(Snapshots.At(1), ChannelLane.Unreliable);
            client.Update(1);
            Assert.Equal(ClientStatus.Joining, client.Status);
            Assert.False(client.Stop());

            // The server decides, also when it is not the seat that was asked for.
            channel.FromServer(new SeatMessage(4));
            channel.FromServer(new SeatMessage(1));
            channel.FromServer(new JoinRefusedMessage(JoinRefusal.SeatTaken));
            client.Update(2);
            Assert.Equal((ClientStatus.Playing, 4, 4, 5), (client.Status, client.State.Seat, client.Seat, client.HeroId));
            Assert.Null(client.State.JoinRefusal);
            Assert.True(client.Stop());
        }

        [Fact]
        public void Order_reason_is_private()
        {
            var (client, channel) = Asking();
            channel.FromServer(new SeatMessage(0));
            channel.FromServer(Snapshots.At(1));
            channel.FromServer(new OrderRefusedMessage(3, OrderRefusal.OutsideMap));
            channel.FromServer(new OrderRefusedMessage(2, OrderRefusal.NotReady));
            client.Update(1);

            // Each comes out once, in the order of the server, and changes nothing else.
            Assert.Equal(ClientStatus.Playing, client.Status);
            Assert.True(client.State.TryTakeRefusal(out var first));
            Assert.True(client.State.TryTakeRefusal(out var second));
            Assert.False(client.State.TryTakeRefusal(out _));
            Assert.Equal((3, OrderRefusal.OutsideMap, 2, OrderRefusal.NotReady), (first!.Sequence, first.Reason, second!.Sequence, second.Reason));
            Assert.Equal(1, client.State.Newest!.Tick);
        }

        [Fact]
        public void Replies_are_bounded()
        {
            var state = new ClientState(MatchId);
            for (int i = 1; i <= ClientState.MaxWaitingRefusals + 10; i++) state.Apply(new OrderRefusedMessage(i, OrderRefusal.TooMany));
            int count = 0, first = 0;
            for (; state.TryTakeRefusal(out var refused); count++) if (count == 0) first = refused!.Sequence;
            Assert.Equal((ClientState.MaxWaitingRefusals, 11), (count, first));
        }
    }
}
