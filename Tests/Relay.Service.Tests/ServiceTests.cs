using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using System.Text;
using Relay.Client;
using Relay.DevNet;
using Relay.Protocol;
using Relay.Rooms;

namespace Relay.Service.Tests
{
    public class ServiceTests
    {
        private static readonly string[] Six = { "Mia", "Tom", "Ali", "Eva", "Ben", "Ida" };

        /// <summary>From the open room to the picked heroes.</summary>
        private static async Task<ulong> PickAsync(Friend[] friends)
        {
            Assert.Equal(RoomOutcome.Done, await friends[0].DoAsync(RoomAction.StartCheck));
            foreach (var friend in friends[1..]) Assert.Equal(RoomOutcome.Done, await friend.DoAsync(RoomAction.Accept));
            foreach (var friend in friends)
            {
                var room = await friend.UntilAsync(RoomPhase.Picking);
                Assert.Equal(RoomOutcome.Done, await friend.DoAsync(RoomAction.LockHero, hero: new[] { "kite", "braum", "jinwoo" }[room.YourSeat % 3]));
            }
            var loading = await friends[0].UntilAsync(r => r.Phase is RoomPhase.Loading or RoomPhase.Playing);
            return loading.MatchId!.Value;
        }

        /// <summary>A room for one person and five bots, up to the start of the match server.</summary>
        private static async Task<(Friend Mia, ulong Match, HandServer Server)> AloneAsync(Place place, HandServers servers, string name = "Mia")
        {
            var mia = (await place.RoomAsync(name))[0];
            Assert.Equal(RoomOutcome.Done, await mia.DoAsync(RoomAction.FillWithBots));
            int before = servers.All.Count;
            ulong match = await PickAsync(new[] { mia });
            return (mia, match, await servers.NumberAsync(before + 1));
        }

        /// <summary>Real HTTP, real processes, the real network of a match. Everybody lands in the seat and on the hero that the room showed.</summary>
        [Fact]
        public async Task Six_friends_twice()
        {
            await using var place = await Place.OpenAsync(new ServiceSettings { TickLimit = 90, Bots = "beginner" });
            var friends = await place.RoomAsync(Six);
            var names = (await friends[5].LookAsync()).Names;
            Assert.Equal(Six.Order(), names.Select(n => n.Name).Order());

            ulong first = await PlayOnceAsync(friends);
            // Ida goes home. A bot takes her place, and they play again.
            Assert.Equal(RoomOutcome.Done, await friends[5].DoAsync(RoomAction.Leave));
            var five = friends[..5];
            foreach (var friend in five) Assert.Equal(RoomOutcome.Done, await friend.DoAsync(RoomAction.PlayAgain));
            var open = await five[0].UntilAsync(RoomPhase.Open);
            Assert.Null(open.Winner);
            Assert.Equal(RoomOutcome.Done, await five[0].DoAsync(RoomAction.FillWithBots));
            ulong second = await PlayOnceAsync(five);

            Assert.NotEqual(first, second);
            Assert.Equal(MatchOutcome.Draw, (await five[2].ResultAsync(first)).Outcome);
            // She did not play in the second one, so she is not told.
            Assert.Equal(HttpStatusCode.NotFound, (await friends[5].SendAsync(HttpMethod.Get, $"/v1/matches/{second}/result")).StatusCode);

            // Nothing that would let somebody in is in the log, and no process stays behind.
            string log = place.AllLog;
            foreach (var friend in friends)
            {
                Assert.DoesNotContain(friend.Session, log);
                foreach (string token in friend.Tokens) Assert.DoesNotContain(token, log);
            }
            Assert.DoesNotContain(open.Code, log);
            for (int i = 0; i < 200 && place.Host.Lobby.Counts.Matches > 0; i++) await Task.Delay(100);
            Assert.Equal(0, place.Host.Lobby.Counts.Matches);
        }

