using System.Net;
using Relay.Rooms;
using Xunit.Abstractions;
namespace Relay.Service.Tests
{
    public class Probe143(ITestOutputHelper o)
    {
        static string Body(Friend f, long rev, string rest) => $"{{\"id\":\"{Guid.NewGuid()}\",\"expects\":{rev},\"action\":\"SetBotLevel\"{rest}}}";
        [Fact]
        public async Task P1_Hostile()
        {
            await using var place = await Place.OpenAsync(new ServiceSettings { PlayerRate = (500, 500) }, new HandServers()); var f = await place.RoomAsync("Mia", "Bad"); long rev = (await f[0].SeeAsync()).Revision;
            foreach (var (n, rest) in new[] { ("1500 letters", $",\"botLevel\":\"{new string('x', 1500)}\""), ("3 KB", $",\"botLevel\":\"{new string('x', 3000)}\""), ("true", ",\"botLevel\":true"), ("twice", ",\"botLevel\":\"strong\",\"botLevel\":\"unfair\""), ("NUL", ",\"botLevel\":\"strong\\u0000\""), ("half a pair", ",\"botLevel\":\"\\ud800\""), ("exact", ",\"botLevel\":\"exact\""), ("wrong case name", ",\"BotLevel\":\"unfair\""), ("extra field", ",\"botLevel\":\"strong\",\"x\":1") })
            { var a = await f[0].SendAsync(HttpMethod.Post, "/v1/room/action", Body(f[0], rev, rest)); string t = await a.Content.ReadAsStringAsync(); o.WriteLine($"{n}: {(int)a.StatusCode} {t[..Math.Min(60, t.Length)]} level {(await f[0].SeeAsync()).BotLevel}"); }
            var b = await f[1].SendAsync(HttpMethod.Post, "/v1/room/action", Body(f[1], rev, ",\"botLevel\":\"strong\"")); o.WriteLine("Bad: " + (await b.Content.ReadAsStringAsync())[..40]);
            var id = Guid.NewGuid(); foreach (string l in new[] { "beginner", "strong", "beginner" }) o.WriteLine($"same id, {l}: {(await Friend.ReadAsync<RoomReply>(await f[0].SendAsync(HttpMethod.Post, "/v1/room/action", new RoomRequest(id, rev, RoomAction.SetBotLevel, BotLevel: l)))).Outcome}");
            o.WriteLine("log: " + place.AllLog);
        }
        [Fact] // the leader flips it as fast as he can; does the friend still get his presses through
        public async Task P2_Flood()
        {
            await using var place = await Place.OpenAsync(null, new HandServers()); var f = await place.RoomAsync("Bad", "Mia"); bool stop = false; int done = 0, busy = 0;
            var flood = Task.Run(async () => { int i = 0; while (!stop) { var a = await f[0].SendAsync(HttpMethod.Post, "/v1/room/action", Body(f[0], 1000000 + i % 1, $",\"botLevel\":\"{(i++ % 2 == 0 ? "strong" : "beginner")}\"")); if (a.StatusCode == HttpStatusCode.TooManyRequests) busy++; else if ((await a.Content.ReadAsStringAsync()).Contains("\"Done\"")) done++; } });
            var outcomes = new List<string>(); for (int i = 0; i < 6; i++) { outcomes.Add((await f[1].DoAsync(RoomAction.TakeSeat, seat: 1 + (i + 1) % 5)).ToString()); await Task.Delay(1050); }
            stop = true; await flood; o.WriteLine($"flips {done}, refused as too many {busy}; Mia's moves: {string.Join(", ", outcomes)}; revision {(await f[1].SeeAsync()).Revision}; log lines {place.Log.Count}");
        }
        [Fact] // lead passes to somebody else while he sleeps; then the old one presses
        public async Task P3_Lead()
        {
            var time = new HandTime(); var servers = new HandServers(); await using var place = await Place.OpenAsync(new ServiceSettings { PlayerRate = (500, 500) }, servers, time); var f = await place.RoomAsync("Old", "New"); long rev = (await f[0].SeeAsync()).Revision;
            async Task<string> Set(Friend x, string l, long? r = null) => (await Friend.ReadAsync<RoomReply>(await x.SendAsync(HttpMethod.Post, "/v1/room/action", new RoomRequest(Guid.NewGuid(), r ?? (await x.SeeAsync()).Revision, RoomAction.SetBotLevel, BotLevel: l)))).Outcome.ToString();
            o.WriteLine($"old sets strong: {await Set(f[0], "strong")}");
            for (int i = 0; i < 13; i++) { time.Pass(10); foreach (var x in f) await x.LookAsync(); }
            o.WriteLine($"leader seat {(await f[1].SeeAsync()).LeaderSeat}, level {(await f[1].SeeAsync()).BotLevel}; new sets beginner: {await Set(f[1], "beginner")}; old is back and sets regular: {await Set(f[0], "regular")}; leader {(await f[1].SeeAsync()).LeaderSeat}; new again: {await Set(f[1], "strong")}");
            o.WriteLine($"old leaves {await f[0].DoAsync(RoomAction.Leave)}, level {(await f[1].SeeAsync()).BotLevel}, new sets with a view from before: {await Set(f[1], "strong", rev)}");
            await f[1].DoAsync(RoomAction.FillWithBots); await f[1].DoAsync(RoomAction.StartCheck); await f[1].DoAsync(RoomAction.LockHero, hero: "kite"); o.WriteLine($"the match gets {(await servers.NumberAsync(1)).Order.Bots}; while loading: {await Set(f[1], "beginner")}");
        }
    }
}
