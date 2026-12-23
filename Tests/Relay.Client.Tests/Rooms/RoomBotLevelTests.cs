using Relay.Client.Rooms;

namespace Relay.Client.Tests.Rooms
{
    public class RoomBotLevelTests
    {
        /// <summary>From the button to the bots of a real match server: with a friend, and alone for practice.</summary>
        [Theory]
        [InlineData("strong", true)]
        [InlineData("regular", false)]
        public async Task The_match_gets_it(string level, bool hasFriend)
        {
            await using var place = await Place.OpenAsync(); // itself it has beginners
            using var mia = new Friend(place.Address, "Mia");
            using var tom = new Friend(place.Address, "Tom");
            var all = hasFriend ? new[] { mia, tom } : new[] { mia };
            await mia.DoneAsync(mia.Client.Open());
            Assert.Equal("beginner", mia.Room.BotLevel);
            if (hasFriend)
            {
                await tom.DoneAsync(tom.Client.Join(mia.Room.Code));
                Assert.Equal(RoomOutcome.OnlyTheLeader, await SetAsync(tom, "regular"));
            }
            Assert.Equal(RoomOutcome.NoSuchBotLevel, await SetAsync(mia, "unfair"));
            Assert.Equal(RoomOutcome.Done, await SetAsync(mia, level));
            await Friend.UntilAsync(all, () => all.All(f => f.Room.BotLevel == level), "that everybody sees it");

            Assert.Equal(RoomOutcome.Done, await mia.DoAsync(RoomAction.FillWithBots));
            Assert.Equal(RoomOutcome.Done, await mia.DoAsync(RoomAction.StartCheck));
            if (hasFriend)
            {
                await tom.UntilAsync(() => tom.Room.Phase == RoomPhase.ReadyCheck, "the question");
                Assert.Equal(RoomOutcome.Done, await tom.DoAsync(RoomAction.Accept));
            }
            await Friend.UntilAsync(all, () => all.All(f => f.Room.Phase == RoomPhase.Picking), "the picks");
            string[] heroes = { "braum", "kite" };
            for (int i = 0; i < all.Length; i++) Assert.Equal(RoomOutcome.Done, await all[i].DoAsync(RoomAction.LockHero, hero: heroes[i]));
            await Friend.UntilAsync(all, () => all.All(f => f.Room.MatchId != null), "the match");
            foreach (var friend in all) friend.Enter((await friend.DoneAsync(friend.Client.AskForSeat(friend.Room.MatchId!.Value))).Seat!);
            string[] Bots() => place.Log.Where(l => l.Contains(" bot plays ")).ToArray();
            await Friend.UntilAsync(all, () => Bots().Length >= 6 - all.Length, "the bots");
            Assert.All(Bots(), line => Assert.Contains($"A {level} bot plays ", line));
        }

        private static async Task<RoomOutcome?> SetAsync(Friend friend, string level) => (await friend.DoneAsync(friend.Client.Do(RoomAction.SetBotLevel, botLevel: level))).Outcome;
    }
}