        private static async Task<ulong> PlayOnceAsync(Friend[] friends)
        {
            ulong match = await PickAsync(friends);
            foreach (var friend in friends) friend.Enter(await friend.WhenReadyAsync(match));
            Assert.Null((await friends[0].ResultAsync(match)).Outcome);
            await Friend.PlayAsync(friends, () => friends.All(f => f.Match!.Status == ClientStatus.Finished));
            foreach (var friend in friends)
            {
                var room = await friend.UntilAsync(RoomPhase.Results);
                Assert.Equal(room.YourSeat, friend.Match!.Seat);
                Assert.Equal(room.MatchId, match);
                var lineUp = friend.Match.State.LineUp!;
                for (int seat = 0; seat < 6; seat++)
                {
                    Assert.Equal(room.Seats[seat].Hero, lineUp.Seats[seat].Hero.ToString().ToLowerInvariant());
                    if (room.Seats[seat].Kind == SeatKind.Bot) Assert.NotEqual(SeatHolder.Player, lineUp.Seats[seat].Holder);
                }
                // The name is the one of the service, whatever the client says of itself.
                Assert.Equal(friend.Name, lineUp.Seats[room.YourSeat].Name);
                Assert.Equal(MatchOutcome.Draw, (await friend.ResultAsync(match)).Outcome);
            }
            return match;
        }

        /// <summary>Whatever a match server does, everybody is back in an open room or at the results, and the next one starts.</summary>
        [Fact]
        public async Task Broken_match_servers()
        {
            var time = new HandTime();
            var servers = new HandServers();
            await using var place = await Place.OpenAsync(new ServiceSettings { PlayerRate = (500, 500), StartsPerPlayer = 99 }, servers, time);

            // It cannot even be started.
            servers.Starts = _ => false;
            var mia = (await place.RoomAsync("Mia"))[0];
            await mia.DoAsync(RoomAction.FillWithBots);
            await mia.DoAsync(RoomAction.StartCheck);
            await mia.DoAsync(RoomAction.LockHero, hero: "kite");
            Assert.Equal(RoomNote.MatchWasVoid, (await mia.UntilAsync(RoomPhase.Open)).Note);
            servers.Starts = _ => true;

            // It never gets ready.
            var (match, server) = await AgainAsync();
            Assert.Equal(ConnectOutcome.Starting, (await mia.TokenAsync(match)).Outcome);
            time.Pass(29);
            server.Say(new MatchLine(MatchWord.Note, Text: "still making the map")); // that it talks does not make it ready
            place.Host.Lobby.Tick();
            Assert.Equal(RoomPhase.Loading, (await mia.SeeAsync()).Phase);
            time.Pass(1);
            await VoidAsync(match, server);
            // What it says now counts for nothing.
            server.Say(new MatchLine(MatchWord.Ready, Port: 1234));
            server.End(MatchOutcome.BlueWins);
            Assert.Equal(MatchOutcome.Void, (await mia.ResultAsync(match)).Outcome);
            Assert.Null((await mia.SeeAsync()).Winner);

            // It dies while it is starting, then in the middle of the match.
            (match, server) = await AgainAsync();
            server.Die();
            await VoidAsync(match, server);
            (match, server) = await AgainAsync();
            await RunAsync(server);
            server.Die();
            await VoidAsync(match, server);

            // It hangs: the process is there, but says nothing. Its heartbeat is what counts.
            (match, server) = await AgainAsync();
            await RunAsync(server);
            for (int i = 0; i < 5; i++)
            {
                time.Pass(20);
                server.Say(new MatchLine(MatchWord.Beat));
                place.Host.Lobby.Tick();
            }
            Assert.Equal(RoomPhase.Playing, (await mia.SeeAsync()).Phase);
            time.Pass(16);
            place.Host.Lobby.Tick();
            Assert.Contains("nothing heard for 16 s", place.AllLog);
            Assert.Equal(RoomPhase.Playing, (await mia.SeeAsync()).Phase);
            time.Pass(14);
            await VoidAsync(match, server);

            // Its result comes twice, and the second one is another. The first one stays.
            (match, server) = await AgainAsync();
            await RunAsync(server);
            server.End(MatchOutcome.RedWins, 500);
            server.End(MatchOutcome.RedWins, 500);
            Assert.DoesNotContain("INCIDENT", place.AllLog);
            server.End(MatchOutcome.BlueWins, 501);
            Assert.Contains("INCIDENT, a second result", place.AllLog);
            server.Die();
            Assert.Equal((MatchOutcome?)MatchOutcome.RedWins, (await mia.ResultAsync(match)).Outcome);
            var results = await mia.SeeAsync();
            Assert.Equal((RoomPhase.Results, RoomSide.East), (results.Phase, results.Winner!.Value));
            await mia.DoAsync(RoomAction.PlayAgain);

            // A result that makes no sense, and one before anybody has played.
            (match, server) = await AgainAsync();
            await RunAsync(server);
            server.Say(new MatchLine(MatchWord.Ended, Outcome: "17", Reason: "Because"));
            await VoidAsync(match, server);
            (match, server) = await AgainAsync();
            server.End(MatchOutcome.BlueWins);
            await VoidAsync(match, server);

            // It has a result and does not go. After a while it has to.
            (match, server) = await AgainAsync();
            await RunAsync(server);
            server.End(MatchOutcome.Draw);
            Assert.Equal(ConnectOutcome.NoSuchMatch, (await mia.TokenAsync(match)).Outcome);
            Assert.False(server.IsKilled);
            time.Pass(15);
            place.Host.Lobby.Tick();
            await KilledAsync(server);

            async Task<(ulong, HandServer)> AgainAsync()
            {
                int before = servers.All.Count;
                await mia.UntilAsync(RoomPhase.Open);
                ulong id = await PickAsync(new[] { mia });
                return (id, await servers.NumberAsync(before + 1));
            }

            async Task RunAsync(HandServer it)
            {
                it.Say(new MatchLine(MatchWord.Ready, Port: 1234));
                it.Say(new MatchLine(MatchWord.Seated, Seat: 0));
                await mia.UntilAsync(RoomPhase.Playing);
            }

            async Task VoidAsync(ulong id, HandServer it)
            {
                place.Host.Lobby.Tick();
                Assert.Equal(RoomNote.MatchWasVoid, (await mia.UntilAsync(RoomPhase.Open)).Note);
                Assert.Equal(MatchOutcome.Void, (await mia.ResultAsync(id)).Outcome);
                await KilledAsync(it);
            }
        }

