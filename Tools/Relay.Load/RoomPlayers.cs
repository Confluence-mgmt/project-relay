#if RELAY_DEV
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json.Nodes;
using System.Threading;
using System.Threading.Tasks;
using Relay.Client;
using Relay.Protocol;
using Relay.Server;

namespace Relay.Load
{
    /// <summary>
    /// Friends who come through the room service like real ones (docs/design/SERVICE.md): sign in, one room, picks, a whole match, the result. For trying out the box.
    /// It prints the secrets that it was given, so that a script can see that none of them is in the log of the box.
    /// </summary>
    internal static class RoomPlayers
    {
        public const string Word = "friends";
        private const int FrameMs = 5;

        /// <param name="args">The address of the service, how many people, and maybe how their names begin: the same name twice is the same person.</param>
        public static async Task<int> RunAsync(string[] args)
        {
            var friends = new List<Friend>();
            for (int i = 0; i < int.Parse(args[1], CultureInfo.InvariantCulture); i++) friends.Add(new Friend(new Uri(args[0]), $"{(args.Length > 2 ? args[2] : "Friend")}{i + 1}"));
            foreach (var friend in friends) await friend.SignInAsync();
            string code = Room(await friends[0].PostAsync("/v1/rooms", new JsonObject { ["id"] = Guid.NewGuid() }))["code"]!.GetValue<string>();
            Say($"secret {code}");
            foreach (var friend in friends.Skip(1)) await friend.PostAsync("/v1/rooms/join", new JsonObject { ["id"] = Guid.NewGuid(), ["code"] = code });
            if (friends.Count < 6) await friends[0].DoAsync("fillWithBots");
            await friends[0].DoAsync("startCheck");
            foreach (var friend in friends.Skip(1)) await friend.DoAsync("accept");
            string[] heroes = { "kite", "braum", "jinwoo" };
            foreach (var friend in friends) await friend.DoAsync("lockHero", heroes[Room(await friend.LookAsync())["yourSeat"]!.GetValue<int>() % 3]);

            string match = "";
            while (match == "")
            {
                match = Room(await friends[0].LookAsync())["matchId"]?.ToString() ?? "";
                await Task.Delay(300);
            }
            foreach (var friend in friends) await friend.EnterAsync(match);
            Say($"in the match {match}");

            using var over = new CancellationTokenSource();
            var watching = friends.Select(f => f.WatchAsync(over.Token)).ToArray();
            var clock = Stopwatch.StartNew();
            while (friends.Any(f => f.Player!.Client.Status < ClientStatus.Finished))
            {
                foreach (var friend in friends) friend.Player!.Update(clock.ElapsedMilliseconds);
                await Task.Delay(FrameMs);
            }
            Say($"after {clock.Elapsed.TotalSeconds:0} s: {string.Join(", ", friends.Select(f => $"{f.Player!.Client.Status} {f.Player.Client.State.Result?.Outcome}"))}");
            var ends = new List<string>();
            foreach (var friend in friends) ends.Add((await friend.GetAsync($"/v1/matches/{match}/result"))["outcome"]?.ToString() ?? "none");
            over.Cancel();
            await Task.WhenAll(watching);
            Say($"the service says: {string.Join(", ", ends)}");
            bool isGood = friends.All(f => f.Player!.Client.Status == ClientStatus.Finished && !IsVoid(f.Player.Client.State.Result!.Outcome.ToString())) && ends.All(e => !IsVoid(e) && e != "none");
            return isGood ? 0 : 1;
        }

        private static bool IsVoid(string outcome) => string.Equals(outcome, nameof(MatchOutcome.Void), StringComparison.OrdinalIgnoreCase);

        private static JsonNode Room(JsonNode reply) => reply["room"] ?? throw new InvalidOperationException($"No room: {reply}");

        private static void Say(string line) => Console.Out.WriteLine(line);

        private sealed class Friend
        {
            private readonly HttpClient _http;
            private readonly string _name;

            public Friend(Uri address, string name) => (_http, _name) = (new HttpClient { BaseAddress = address, Timeout = TimeSpan.FromSeconds(60) }, name);

            public LoadPlayer? Player { get; private set; }

