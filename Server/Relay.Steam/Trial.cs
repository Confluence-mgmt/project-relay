#if RELAY_DEV
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Relay.Client;
using Relay.Client.Rooms;
using Relay.Content;
using Relay.Protocol;
using Relay.Server;
using Relay.Service;
using Relay.Sim;

namespace Relay.Steam.Server
{
    /// <summary>
    /// One small evening with Steam: a server and a player, each with its own Steam. He signs in at the room service with his ticket and plays a short match against bots over Steam's network.
    /// The tests run it with a pretended Steam, and <c>relay-steam try</c> on the PC with the real one.
    /// </summary>
    internal static class Trial
    {
        public const int Port = 7;
        private const ulong Match = 132;

        /// <summary>What the player has to know: where the rooms are, and the Steam number of the server.</summary>
        public sealed record Way(Uri Rooms, ulong Server);

        /// <summary>Until the match is over, or nobody has come.</summary>
        /// <param name="isReady">Told once, when somebody can come.</param>
        public static async Task<bool> HostAsync(ISteamNetwork network, ISteamTickets tickets, Action<Way> isReady, Action<string> say, int ticks, CancellationToken stop)
        {
            await UntilAsync(() => { network.Pump(); return network.Me != 0; }, 30, "the server to log on to Steam", stop);
            using var identity = new SteamIdentity(tickets);
            await using var rooms = await ServiceHost.StartAsync(new ServiceSettings(), identity, say);
            using var hub = new SteamHub(network);
            hub.Listen(Port);
            var host = new MatchHost(new MatchSettings
            {
                MatchId = Match, Seed = 1, StartPlayers = 1, TickLimit = ticks, Bots = BotSkill.Find("beginner"), Map = MatchMaps.FullCrossroads, Heroes = HeroPicks.Of(HeroPicks.Usual),
            }, say);
            isReady(new Way(rooms.Address, network.Me));
            var clock = Stopwatch.StartNew();
            while (host.State != HostState.Done && clock.Elapsed < TimeSpan.FromSeconds(120 + ticks / Simulation.TicksPerSecond))
            {
                stop.ThrowIfCancellationRequested();
                hub.Pump();
                while (hub.TryAccept(out var channel))
                {
                    say($"player {channel.Other} is connected over Steam");
                    host.Add(channel);
                }
                host.Advance(clock.ElapsedMilliseconds);
                await Task.Delay(1, stop);
            }
            say($"match: {host.State}, {host.Result?.Outcome} on tick {host.World.Tick}");
            // The player still wants to try his old ticket again.
            for (int i = 0; i < 150; i++, await Task.Delay(20, stop)) hub.Pump();
            return host.Result != null;
        }

        /// <returns>Whether all went as it should.</returns>
        public static async Task<bool> PlayAsync(ISteamNetwork network, ISteamUser user, Way way, Action<string> say, Func<uint, int>? pingOf, CancellationToken stop)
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
            using var client = new RoomClient(way.Rooms, async () => last = await proof.GetAsync());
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

            // The match.
            using var hub = new SteamHub(network);
            var channel = hub.Connect(way.Server, Port);
            var match = new MatchClient(channel, Match, 0, null, user.Name);
            await Until(() => { match.Update(clock.ElapsedMilliseconds); return match.Status is ClientStatus.Playing or ClientStatus.Refused or ClientStatus.Disconnected or ClientStatus.Finished; }, 60, "the match");
            Check(match.Status == ClientStatus.Playing, $"in the match over Steam's network after {clock.ElapsedMilliseconds} ms ({match.Status} {channel.State} {channel.CloseReason})");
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
            match.Close();
            await Until(() => { match.Update(clock.ElapsedMilliseconds); return channel.State == ChannelState.Closed; }, 10, "the goodbye");
            channel.Dispose();
            return isFine;

            async Task<HttpStatusCode> SignInAsync(string text)
            {
                using var http = new HttpClient(new HttpClientHandler { UseProxy = false }) { BaseAddress = way.Rooms, Timeout = TimeSpan.FromSeconds(20) };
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