        private static async Task KilledAsync(HandServer server)
        {
            for (int i = 0; i < 200 && !server.IsKilled; i++) await Task.Delay(10);
            Assert.True(server.IsKilled, "It runs on and nobody needs it.");
        }

        /// <summary>The same with a real process that somebody kills.</summary>
        [Fact]
        public async Task A_real_match_server_that_is_killed()
        {
            await using var place = await Place.OpenAsync();
            var before = Process.GetProcessesByName("dotnet").Select(p => p.Id).ToHashSet();
            var mia = (await place.RoomAsync("Mia"))[0];
            await mia.DoAsync(RoomAction.FillWithBots);
            ulong match = await PickAsync(new[] { mia });
            mia.Enter(await mia.WhenReadyAsync(match));
            await Friend.PlayAsync(new[] { mia }, () => mia.Match!.State.Newest?.Tick > 5);
            Assert.Equal(RoomPhase.Playing, (await mia.UntilAsync(RoomPhase.Playing)).Phase);
            // Only our own child: the one that speaks as this match.
            foreach (var child in Process.GetProcessesByName("dotnet").Where(p => !before.Contains(p.Id) && IsMatchServer(p))) child.Kill();
            Assert.Equal(RoomNote.MatchWasVoid, (await mia.UntilAsync(RoomPhase.Open, 20)).Note);

            static bool IsMatchServer(Process process)
            {
                try
                {
                    string line = File.ReadAllText($"/proc/{process.Id}/cmdline");
                    return line.Contains("Relay.Service.dll") && File.ReadAllText($"/proc/{process.Id}/stat").Split(' ')[3] == Environment.ProcessId.ToString();
                }
                catch (IOException) { return false; }
            }
        }