            public async Task SignInAsync()
            {
                var reply = await PostAsync("/v1/sessions", new JsonObject { ["proof"] = _name, ["protocol"] = MessageCodec.ProtocolVersion, ["build"] = GameVersion.Build, ["rules"] = GameVersion.RulesHash.ToString("x16", CultureInfo.InvariantCulture) });
                string session = reply["session"]!.GetValue<string>();
                Say($"secret {session}");
                _http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", session);
            }

            public Task<JsonNode> LookAsync() => GetAsync("/v1/room");

            public async Task DoAsync(string action, string? hero = null)
            {
                // Somebody else may press in between, or the next part of the room may not have begun. A person would press again too.
                string outcome = "";
                for (int i = 0; i < 40; i++)
                {
                    var press = new JsonObject { ["id"] = Guid.NewGuid(), ["expects"] = Room(await LookAsync())["revision"]!.DeepClone(), ["action"] = action };
                    if (hero != null) press["hero"] = hero;
                    outcome = (await PostAsync("/v1/room/action", press))["outcome"]!.ToString();
                    if (string.Equals(outcome, "done", StringComparison.OrdinalIgnoreCase)) return;
                    await Task.Delay(300);
                }
                throw new InvalidOperationException($"{_name} could not {action}: {outcome}");
            }

            public async Task EnterAsync(string match)
            {
                for (int i = 0; i < 120; i++)
                {
                    var reply = await PostAsync($"/v1/matches/{match}/connect", null);
                    if (!string.Equals(reply["outcome"]!.ToString(), "done", StringComparison.OrdinalIgnoreCase))
                    {
                        await Task.Delay(500);
                        continue;
                    }
                    string token = reply["token"]!.GetValue<string>();
                    Say($"secret {token}");
                    var line = new WithToken(LocalNetwork.Connect(reply["port"]!.GetValue<int>()), Convert.FromHexString(token));
                    Player = new LoadPlayer(new MatchClient(line, ulong.Parse(match, CultureInfo.InvariantCulture), reply["seat"]!.GetValue<int>()), 1);
                    return;
                }
                throw new InvalidOperationException("The match server never got ready.");
            }

            /// <summary>Whoever does not ask for news is gone after a minute.</summary>
            public async Task WatchAsync(CancellationToken over)
            {
                try
                {
                    while (true)
                    {
                        await LookAsync();
                        await Task.Delay(10_000, over);
                    }
                }
                catch (OperationCanceledException) { }
            }

            public async Task<JsonNode> GetAsync(string path) => await ReadAsync(await _http.GetAsync(path));

            public async Task<JsonNode> PostAsync(string path, JsonObject? body) =>
                await ReadAsync(await _http.PostAsync(path, body == null ? null : new StringContent(body.ToJsonString(), Encoding.UTF8, "application/json")));

            private async Task<JsonNode> ReadAsync(HttpResponseMessage answer)
            {
                string text = await answer.Content.ReadAsStringAsync();
                return answer.IsSuccessStatusCode ? JsonNode.Parse(text)! : throw new InvalidOperationException($"{_name}: {(int)answer.StatusCode} {text}");
            }
        }

        /// <summary>The match client of today can only name a seat. This puts the token of the service there.</summary>
        private sealed class WithToken : IChannel
        {
            private readonly IChannel _line;
            private readonly byte[] _token, _buffer = new byte[MessageCodec.MaxMessageBytes];

            public WithToken(IChannel line, byte[] token) => (_line, _token) = (line, token);

            public ChannelState State => _line.State;
            public ChannelCloseReason CloseReason => _line.CloseReason;
            public void Poll(long nowMs) => _line.Poll(nowMs);
            public bool TryReceive(out ChannelMessage message) => _line.TryReceive(out message);
            public void Close() => _line.Close();
            public void Dispose() => _line.Dispose();

            public ChannelSendResult Send(ChannelLane lane, ReadOnlySpan<byte> message)
            {
                if (MessageCodec.Decode(message, MessageSender.Client, out var decoded) != MessageRefusal.None || !(decoded is JoinMessage join)) return _line.Send(lane, message);
                if (MessageCodec.Encode(new JoinMessage(join.Build, join.RulesHash, join.MatchId, _token), _buffer, out int length) != MessageRefusal.None) return ChannelSendResult.QueueFull;
                return _line.Send(lane, _buffer.AsSpan(0, length));
            }
        }
    }
}
#endif
