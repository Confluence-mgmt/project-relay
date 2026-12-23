#if RELAY_DEV
using System;
using System.Diagnostics;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Relay.Client;
using Relay.Client.Rooms;
using Relay.Protocol;
using Relay.Service;
using Relay.Sim;

namespace Relay.Steam.Server
{
    /// <summary>
    /// One small evening with Steam: a player signs in at the room service with his ticket, opens a room, and plays a short match against bots over Steam's network.
    /// The tests run it with a pretended Steam, and <c>relay-steam try</c> on the PC with the real one.
    /// </summary>
    internal static class Trial
    {
        /// <summary>The room service with Steam, until <paramref name="isDone"/>.</summary>
        /// <param name="tickets">Of the service's own Steam.</param>
        /// <param name="start">Starts it, with match servers that listen over Steam.</param>
        /// <param name="isReady">Told once, when somebody can come.</param>
        /// <param name="ticks">Length of a match.</param>
        public static async Task HostAsync(ISteamTickets tickets, Func<ServiceSettings, IIdentityCheck, Task<ServiceHost>> start, Action<Uri> isReady, int ticks, Func<Task> isDone, CancellationToken stop)
        {
            await UntilAsync(() => { tickets.Pump(); return tickets.IsReady; }, 30, "the server to log on to Steam", stop);
            using var identity = new SteamIdentity(tickets);
            await using var rooms = await start(new ServiceSettings { TickLimit = ticks, Bots = "beginner" }, identity);
            isReady(rooms.Address);
            await isDone().WaitAsync(stop);
        }