        [Fact]
        public async Task Somebody_leaves_before_it_starts_and_its_server_goes()
        {
            var servers = new HandServers();
            await using var place = await Place.OpenAsync(null, servers);
            var (mia, match, server) = await AloneAsync(place, servers);
            Assert.Equal(RoomOutcome.Done, await mia.DoAsync(RoomAction.Leave));
            await KilledAsync(server);
            Assert.Equal(MatchOutcome.Void, (await mia.ResultAsync(match)).Outcome);
        }

        [Fact]
        public async Task More_matches_than_fit_do_not_hurt_the_ones_that_run()
        {
            var servers = new HandServers();
            await using var place = await Place.OpenAsync(new ServiceSettings { MostMatches = 1 }, servers);
            var (mia, _, server) = await AloneAsync(place, servers);
            var tom = (await place.RoomAsync("Tom"))[0];
            await tom.DoAsync(RoomAction.FillWithBots);
            await tom.DoAsync(RoomAction.StartCheck);
            await tom.DoAsync(RoomAction.LockHero, hero: "kite");
            Assert.Equal(RoomNote.MatchWasVoid, (await tom.UntilAsync(RoomPhase.Open)).Note);
            Assert.Equal(RoomPhase.Loading, (await mia.SeeAsync()).Phase);
            Assert.False(server.IsKilled);
        }

        /// <summary>Starting and leaving at once, again and again: soon no process is started for him any more, and for others it is.</summary>
        [Fact]
        public async Task Nobody_can_make_the_service_start_processes_all_the_time()
        {
            var time = new HandTime();
            var servers = new HandServers();
            await using var place = await Place.OpenAsync(new ServiceSettings { PlayerRate = (500, 500), StartsPerPlayer = 3 }, servers, time);
            var bad = (await place.RoomAsync("Bad"))[0];
            for (int i = 0; i < 6; i++)
            {
                if (i > 0) await bad.OpenAsync();
                await bad.DoAsync(RoomAction.FillWithBots);
                await bad.DoAsync(RoomAction.StartCheck);
                await bad.DoAsync(RoomAction.LockHero, hero: "kite");
                await bad.DoAsync(RoomAction.Leave);
            }
            await servers.NumberAsync(3);
            await AloneAsync(place, servers, "Tom");
            Assert.Equal(4, servers.All.Count);
            time.Pass(301);
            await bad.OpenAsync();
            await bad.DoAsync(RoomAction.FillWithBots);
            await PickAsync(new[] { bad });
            await servers.NumberAsync(5);
        }

        /// <summary>Against the real gate and the real match, in a process of its own.</summary>
        [Fact]
        public async Task Tokens()
        {
            await using var place = await Place.OpenAsync(new ServiceSettings { TicketLife = TimeSpan.FromSeconds(3) });
            var friends = await place.RoomAsync("Mia", "Tom");
            var (mia, tom) = (friends[0], friends[1]);
            await mia.DoAsync(RoomAction.FillWithBots);
            ulong match = await PickAsync(friends);

            // Eva is signed in, but it is not her match. She hears the same as for one that never was.
            using var eva = new Friend(place, "Eva");
            await eva.SignInAsync();
            Assert.Equal(ConnectOutcome.NoSuchMatch, (await eva.TokenAsync(match)).Outcome);
            Assert.Equal(ConnectOutcome.NoSuchMatch, (await eva.TokenAsync(match ^ 1)).Outcome);

            // Too late.
            var old = await mia.WhenReadyAsync(match);
            await Task.Delay(3500);
            await RefusedAsync(old);
            // One that he has asked for since makes the one before worthless.
            var replaced = await mia.TokenAsync(match);
            var good = await mia.TokenAsync(match);
            await RefusedAsync(replaced);
            // What the match without a gate would have believed, nothing at all, and a guess.
            foreach (string guess in new[] { "00", "", new string('0', 64) }) await RefusedAsync(good with { Token = guess });

            mia.Enter(good);
            await Friend.PlayAsync(friends, () => mia.Match!.State.Seat != null);
            Assert.Equal(0, mia.Match!.Seat);
            // A second time it is nothing, also while she is in.
            await RefusedAsync(good);
            tom.Enter(await tom.TokenAsync(match));
            await Friend.PlayAsync(friends, () => friends.All(f => f.Match!.Status == ClientStatus.Playing && f.Match.State.Newest!.Tick > 0));
            await RefusedAsync(good);
            Assert.Equal((0, 1), (mia.Match.Seat, tom.Match!.Seat));

            // She starts her game anew. The seat is hers at once, and the connection before is over.
            var first = mia.Match;
            mia.Enter(await mia.TokenAsync(match));
            await Friend.PlayAsync(friends, () => mia.Match!.Status == ClientStatus.Playing);
            Assert.Equal(0, mia.Match!.Seat);
            Assert.Equal(ClientStatus.Playing, tom.Match.Status);
            int seen = first.State.Newest!.Tick;
            await Friend.PlayAsync(friends, () =>
            {
                first.Update(Friend.Clock.ElapsedMilliseconds);
                return mia.Match.State.Newest!.Tick > seen + 30;
            });
            Assert.True(first.State.Newest.Tick <= seen + 4, "the old window still watches");
            foreach (string token in mia.Tokens.Concat(tom.Tokens)) Assert.DoesNotContain(token, place.AllLog);

            // The port of a match is on this machine only and speaks another language than HTTP, so nothing of the service is behind it.
            async Task RefusedAsync(ConnectReply reply)
            {
                using var thief = new Friend(place, "Thief");
                thief.Enter(reply);
                await Friend.PlayAsync(new[] { thief, mia, tom }, () => thief.Match!.Status == ClientStatus.Refused);
                Assert.Equal(JoinRefusal.BadToken, thief.Match!.State.JoinRefusal);
            }
        }

