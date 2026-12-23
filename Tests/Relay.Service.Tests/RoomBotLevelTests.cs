using System.Net;
using Relay.Rooms;

namespace Relay.Service.Tests
{
    public class RoomBotLevelTests
    {
        /// <summary>Its requests have no such field and no such action. It plays with what the service was started with.</summary>
        [Fact]
        public async Task An_older_client_gets_the_level_of_the_service()
        {
            var servers = new HandServers();
            await using var place = await Place.OpenAsync(new ServiceSettings { Bots = "beginner" }, servers);
            var mia = (await place.RoomAsync("Mia"))[0];
            foreach (var action in new[] { "\"FillWithBots\"", "\"StartCheck\"", "\"LockHero\",\"hero\":\"braum\"" })
                Assert.Equal(RoomOutcome.Done, (await SayAsync(mia, action)).Outcome);
            Assert.Equal("beginner", (await servers.NumberAsync(1)).Order.Bots);
            Assert.Equal("beginner", (await mia.SeeAsync()).BotLevel);
        }

        [Fact]
        public async Task What_is_no_level_is_refused_and_changes_nothing()
        {
            await using var place = await Place.OpenAsync(null, new HandServers());
            var mia = (await place.RoomAsync("Mia"))[0];
            foreach (string level in new[] { "", ",\"botLevel\":null", ",\"botLevel\":\"unfair\"" })
                Assert.Equal(RoomOutcome.NoSuchBotLevel, (await SayAsync(mia, "\"SetBotLevel\"" + level)).Outcome);
            foreach (string level in new[] { "1", "[]", "{}" })
                Assert.Equal(HttpStatusCode.BadRequest, (await PostAsync(mia, $"\"SetBotLevel\",\"botLevel\":{level}")).StatusCode);
            Assert.Equal("regular", (await mia.SeeAsync()).BotLevel);
            Assert.Equal(RoomOutcome.Done, (await SayAsync(mia, "\"SetBotLevel\",\"botLevel\":\"strong\"")).Outcome);
            Assert.Equal("strong", (await mia.SeeAsync()).BotLevel);
        }

        /// <summary>A room must never promise a level that a match server does not know.</summary>
        [Fact]
        public void Every_level_can_be_played()
        {
            Assert.All(new ServiceSettings().Rooms.BotLevels, level => Assert.NotNull(Relay.Sim.BotSkill.Find(level)));
            Assert.Equal(new[] { "beginner", "regular", "strong" }, new ServiceSettings().Rooms.BotLevels.Intersect(new[] { "beginner", "regular", "strong" }));
        }

        private static async Task<HttpResponseMessage> PostAsync(Friend friend, string action) => await friend.SendAsync(HttpMethod.Post, "/v1/room/action",
            $"{{\"id\":\"{Guid.NewGuid()}\",\"expects\":{(await friend.SeeAsync()).Revision},\"action\":{action}}}");

        private static async Task<RoomReply> SayAsync(Friend friend, string action) => await Friend.ReadAsync<RoomReply>(await PostAsync(friend, action));
    }
}