        /// <returns>Whether all went as it should.</returns>
        public static async Task<bool> PlayAsync(ISteamNetwork network, ISteamUser user, Uri rooms, Action<string> say, Func<uint, int>? pingOf, CancellationToken stop)
        {
            bool isFine = true;
            void Check(bool isRight, string what)
            {
                say($"{(isRight ? "PASS" : "FAIL")} {what}");
                isFine &= isRight;
            }

            // Who he is.
            using var proof = new SteamProof(user);
            string last = "";
            using var client = new RoomClient(rooms, async () => last = await proof.GetAsync());
            var clock = Stopwatch.StartNew();
            async Task Until(Func<bool> isSo, int seconds, string what) => await UntilAsync(() =>
            {
                proof.Update(clock.ElapsedMilliseconds);
                client.Update(clock.ElapsedMilliseconds);
                return isSo();
            }, seconds, what, stop);
            var room = client.Open();
            await Until(() => room.IsDone || client.Status == RoomClientStatus.Refused, 40, "the sign-in");
            Check(room.Outcome == RoomOutcome.Done, $"signed in with a Steam ticket and opened a room ({client.Status} {client.Problem} {client.LastFault})");
            if (room.Outcome == RoomOutcome.Done) Check(client.NameOf(client.Room!.Seats[client.Room.YourSeat].Guest) == PlayerName.Clean(user.Name), "the room shows his Steam name");
            Check(await SignInAsync(last) == HttpStatusCode.Unauthorized, "the same ticket a second time is refused");
            Check(await SignInAsync(Spoilt(last)) == HttpStatusCode.Unauthorized, "a changed ticket is refused");

            if (client.Room == null) return false;

            // The match. A changed or used ticket above does not end his session.
            foreach (var (action, hero) in new (RoomAction, string?)[] { (RoomAction.FillWithBots, null), (RoomAction.StartCheck, null), (RoomAction.LockHero, "kite") })
            {
                var press = client.Do(action, hero: hero);
                await Until(() => press.IsDone, 20, $"{action}");
                if (press.Outcome != RoomOutcome.Done) say($"  {action}: {press.Outcome} {press.Problem}");
            }
            await Until(() => client.Room?.MatchId != null, 20, "a match");
            var asked = client.AskForSeat(client.Room!.MatchId!.Value);
            await Until(() => asked.IsDone, 95, "the match server");
            Check(asked.Seat?.SteamId > 0, $"the match server has the Steam number {asked.Seat?.SteamId} ({asked.Problem}, {client.Room?.Phase} {client.Room?.Note})");
            if (asked.Seat is not { SteamId: > 0 } seat) return false;
            using var hub = new SteamHub(network);
            var channel = hub.Connect(seat.SteamId, seat.Port);
            var match = new MatchClient(channel, seat.MatchId, seat.Seat, seat.Token, null);
            long began = clock.ElapsedMilliseconds;
            await Until(() => { match.Update(clock.ElapsedMilliseconds); return match.Status is ClientStatus.Playing or ClientStatus.Refused or ClientStatus.Disconnected or ClientStatus.Finished; }, 60, "the match");
            Check(match.Status == ClientStatus.Playing, $"in the match over Steam's network after {clock.ElapsedMilliseconds - began} ms ({match.Status} {match.State.JoinRefusal} {channel.State} {channel.CloseReason})");
            if (match.Status != ClientStatus.Playing) return false;
            long nextMove = 0, silentSince = clock.ElapsedMilliseconds, longest = 0;
            int tick = 0, seen = 0, worst = 0;
            await Until(() =>
            {
                long now = clock.ElapsedMilliseconds;
                match.Update(now);
                if (match.State.Newest is { } newest && newest.Tick > tick)
                {
                    (tick, longest, silentSince) = (newest.Tick, Math.Max(longest, now - silentSince), now);
                    seen++;
                }
                if (now >= nextMove && match.Status == ClientStatus.Playing)
                {
                    match.Move(new Vec2(now / 1000 % 2 == 0 ? 3000 : -3000, 0));
                    nextMove = now + 500;
                    worst = Math.Max(worst, pingOf?.Invoke(channel.Line) ?? 0);
                }
                return match.Status is ClientStatus.Finished or ClientStatus.Disconnected;
            }, 180, "the end of the match");
            Check(match.Status == ClientStatus.Finished, $"the match came to its end ({match.State.Result?.Outcome}), {seen} pictures up to tick {tick}, longest pause {longest} ms, worst ping {worst} ms");
            // The match server tells the players and the service at the same moment, so he can be faster than the service.
            var result = client.AskForResult(seat.MatchId);
            await Until(() =>
            {
                match.Update(clock.ElapsedMilliseconds);
                if (result.IsDone && result.Outcome == null && result.Problem == RoomProblem.None) result = client.AskForResult(seat.MatchId);
                return result.IsDone;
            }, 20, "the result");
            Check(result.Outcome != null && result.Outcome != MatchOutcome.Void, $"the service has the result ({result.Outcome} {result.Problem})");
            match.Close();
            await Until(() => { match.Update(clock.ElapsedMilliseconds); return channel.State == ChannelState.Closed; }, 10, "the goodbye");
            channel.Dispose();
            return isFine;

            async Task<HttpStatusCode> SignInAsync(string text)
            {
                using var http = new HttpClient(new HttpClientHandler { UseProxy = false }) { BaseAddress = rooms, Timeout = TimeSpan.FromSeconds(20) };
                string body = $"{{\"proof\":\"{text}\",\"protocol\":{MessageCodec.ProtocolVersion},\"build\":{GameVersion.Build},\"rules\":\"{GameVersion.RulesHash:x16}\"}}";
                using var answer = await http.PostAsync("/v1/sessions", new StringContent(body, Encoding.UTF8, "application/json"), stop);
                return answer.StatusCode;
            }
        }

        /// <summary>One byte in the middle of the ticket is another one.</summary>
        private static string Spoilt(string proof)
        {
            if (!SteamProofText.TryRead(proof, out ulong id, out byte[] ticket, out string name)) return "";
            ticket[ticket.Length / 2] ^= 1;
            return SteamProofText.Write(id, ticket, name);
        }

        private static async Task UntilAsync(Func<bool> isSo, int seconds, string what, CancellationToken stop)
        {
            for (var clock = Stopwatch.StartNew(); !isSo(); await Task.Delay(5, stop))
                if (clock.Elapsed.TotalSeconds > seconds) throw new TimeoutException($"Waited {seconds} s in vain for {what}.");
        }
    }
}
#endif