        [Fact]
        public async Task Sessions()
        {
            var time = new HandTime();
            await using var place = await Place.OpenAsync(new ServiceSettings { SessionsPerAddress = 3, StrangerRate = (100, 100), PlayerRate = (200, 200) }, new HandServers(), time);
            using var mia = new Friend(place, "Mia");
            Assert.Equal(HttpStatusCode.Unauthorized, (await mia.SendAsync(HttpMethod.Get, "/v1/room")).StatusCode);
            Assert.Equal(HttpStatusCode.Unauthorized, (await mia.SendAsync(HttpMethod.Post, "/v1/sessions", Friend.Hello(" "))).StatusCode);
            Assert.Equal(HttpStatusCode.Conflict, (await mia.SendAsync(HttpMethod.Post, "/v1/sessions", Friend.Hello("Mia") with { Rules = "0000000000000000" })).StatusCode);
            Assert.Equal(HttpStatusCode.Conflict, (await mia.SendAsync(HttpMethod.Post, "/v1/sessions", Friend.Hello("Mia") with { Build = GameVersion.Build + 1 })).StatusCode);
            await mia.SignInAsync();
            string code = (await mia.OpenAsync()).Room!.Code, old = mia.Session;

            // The same person again is the same player: she is still in her room. The old secret is worth nothing.
            await mia.SignInAsync();
            Assert.Equal(code, (await mia.SeeAsync()).Code);
            using var thief = new Friend(place, "Thief");
            thief.Use(old);
            Assert.Equal(HttpStatusCode.Unauthorized, (await thief.SendAsync(HttpMethod.Get, "/v1/room")).StatusCode);

            // It lives as long as it is used, and then half an hour.
            time.Pass(29 * 60);
            await mia.LookAsync();
            time.Pass(29 * 60);
            await mia.LookAsync();
            time.Pass(30 * 60);
            Assert.Equal(HttpStatusCode.Unauthorized, (await mia.SendAsync(HttpMethod.Get, "/v1/room")).StatusCode);
            // And never more than twelve hours.
            await mia.SignInAsync();
            for (int i = 0; i < 35; i++)
            {
                time.Pass(20 * 60);
                await mia.LookAsync();
            }
            time.Pass(20 * 60);
            Assert.Equal(HttpStatusCode.Unauthorized, (await mia.SendAsync(HttpMethod.Get, "/v1/room")).StatusCode);

            // Whoever makes too many throws out his own, never those of another address.
            await mia.SignInAsync();
            using var many = new Friend(place, "Many", "127.0.0.2");
            for (int i = 0; i < 10; i++) Assert.Equal(HttpStatusCode.OK, (await many.SendAsync(HttpMethod.Post, "/v1/sessions", Friend.Hello($"Many{i}"))).StatusCode);
            Assert.Equal(4, place.Host.Lobby.Counts.Sessions);
            await mia.LookAsync();
        }

