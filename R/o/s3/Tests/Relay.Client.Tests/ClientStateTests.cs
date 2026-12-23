using Relay.Protocol;
using Relay.Sim;

namespace Relay.Client.Tests
{
    public class ClientStateTests
    {
        private const ulong MatchId = 7;

        [Fact]
        public void Only_the_server_changes_hp()
        {
            var state = new ClientState(MatchId);
            Assert.Null(state.Newest);
            Assert.True(state.Apply(Snapshots.At(10, hp: 1000)));

            // An event says what to show. HP waits for the snapshot.
            Assert.True(state.Apply(Snapshots.Hit(1, 1000, flags: SimEventFlags.Lethal)));
            Assert.Equal(1000, state.Newest!.Heroes[3].Hp);

            // Older and repeated ones are ignored, whatever they say.
            Assert.False(state.Apply(Snapshots.At(8, hp: 1200)));
            Assert.False(state.Apply(Snapshots.At(10, hp: 1)));
            Assert.Equal(10, state.Newest.Tick);
            Assert.Equal(1000, state.Newest.Heroes[3].Hp);

            Assert.True(state.Apply(Snapshots.At(12, hp: 0)));
            Assert.Equal(0, state.Newest.Heroes[3].Hp);
        }

        [Fact]
        public void Each_event_is_given_out_once()
        {
            var state = new ClientState(MatchId);
            Assert.True(state.Apply(Snapshots.Hit(4)));
            Assert.False(state.Apply(Snapshots.Hit(4)));
            Assert.False(state.Apply(Snapshots.Hit(3)));
            Assert.True(state.Apply(Snapshots.Hit(5)));

            Assert.True(state.TryTakeEvent(out var first));
            Assert.True(state.TryTakeEvent(out var second));
            Assert.False(state.TryTakeEvent(out _));
            Assert.Equal((4, 5), (first!.Number, second!.Number));
        }

        [Fact]
        public void Events_nobody_takes_do_not_pile_up()
        {
            var state = new ClientState(MatchId);
            for (int i = 1; i <= ClientState.MaxWaitingEvents + 10; i++) state.Apply(Snapshots.Hit(i));
            Assert.True(state.TryTakeEvent(out var first));
            Assert.Equal(11, first!.Number);
        }

        [Fact]
        public void Recent_snapshots_are_kept_in_order_for_drawing()
        {
            var state = new ClientState(MatchId);
            for (int tick = 2; tick <= 40; tick += 2) state.Apply(Snapshots.At(tick));
            Assert.Equal(ClientState.RecentCount, state.Recent.Count);
            Assert.Equal(40, state.Recent[state.Recent.Count - 1].Tick);
            Assert.Equal(state.Recent.Select(s => s.Tick).Order(), state.Recent.Select(s => s.Tick));
        }

        private static int? AckOf(ClientState state) => state.TryTakeAck(out var ack) ? ack!.Tick : null;

        [Fact]
        public void A_delta_needs_what_it_builds_on()
        {
            var state = new ClientState(MatchId);
            var first = Snapshots.At(10, hp: 900);
            Assert.True(state.Apply(first));
            Assert.Equal(10, AckOf(state));
            Assert.Null(AckOf(state));

            Assert.True(state.Apply(Snapshots.At(12, hp: 800, x: 5).DeltaFrom(first)));
            Assert.True(state.Newest!.IsFull);
            Assert.Equal((12, 6, 800, 5), (state.Newest.Tick, state.Newest.Heroes.Count, state.Newest.Heroes[3].Hp, state.Newest.Heroes[3].Position.X));
            Assert.Null(AckOf(state));

            // It builds on one that never came. Nothing changes, and the client asks.
            var lost = Snapshots.At(14, hp: 700);
            Assert.False(state.Apply(Snapshots.At(16, hp: 600).DeltaFrom(lost)));
            Assert.Equal(12, state.Newest.Tick);
            Assert.Equal(SnapshotAckMessage.NeedsFull, AckOf(state));

            // It comes late after all. Too old to show, good enough to build on.
            Assert.True(state.Apply(Snapshots.At(18, hp: 500).DeltaFrom(first)));
            Assert.Null(AckOf(state));
            Assert.False(state.Apply(lost));
            Assert.Equal(14, AckOf(state));
            // The server still builds on the old one, so it has not heard.
            Assert.True(state.Apply(Snapshots.At(20, hp: 400).DeltaFrom(first)));
            Assert.Equal(14, AckOf(state));
            Assert.True(state.Apply(Snapshots.At(22, hp: 300).DeltaFrom(lost)));
            Assert.Null(AckOf(state));
            // One that was overtaken is dropped, and is no reason to ask for anything.
            Assert.False(state.Apply(Snapshots.At(21, hp: 1).DeltaFrom(first)));
            Assert.Null(AckOf(state));
            Assert.Equal(300, state.Newest.Heroes[3].Hp);
        }

        [Fact]
        public void Only_the_first_result_of_this_match_counts()
        {
            var state = new ClientState(MatchId);
            Assert.False(state.Apply(new FinishMessage(MatchId + 1, MatchOutcome.RedWins, FinishReason.HeroDefeated, 5, 1)));
            Assert.Null(state.Result);
            Assert.True(state.Apply(new FinishMessage(MatchId, MatchOutcome.BlueWins, FinishReason.HeroDefeated, 9, 1)));
            Assert.False(state.Apply(new FinishMessage(MatchId, MatchOutcome.RedWins, FinishReason.HeroDefeated, 9, 1)));
            Assert.Equal(MatchOutcome.BlueWins, state.Result!.Outcome);
        }
    }
}
