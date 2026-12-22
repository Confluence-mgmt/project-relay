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
    }
}