        /// <summary>Nothing that somebody sends keeps the others from playing, and nothing makes the service fall over.</summary>
        [Fact]
        public async Task Hostile_clients()
        {
            var servers = new HandServers();
            await using var place = await Place.OpenAsync(new ServiceSettings { ConnectionsPerAddress = 20 }, servers);
            var (mia, match, server) = await AloneAsync(place, servers);
            using var bad = new Friend(place, "Bad", "127.0.0.2");
            await bad.SignInAsync();
            Assert.Equal(RoomGoodbye.None, (await bad.LookAsync()).Goodbye);

            // Things that are no request.
            string id = Guid.NewGuid().ToString();
            foreach (var (path, body, status) in new (string, string, HttpStatusCode)[]
            {
                ("/v1/rooms", "", HttpStatusCode.BadRequest),
                ("/v1/rooms", "{", HttpStatusCode.BadRequest),
                ("/v1/rooms", "null", HttpStatusCode.BadRequest),
                ("/v1/rooms", "{}", HttpStatusCode.BadRequest),
                ("/v1/rooms", "{\"id\":\"7\"}", HttpStatusCode.BadRequest),
                ("/v1/rooms", $"{{\"id\":\"{id}\",\"isLeader\":true}}", HttpStatusCode.BadRequest),
                ("/v1/rooms/join", $"{{\"id\":\"{id}\",\"code\":null}}", HttpStatusCode.BadRequest),
                ("/v1/rooms/join", new string('[', 1500), HttpStatusCode.BadRequest),
                ("/v1/rooms/join", $"{{\"id\":\"{id}\",\"code\":\"{new string('C', 5000)}\"}}", HttpStatusCode.RequestEntityTooLarge),
                ("/v1/room/action", $"{{\"id\":\"{id}\",\"expects\":1,\"action\":3}}", HttpStatusCode.BadRequest),
                ("/v1/room/action", $"{{\"id\":\"{id}\",\"expects\":1,\"action\":\"Win\"}}", HttpStatusCode.BadRequest),
                ("/v1/room/action", $"{{\"id\":\"{id}\",\"expects\":99999999999999999999,\"action\":\"Leave\"}}", HttpStatusCode.BadRequest),
                ("/v1/matches/no/connect", "", HttpStatusCode.BadRequest),
                ("/v1/admin", "{}", HttpStatusCode.NotFound),
            })
            {
                using var answer = await bad.SendAsync(HttpMethod.Post, path, body);
                Assert.True(status == answer.StatusCode, $"{path} {body[..Math.Min(60, body.Length)]}: {answer.StatusCode}");
                Assert.DoesNotContain(" at Relay", await answer.Content.ReadAsStringAsync());
                await Task.Delay(70);
            }
            Assert.Equal(HttpStatusCode.UnsupportedMediaType, (await SendFormAsync(place)).StatusCode);
            using (var elsewhere = await bad.SendAsync(HttpMethod.Get, "/v1/room", null, ("Host", "evil.example"))) Assert.Equal(HttpStatusCode.BadRequest, elsewhere.StatusCode);

            // He knows the number of a match that is not his. He neither gets in nor hears of it.
            Assert.Equal(ConnectOutcome.NoSuchMatch, (await bad.TokenAsync(match)).Outcome);
            Assert.Equal(HttpStatusCode.NotFound, (await bad.SendAsync(HttpMethod.Get, $"/v1/matches/{match}/result")).StatusCode);
            // Guessing codes ends soon.
            RoomOutcome last = default;
            for (int i = 0; i < 11; i++, await Task.Delay(70)) last = (await bad.JoinAsync($"CCCCC{"CDFGHJKMNPQ"[i]}")).Outcome;
            Assert.Equal(RoomOutcome.TooManyTries, last);

            // As fast as he can, signed in and not: he is slowed down, she is not.
            using var stranger = new Friend(place, "Stranger", "127.0.0.3");
            stranger.Use(new string('a', 64));
            var flood = Enumerable.Range(0, 8).Select(i => Task.Run(async () =>
            {
                var seen = new List<HttpStatusCode>();
                // At least a hundred, and on a slow machine until he is told to stop.
                for (int n = 0; n < 100 || n < 2000 && !seen.Contains(HttpStatusCode.TooManyRequests); n++) seen.Add((await (i % 2 == 0 ? bad : stranger).SendAsync(HttpMethod.Get, "/v1/room")).StatusCode);
                return seen;
            })).ToArray();
            for (int i = 0; i < 20; i++, await Task.Delay(20)) Assert.Equal(RoomPhase.Loading, (await mia.SeeAsync()).Phase);
            foreach (var seen in flood) Assert.Contains(HttpStatusCode.TooManyRequests, await seen);
            // The next ones who sign in from somewhere else do not have to wait for him either.
            foreach (string name in Enumerable.Range(1, 8).Select(i => $"Next {i}"))
            {
                using var next = new Friend(place, name);
                await next.SignInAsync();
            }

            // Connections that say nothing, or half a request. His are limited, and hers come through.
            var idle = new List<Socket>();
            for (int i = 0; i < 60; i++)
            {
                var socket = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);
                socket.Bind(new IPEndPoint(IPAddress.Parse("127.0.0.4"), 0));
                idle.Add(socket);
                try
                {
                    await socket.ConnectAsync(IPAddress.Loopback, place.Host.Address.Port);
                    await socket.SendAsync(Encoding.ASCII.GetBytes("POST /v1/rooms HTTP/1.1\r\nHost: 127"));
                }
                catch (SocketException) { }
            }
            await Task.Delay(200);
            Assert.True(idle.Count(IsShut) >= 40, $"{idle.Count(IsShut)} of 60 are shut");
            using (var tom = new Friend(place, "Tom")) await tom.SignInAsync();
            foreach (var socket in idle) socket.Dispose();

