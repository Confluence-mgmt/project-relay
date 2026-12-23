using System.Diagnostics;
using System.Net;
using System.Text;
using Relay.Client.Rooms;
using Xunit.Abstractions;
namespace Relay.Client.Tests.Rooms
{
    public class Probe143c(ITestOutputHelper o)
    {
        [Theory] [InlineData("calm")] [InlineData("level")] [InlineData("bots")] // "bots": the same flood with buttons that were there before
        public async Task C2_Flood(string how)
        {
            await using var place = await Place.OpenAsync(); using var bad = new Friend(place.Address, "Bad"); using var mia = new Friend(place.Address, "Mia");
            await bad.DoneAsync(bad.Client.Open()); await mia.DoneAsync(mia.Client.Join(bad.Room.Code)); string session = System.Text.Json.JsonDocument.Parse(bad.Wire.Received.First(r => r.Contains("\"session\""))).RootElement.GetProperty("session").GetString()!;
            bool stop = false; int done = 0, busy = 0, other = 0; string odd = "";
            var flood = Task.Run(async () =>
            {
                using var http = new HttpClient { BaseAddress = place.Address }; http.DefaultRequestHeaders.Authorization = new("Bearer", session); long rev = bad.Room.Revision; int i = 0;
                while (!stop && how != "calm")
                {
                    string act = how == "level" ? $"\"SetBotLevel\",\"botLevel\":\"{(i++ % 2 == 0 ? "strong" : "regular")}\"" : i++ % 2 == 0 ? "\"AddBot\",\"seat\":5" : "\"ClearSeat\",\"seat\":5";
                    using var a = await http.PostAsync("/v1/room/action", new StringContent($"{{\"id\":\"{Guid.NewGuid()}\",\"expects\":{rev},\"action\":{act}}}", Encoding.UTF8, "application/json")); string t = await a.Content.ReadAsStringAsync();
                    if (a.StatusCode == HttpStatusCode.TooManyRequests) { busy++; await Task.Delay(20); continue; }
                    rev = System.Text.Json.JsonDocument.Parse(t).RootElement.GetProperty("room").GetProperty("revision").GetInt64(); if (t.Contains("\"Done\"")) done++; else { other++; odd = t[..40]; }
                }
            });
            var took = new List<long>(); var outcomes = new List<string>(); int sent = mia.Wire.Sent.Count; int lost = 0; var all = Stopwatch.StartNew();
            for (int i = 0; i < 8; i++) { var w = Stopwatch.StartNew(); var p = await mia.DoneAsync(mia.Client.Do(RoomAction.TakeSeat, seat: 1 + (i + 1) % 4)); took.Add(w.ElapsedMilliseconds); outcomes.Add($"{p.Outcome}{(p.Problem == RoomProblem.None ? "" : p.Problem)}"); var until = Stopwatch.StartNew(); while (until.ElapsedMilliseconds < 1100) { await mia.UntilAsync(() => true, ""); if (mia.Client.Status != RoomClientStatus.Online) lost++; await Task.Delay(5); } }
            stop = true; await flood; o.WriteLine($"{how}: {done} changes in {all.Elapsed.TotalSeconds:0} s, {busy} refused as too many, {other} other {odd}; Mia's moves {string.Join(",", outcomes)} in {string.Join(",", took)} ms; her requests {(mia.Wire.Sent.Count - sent) / all.Elapsed.TotalSeconds:0.0} a second; frames not online {lost}; log lines {place.Log.Count}");
        }
    }
}
