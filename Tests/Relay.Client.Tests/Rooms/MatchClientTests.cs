using Relay.Client.Rooms;
using Relay.Protocol;

namespace Relay.Client.Tests.Rooms
{
    public class MatchClientTests
    {
        /// <summary>In with a token, out by a lost line, and back with a new one. The old one opens nothing.</summary>
        [Fact]
        public async Task Token()
        {
            await using var place = await Place.OpenAsync(new Relay.Service.ServiceSettings { Bots = "beginner" });
            using var mia = new Friend(place.Address, "Mia");
            await mia.DoneAsync(mia.Client.Open());
            Assert.Equal(RoomOutcome.Done, await mia.DoAsync(RoomAction.TakeSeat, seat: 4));
            Assert.Equal(RoomOutcome.Done, await mia.DoAsync(RoomAction.FillWithBots));
            Assert.Equal(RoomOutcome.Done, await mia.DoAsync(RoomAction.StartCheck));
            Assert.Equal(RoomOutcome.Done, await mia.DoAsync(RoomAction.LockHero, hero: "braum"));
            ulong match = mia.Room.MatchId!.Value;
            var first = (await mia.DoneAsync(mia.Client.AskForSeat(match))).Seat!;
            mia.Enter(first);
            await mia.UntilAsync(() => mia.Match!.State.Newest?.Tick > 5 && mia.Room.Phase == RoomPhase.Playing, "the match");
            Assert.Equal((4, 4), (mia.Match!.Seat, first.Seat));

            mia.Channel!.Dispose();
            await mia.UntilAsync(() => mia.Match.Status == ClientStatus.Disconnected, "the loss");
            mia.Enter(first);
            await mia.UntilAsync(() => mia.Match.Status == ClientStatus.Refused, "that the old one is worth nothing");
            Assert.Equal(RoomPhase.Playing, mia.Room.Phase);

            var second = (await mia.DoneAsync(mia.Client.AskForSeat(match))).Seat!;
            Assert.False(first.Token.Span.SequenceEqual(second.Token.Span));
            mia.Enter(second);
            await mia.UntilAsync(() => mia.Match.State.Newest?.Tick > 5, "the way back");
            Assert.Equal(4, mia.Match.Seat);
        }

        [Fact]
        public void It_sends_the_token_once_and_no_name()
        {
            var channel = new FakeChannel();
            byte[] token = Enumerable.Range(1, 32).Select(i => (byte)i).ToArray();
            var client = new MatchClient(channel, 7, 3, token, null);
            for (int now = 0; now < 500; now += 10) client.Update(now);
            var join = Assert.IsType<JoinMessage>(FakeChannel.Read(Assert.Single(channel.Sent).Bytes));
            Assert.Equal((7UL, ""), (join.MatchId, join.Name));
            Assert.Equal(token, join.Token.ToArray());
            Assert.Throws<ArgumentException>(() => new MatchClient(channel, 7, 0, ReadOnlyMemory<byte>.Empty, null));
            Assert.Throws<ArgumentException>(() => new MatchClient(channel, 7, 0, new byte[JoinMessage.MaxTokenBytes + 1], null));
            Assert.Throws<ArgumentOutOfRangeException>(() => new MatchClient(channel, 7, 6, token, null));
        }
    }
}