            // After all of that her match begins and ends as if nothing had been.
            server.Say(new MatchLine(MatchWord.Ready, Port: 1234));
            Assert.Equal(ConnectOutcome.Done, (await mia.TokenAsync(match)).Outcome);
            server.SeatAll();
            await mia.UntilAsync(RoomPhase.Playing);
            server.End(MatchOutcome.BlueWins);
            Assert.Equal(RoomSide.West, (await mia.UntilAsync(RoomPhase.Results)).Winner);
            Assert.DoesNotContain("INCIDENT", place.AllLog);

            static bool IsShut(Socket socket) => !socket.Connected || socket.Poll(0, SelectMode.SelectRead) && socket.Available == 0;
        }

        private static async Task<HttpResponseMessage> SendFormAsync(Place place)
        {
            // What a web page can send without asking first.
            using var http = new HttpClient { BaseAddress = place.Host.Address };
            return await http.PostAsync("/v1/sessions", new StringContent("{}", Encoding.UTF8, "text/plain"));
        }

        /// <summary>A window hears of a change at once, without asking all the time, and the wait costs no more than one connection.</summary>
        [Fact]
        public async Task News_come_at_once()
        {
            // So slow a clock that nothing here comes from it.
            await using var place = await Place.OpenAsync(new ServiceSettings { TickEvery = TimeSpan.FromMinutes(5) }, new HandServers());
            var friends = await place.RoomAsync("Mia", "Tom");
            using var first = await friends[1].SendAsync(HttpMethod.Get, "/v1/room");
            string tag = first.Headers.ETag!.ToString();
            using (var same = await friends[1].SendAsync(HttpMethod.Get, "/v1/room", null, ("If-None-Match", tag))) Assert.Equal(HttpStatusCode.NotModified, same.StatusCode);

            var clock = Stopwatch.StartNew();
            var waits = friends[1].SendAsync(HttpMethod.Get, "/v1/room", null, ("If-None-Match", tag), ("Prefer", "wait=1"));
            Assert.Equal(HttpStatusCode.NotModified, (await waits).StatusCode);
            Assert.InRange(clock.ElapsedMilliseconds, 900, 5000);

            waits = friends[1].SendAsync(HttpMethod.Get, "/v1/room", null, ("If-None-Match", tag), ("Prefer", "wait=20"));
            await Task.Delay(300);
            Assert.False(waits.IsCompleted);
            clock.Restart();
            await friends[0].DoAsync(RoomAction.FillWithBots);
            Assert.Equal(SeatKind.Bot, (await Friend.ReadAsync<RoomReply>(await waits)).Room!.Seats[5].Kind);
            Assert.InRange(clock.ElapsedMilliseconds, 0, 1500);

            // A second question of the same player ends the first one.
            tag = (await friends[1].SendAsync(HttpMethod.Get, "/v1/room")).Headers.ETag!.ToString();
            var one = friends[1].SendAsync(HttpMethod.Get, "/v1/room", null, ("If-None-Match", tag), ("Prefer", "wait=20"));
            await Task.Delay(200);
            var two = friends[1].SendAsync(HttpMethod.Get, "/v1/room", null, ("If-None-Match", tag), ("Prefer", "wait=20"));
            Assert.Same(one, await Task.WhenAny(one, two, Task.Delay(5000)));
            Assert.Equal(HttpStatusCode.NotModified, (await one).StatusCode);

            // Taken out: he is told why, at once.
            var guest = (await friends[0].SeeAsync()).Seats[1].Guest;
            Assert.Equal(RoomOutcome.Done, await friends[0].DoAsync(RoomAction.TakeOut, guest: guest));
            var out_ = await Friend.ReadAsync<RoomReply>(await two);
            Assert.Equal((null, RoomGoodbye.Removed), (out_.Room, out_.Goodbye));
            Assert.Contains((await friends[0].LookAsync()).Names, n => n.Guest == guest && n.Name == "Tom");
        }

