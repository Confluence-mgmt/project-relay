using Relay.Protocol;
using Relay.Sim;

namespace Relay.Client.Tests
{
    public class AnnouncementStateTests
    {
        private static AnnouncementMessage Gold(int number) => new(5, number, MatchEventKind.GoldEarned, 1, 21, null, null, 80);

        [Fact]
        public void Each_announcement_is_given_out_once()
        {
            var state = new ClientState(7);
            Assert.True(state.Apply(Gold(1)));
            Assert.False(state.Apply(Gold(1)));
            Assert.True(state.Apply(Gold(2)));
            Assert.True(state.TryTakeAnnouncement(out var first) && state.TryTakeAnnouncement(out _));
            Assert.Equal(1, first!.Number);
            Assert.False(state.TryTakeAnnouncement(out _));
            // The events count on their own.
            Assert.True(state.Apply(Snapshots.Hit(1)));

            for (int i = 3; i <= ClientState.MaxWaitingAnnouncements + 12; i++) state.Apply(Gold(i));
            Assert.True(state.TryTakeAnnouncement(out var oldest));
            Assert.Equal(13, oldest!.Number);
        }

        /// <summary>Over the line: units can be attacked by their number, and announcements get through.</summary>
        [Fact]
        public void The_client_knows_of_units()
        {
            var channel = new FakeChannel();
            var client = new MatchClient(channel, 7, 0);
            client.Update(0);
            var minion = new UnitSnapshot(105, UnitKind.MeleeMinion, Team.Red, default, Direction.From(new Vec2(1, 0)), 360);
            var heroes = Snapshots.At(2);
            channel.FromServer(new SeatMessage(0));
            channel.FromServer(new SnapshotMessage(2, 0, heroes.Heroes, heroes.Own!, new MatchSnapshot(5, default, Array.Empty<CampTimerSnapshot>(), Array.Empty<HeroReturn>(), new[] { minion })));
            channel.FromServer(Gold(1));
            client.Update(40);
            Assert.Equal((ClientStatus.Playing, 5), (client.Status, client.State.Newest!.Match!.Gold));
            Assert.True(client.State.TryTakeAnnouncement(out _));
            Assert.True(client.Attack(105));
            Assert.False(client.Attack(106));
            client.Update(80);
            Assert.Equal((Verb.AttackTarget, 105), (channel.Commands[^1].Message.Commands[^1].Verb, channel.Commands[^1].Message.Commands[^1].TargetId));
        }

        /// <summary>
        /// Two moves before one packet: the second replaces the first, which is never sent and so never answered. If the own hero kept it, it would
        /// wait for an answer for ever, and every order behind it too.
        /// </summary>
        [Fact]
        public void A_replaced_order_is_not_waited_for()
        {
            var server = new SmallServer(140);
            server.Run(1_000);
            var waiting = (System.Collections.ICollection)typeof(OwnHero).GetField("_orders", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!.GetValue(server.Own)!;
            Assert.Empty(waiting);
            Vec2 start = server.Me.Position, first = start + new Vec2(0, 3_000), second = start + new Vec2(3_000, 0);
            Assert.True(server.Client.Move(first) && server.Client.Move(second));
            Assert.Single(waiting);
            server.Run(1_500);
            Assert.Empty(waiting);
            Assert.Equal((second, second), (server.Me.Position, server.Own.Position));
        }
    }
}