        /// <summary>While they pick, not even the answers of the service betray that the other side is trying heroes.</summary>
        [Fact]
        public async Task The_other_side_learns_nothing_while_picking()
        {
            await using var place = await Place.OpenAsync(null, new HandServers());
            var friends = await place.RoomAsync(Six);
            await friends[0].DoAsync(RoomAction.StartCheck);
            foreach (var friend in friends[1..]) await friend.DoAsync(RoomAction.Accept);
            await friends[3].UntilAsync(RoomPhase.Picking);
            string tag = (await friends[3].SendAsync(HttpMethod.Get, "/v1/room")).Headers.ETag!.ToString();
            Assert.Equal(RoomOutcome.Done, await friends[0].DoAsync(RoomAction.PreviewHero, hero: "kite"));
            Assert.Equal("kite", (await friends[1].SeeAsync()).Seats[0].Hero);
            Assert.Equal(tag, (await friends[3].SendAsync(HttpMethod.Get, "/v1/room")).Headers.ETag!.ToString());
        }

        [Fact]
        public async Task It_is_on_this_machine_only()
        {
            await using var place = await Place.OpenAsync(null, new HandServers());
            Assert.True(IPAddress.IsLoopback(IPAddress.Parse(place.Host.Address.Host)));
            foreach (var address in Dns.GetHostAddresses(Dns.GetHostName()).Where(a => !IPAddress.IsLoopback(a) && a.AddressFamily == AddressFamily.InterNetwork))
            {
                using var socket = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);
                await Assert.ThrowsAnyAsync<SocketException>(() => socket.ConnectAsync(address, place.Host.Address.Port));
            }
        }

        [Fact]
        public void Without_a_way_to_know_who_somebody_is_it_does_not_start()
        {
            Assert.Throws<ArgumentException>(() => IdentityChecks.Of(null));
            Assert.Throws<ArgumentException>(() => IdentityChecks.Of("steam"));
            Assert.IsType<StandInIdentity>(IdentityChecks.Of("stand-in"));
        }
    }
}
