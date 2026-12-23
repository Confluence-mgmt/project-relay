using System.Diagnostics;
using System.Net;
using System.Net.Http.Json;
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

            // Everybody has a seat, and still it does not begin.
            (match, server) = await AgainAsync();
            server.Say(new MatchLine(MatchWord.Ready, Port: 1234));
            server.Say(new MatchLine(MatchWord.Seated, Seat: 0));
            time.Pass(29);
            server.Say(new MatchLine(MatchWord.Beat));
            time.Pass(29);
            server.Say(new MatchLine(MatchWord.Beat));
            place.Host.Lobby.Tick();
            Assert.Null((await mia.ResultAsync(match)).Outcome);
            time.Pass(2);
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
                it.SeatAll();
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
            var mia = (await place.RoomAsync("Mia"))[0];
            await mia.DoAsync(RoomAction.FillWithBots);
            ulong match = await PickAsync(new[] { mia });
            mia.Enter(await mia.WhenReadyAsync(match));
            await Friend.PlayAsync(new[] { mia }, () => mia.Match!.State.Newest?.Tick > 5);
            Assert.Equal(RoomPhase.Playing, (await mia.UntilAsync(RoomPhase.Playing)).Phase);
            foreach (int child in Children()) Process.GetProcessById(child).Kill();
            Assert.Equal(RoomNote.MatchWasVoid, (await mia.UntilAsync(RoomPhase.Open, 20)).Note);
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
            Assert.True(new ServiceSettings().MostMatches > new ServiceSettings().MatchesPerAddress);
            var (mia, _, server) = await AloneAsync(place, servers);
            var tom = (await place.RoomAsync("Tom"))[0];
            await tom.DoAsync(RoomAction.FillWithBots);
            await tom.DoAsync(RoomAction.StartCheck);
            await tom.DoAsync(RoomAction.LockHero, hero: "kite");
            Assert.Equal(RoomNote.MatchWasVoid, (await tom.UntilAsync(RoomPhase.Open)).Note);
            Assert.Equal(RoomPhase.Loading, (await mia.SeeAsync()).Phase);
            Assert.False(server.IsKilled);
            // It has never been a match, so there is nothing to keep. And whoever tries again and again does not fill the log.
            Assert.Null((await tom.SeeAsync()).MatchId);
            for (int i = 0; i < 5; i++)
            {
                await tom.DoAsync(RoomAction.StartCheck);
                await tom.DoAsync(RoomAction.LockHero, hero: "kite");
            }
            string line = Assert.Single(place.Log, l => l.Contains("not started"));
            ulong never = Convert.ToUInt64(line.Split(' ', ':')[1], 16);
            Assert.Equal(HttpStatusCode.NotFound, (await tom.SendAsync(HttpMethod.Get, $"/v1/matches/{never}/result")).StatusCode);
        }

        /// <summary>One address, and one person, only get a share. And a match that everybody has left makes room at once.</summary>
        [Fact]
        public async Task Nobody_takes_all_the_places_for_matches()
        {
            var servers = new HandServers();
            await using var place = await Place.OpenAsync(new ServiceSettings { MatchesPerAddress = 2 }, servers);
            var bad = new List<Friend>();
            for (int i = 0; i < 2; i++)
            {
                var (one, _, server) = await AloneAsync(place, servers, $"Bad{i}");
                server.Say(new MatchLine(MatchWord.Ready, Port: 1234));
                server.SeatAll();
                await one.UntilAsync(RoomPhase.Playing);
                bad.Add(one);
            }
            using var third = new Friend(place, "Bad2");
            await third.SignInAsync();
            Assert.Equal((RoomPhase.Open, RoomNote.MatchWasVoid), await StartAsync(third));
            // From somewhere else there is a place.
            using var mia = new Friend(place, "Mia", "127.0.0.2");
            await mia.SignInAsync();
            Assert.Equal((RoomPhase.Loading, RoomNote.None), await StartAsync(mia));
            // One of them leaves his match to itself.
            await bad[0].DoAsync(RoomAction.Leave);
            Assert.Equal((RoomPhase.Loading, RoomNote.None), await StartAsync(third));
            await KilledAsync(servers.All.First());
            Assert.False(servers.All.ElementAt(1).IsKilled);

            static async Task<(RoomPhase, RoomNote)> StartAsync(Friend friend)
            {
                if ((await friend.LookAsync()).Room == null) await friend.OpenAsync();
                await friend.DoAsync(RoomAction.FillWithBots);
                await friend.DoAsync(RoomAction.StartCheck);
                await friend.DoAsync(RoomAction.LockHero, hero: "kite");
                var room = await friend.SeeAsync();
                return (room.Phase, room.Note);
            }
        }

        /// <summary>A friend alone with bots in a match that runs.</summary>
        private static async Task<(Friend Friend, ulong Match, HandServer Server)> RunningAsync(Place place, HandServers servers, string name, string from = "127.0.0.1")
        {
            var friend = new Friend(place, name, from);
            await friend.SignInAsync();
            await friend.OpenAsync();
            await friend.DoAsync(RoomAction.FillWithBots);
            int before = servers.All.Count;
            ulong match = await PickAsync(new[] { friend });
            var server = await servers.NumberAsync(before + 1);
            server.Say(new MatchLine(MatchWord.Ready, Port: 1234));
            server.SeatAll();
            await friend.UntilAsync(RoomPhase.Playing);
            return (friend, match, server);
        }

        /// <summary>A match that has made room stays over: it is not started again, and no process is forgotten.</summary>
        [Fact]
        public async Task What_has_made_room_does_not_come_back()
        {
            var servers = new HandServers();
            await using var place = await Place.OpenAsync(new ServiceSettings { MatchesPerAddress = 2, MostMatches = 2 }, servers);
            // Her room is older than theirs.
            var mia = (await place.RoomAsync("Mia"))[0];
            await mia.DoAsync(RoomAction.FillWithBots);
            for (int i = 0; i < 2; i++) await (await RunningAsync(place, servers, $"Bad{i}")).Friend.DoAsync(RoomAction.Leave);
            await PickAsync(new[] { mia });
            await servers.NumberAsync(3);
            await KilledAsync(servers.All.First());
            for (int i = 0; i < 20; i++, await Task.Delay(20)) place.Host.Lobby.Tick();
            Assert.Equal(3, servers.All.Count);
            Assert.Equal((2, 2), (place.Host.Lobby.Counts.Matches, servers.All.Count(s => !s.IsKilled)));
            Assert.Equal(RoomPhase.Loading, (await mia.SeeAsync()).Phase);
        }

        /// <summary>Her line is gone for some seconds, and just then somebody else wants to start. She does not lose her match for that.</summary>
        [Fact]
        public async Task A_lost_line_is_not_a_left_match()
        {
            var time = new HandTime();
            var servers = new HandServers();
            await using var place = await Place.OpenAsync(new ServiceSettings { MostMatches = 1, PlayerRate = (500, 500), StartsPerPlayer = 99 }, servers, time);
            var (mia, match, server) = await RunningAsync(place, servers, "Mia");
            server.Say(new MatchLine(MatchWord.Unseated, Seat: 0));
            var tom = (await place.RoomAsync("Tom"))[0];
            await tom.DoAsync(RoomAction.FillWithBots);
            Assert.False(await StartsAsync());
            time.Pass(19);
            server.Say(new MatchLine(MatchWord.Beat));
            Assert.False(await StartsAsync());
            // Back, and gone again: the time begins anew.
            server.Say(new MatchLine(MatchWord.Seated, Seat: 0));
            time.Pass(19);
            server.Say(new MatchLine(MatchWord.Unseated, Seat: 0));
            Assert.False(await StartsAsync());
            Assert.Equal(RoomPhase.Playing, (await mia.SeeAsync()).Phase);
            time.Pass(20);
            Assert.True(await StartsAsync());
            Assert.Equal(MatchOutcome.Void, (await mia.ResultAsync(match)).Outcome);

            async Task<bool> StartsAsync()
            {
                await tom.DoAsync(RoomAction.StartCheck);
                await tom.DoAsync(RoomAction.LockHero, hero: "kite");
                return (await tom.SeeAsync()).Phase == RoomPhase.Loading;
            }
        }

        /// <summary>As long as one of them plays, or it still loads, nobody can take the place of a match.</summary>
        [Fact]
        public async Task Only_an_empty_match_makes_room()
        {
            var time = new HandTime();
            var servers = new HandServers();
            await using var place = await Place.OpenAsync(new ServiceSettings { MostMatches = 1, PlayerRate = (500, 500), StartsPerPlayer = 99 }, servers, time);
            var friends = await place.RoomAsync("Mia", "Ben");
            var (mia, ben) = (friends[0], friends[1]);
            await mia.DoAsync(RoomAction.FillWithBots);
            var tom = (await place.RoomAsync("Tom"))[0];
            await tom.DoAsync(RoomAction.FillWithBots);
            await PickAsync(friends);
            var server = await servers.NumberAsync(1);
            server.Say(new MatchLine(MatchWord.Ready, Port: 1234));
            await PassAsync(30);
            Assert.False(await StartsAsync(), "It still loads.");

            server.SeatAll();
            Say(MatchWord.Unseated);
            Say(MatchWord.Seated);
            await ben.DoAsync(RoomAction.Leave);
            Say(MatchWord.Unseated, 1);
            await PassAsync(30);
            Assert.False(await StartsAsync(), "Mia is back and plays alone.");

            await mia.DoAsync(RoomAction.Leave);
            Say(MatchWord.Seated);
            Assert.False(await StartsAsync(), "She has her seat again.");
            Say(MatchWord.Unseated);
            await PassAsync(20);
            Assert.True(await StartsAsync());

            void Say(MatchWord word, int seat = 0) => server.Say(new MatchLine(word, Seat: seat));

            async Task PassAsync(int seconds)
            {
                for (; seconds > 0; seconds -= 5)
                {
                    time.Pass(5);
                    server.Say(new MatchLine(MatchWord.Beat));
                    foreach (var friend in new[] { mia, ben, tom }) await friend.LookAsync();
                }
            }

            async Task<bool> StartsAsync()
            {
                await tom.DoAsync(RoomAction.StartCheck);
                await tom.DoAsync(RoomAction.LockHero, hero: "kite");
                return (await tom.SeeAsync()).Phase == RoomPhase.Loading;
            }
        }

        /// <summary>One who never comes into the match cannot use up the starts of the one who leads.</summary>
        [Fact]
        public async Task Whoever_never_loads_pays_for_it()
        {
            var time = new HandTime();
            var servers = new HandServers();
            await using var place = await Place.OpenAsync(new ServiceSettings { PlayerRate = (500, 500), StartsPerPlayer = 1, TickEvery = TimeSpan.FromMinutes(5) }, servers, time);
            var friends = await place.RoomAsync("Mia", "Bad");
            await friends[0].DoAsync(RoomAction.FillWithBots);
            await PickAsync(friends);
            var server = await servers.NumberAsync(1);
            server.Say(new MatchLine(MatchWord.Ready, Port: 1234));
            server.Say(new MatchLine(MatchWord.Seated, Seat: 0));
            for (int i = 0; i < 13; i++)
            {
                time.Pass(5);
                server.Say(new MatchLine(MatchWord.Beat));
                foreach (var friend in friends) await friend.LookAsync();
            }
            Assert.Equal((RoomPhase.Open, RoomNote.NotAllLoaded), ((await friends[0].SeeAsync()).Phase, (await friends[0].SeeAsync()).Note));
            // Not even when she is the one who leaves then, before the clock of the service has ticked.
            await friends[0].DoAsync(RoomAction.Leave);
            await friends[0].OpenAsync();
            await friends[0].DoAsync(RoomAction.FillWithBots);
            await PickAsync(friends[..1]);
            Assert.Equal(RoomPhase.Loading, (await friends[0].SeeAsync()).Phase);
        }

        /// <summary>The answer got lost and her window sends "leave" again, but by then she is back.</summary>
        [Fact]
        public async Task A_late_copy_of_leave_does_nothing()
        {
            var servers = new HandServers();
            await using var place = await Place.OpenAsync(new ServiceSettings { MostMatches = 1 }, servers);
            foreach (bool isBackWithTheCode in new[] { false, true })
            {
                var (mia, _, server) = await RunningAsync(place, servers, $"Mia{isBackWithTheCode}");
                var room = await mia.SeeAsync();
                var leave = new RoomRequest(Guid.NewGuid(), room.Revision, RoomAction.Leave);
                Assert.True((await Friend.ReadAsync<RoomReply>(await mia.SendAsync(HttpMethod.Post, "/v1/room/action", leave))).Room!.Seats[0].IsAway);
                if (isBackWithTheCode) await mia.JoinAsync(room.Code);
                else server.Say(new MatchLine(MatchWord.Seated, Seat: 0));
                Assert.Equal(RoomOutcome.Done, (await Friend.ReadAsync<RoomReply>(await mia.SendAsync(HttpMethod.Post, "/v1/room/action", leave))).Outcome);
                var tom = (await place.RoomAsync($"Tom{isBackWithTheCode}"))[0];
                await tom.DoAsync(RoomAction.FillWithBots);
                await tom.DoAsync(RoomAction.StartCheck);
                await tom.DoAsync(RoomAction.LockHero, hero: "kite");
                Assert.Equal((RoomPhase.Open, RoomPhase.Playing), ((await tom.SeeAsync()).Phase, (await mia.SeeAsync()).Phase));
                server.End(MatchOutcome.Draw);
                server.Die();
            }
        }

        [Fact]
        public async Task Old_results_go_when_there_are_too_many()
        {
            var servers = new HandServers();
            await using var place = await Place.OpenAsync(new ServiceSettings { MostResults = 2, PlayerRate = (500, 500) }, servers);
            var (mia, first, server) = await RunningAsync(place, servers, "Mia");
            var all = new List<ulong> { first };
            var firstServer = server;
            for (int i = 0; i < 2; i++)
            {
                server.End(MatchOutcome.BlueWins);
                Assert.Equal(MatchOutcome.BlueWins, (await mia.ResultAsync(first)).Outcome);
                await mia.DoAsync(RoomAction.PlayAgain);
                all.Add(await PickAsync(new[] { mia }));
                server = await servers.NumberAsync(i + 2);
                server.Say(new MatchLine(MatchWord.Ready, Port: 1234));
                server.SeatAll();
            }
            server.End(MatchOutcome.RedWins);
            Assert.Equal(MatchOutcome.RedWins, (await mia.ResultAsync(all[2])).Outcome);
            // Its server still says goodbye, and says the end once more. Neither makes it a match without a result, or brings the result back.
            Assert.Equal(HttpStatusCode.NotFound, (await mia.SendAsync(HttpMethod.Get, $"/v1/matches/{first}/result")).StatusCode);
            firstServer.End(MatchOutcome.BlueWins);
            Assert.Equal(HttpStatusCode.NotFound, (await mia.SendAsync(HttpMethod.Get, $"/v1/matches/{first}/result")).StatusCode);
            Assert.Equal(MatchOutcome.BlueWins, (await mia.ResultAsync(all[1])).Outcome);
        }

        /// <summary>He leaves each time while it loads. That is not the fault of the one who leads the room.</summary>
        [Fact]
        public async Task Whoever_breaks_off_the_start_pays_for_it()
        {
            var servers = new HandServers();
            await using var place = await Place.OpenAsync(new ServiceSettings { PlayerRate = (500, 500), StartsPerPlayer = 3 }, servers);
            var friends = await place.RoomAsync("Mia", "Bad");
            var (mia, bad) = (friends[0], friends[1]);
            string code = (await mia.SeeAsync()).Code;
            await mia.DoAsync(RoomAction.FillWithBots);
            for (int i = 0; i < 3; i++)
            {
                await PickAsync(friends);
                await bad.DoAsync(RoomAction.Leave);
                await bad.JoinAsync(code);
                await mia.DoAsync(RoomAction.FillWithBots);
            }
            // With him in the room nothing starts any more, wherever he goes. Without him it does.
            Assert.Equal((RoomPhase.Open, RoomNote.MatchWasVoid), await TryAsync(true));
            await mia.DoAsync(RoomAction.TakeOut, guest: 2);
            await mia.DoAsync(RoomAction.FillWithBots);
            Assert.Equal((RoomPhase.Loading, RoomNote.None), await TryAsync(false));

            async Task<(RoomPhase, RoomNote)> TryAsync(bool isWithBad)
            {
                await mia.DoAsync(RoomAction.StartCheck);
                if (isWithBad) await bad.DoAsync(RoomAction.Accept);
                await mia.DoAsync(RoomAction.LockHero, hero: "kite");
                if (isWithBad) await bad.DoAsync(RoomAction.LockHero, hero: "braum");
                var room = await mia.SeeAsync();
                return (room.Phase, room.Note);
            }
        }

        /// <summary>With the real match server: it only begins when all are there at the same moment.</summary>
        [Fact]
        public async Task Whoever_loses_his_seat_before_it_begins_keeps_nobody_waiting()
        {
            var time = new HandTime();
            await using var place = await Place.OpenAsync(new ServiceSettings { Bots = "beginner", PlayerRate = (500, 500) }, null, time);
            var friends = await place.RoomAsync("Mia", "Tom");
            var (mia, tom) = (friends[0], friends[1]);
            await mia.DoAsync(RoomAction.FillWithBots);
            ulong match = await PickAsync(friends);
            mia.Enter(await mia.WhenReadyAsync(match));
            await Friend.PlayAsync(friends, () => mia.Match!.State.Seat != null);
            mia.Match!.Close();
            await Friend.PlayAsync(friends, () => mia.Match!.Status == ClientStatus.Disconnected);
            await Task.Delay(500);
            tom.Enter(await tom.TokenAsync(match));
            await Friend.PlayAsync(friends, () => tom.Match!.State.Seat != null);
            await Task.Delay(500);
            Assert.Equal(RoomPhase.Loading, (await tom.SeeAsync()).Phase);
            time.Pass(60);
            place.Host.Lobby.Tick();
            var room = await tom.SeeAsync();
            Assert.Equal((RoomPhase.Open, RoomNote.NotAllLoaded, 0), (room.Phase, room.Note, Assert.Single(room.NoteSeats)));
            Assert.Equal(0, place.Host.Lobby.Counts.Matches);

            // The next time she comes back before it is too late.
            match = await PickAsync(friends);
            mia.Enter(await mia.WhenReadyAsync(match));
            await Friend.PlayAsync(friends, () => mia.Match!.State.Seat != null);
            mia.Match!.Close();
            await Friend.PlayAsync(friends, () => mia.Match!.Status == ClientStatus.Disconnected);
            tom.Enter(await tom.TokenAsync(match));
            mia.Enter(await mia.TokenAsync(match));
            await Friend.PlayAsync(friends, () => friends.All(f => f.Match!.State.Newest?.Tick > 0));
            await tom.UntilAsync(RoomPhase.Playing);
            // And it goes on when the time for loading is over.
            for (int i = 0; i < 4; i++)
            {
                time.Pass(20);
                var until = DateTime.UtcNow.AddSeconds(1.5); // the heartbeat of the real server comes once a real second
                await Friend.PlayAsync(friends, () => DateTime.UtcNow > until);
            }
            Assert.Equal(RoomPhase.Playing, (await tom.SeeAsync()).Phase);
        }

        /// <summary>He presses "leave" and thinks better of it, and his old connection is still there. The room has to know that he plays.</summary>
        [Fact]
        public async Task Leaves_and_comes_back_while_the_old_connection_lives()
        {
            await using var place = await Place.OpenAsync(new ServiceSettings { Bots = "beginner", TickLimit = 240 });
            var friends = await place.RoomAsync("Mia", "Tom");
            await friends[0].DoAsync(RoomAction.FillWithBots);
            ulong match = await PickAsync(friends);
            foreach (var friend in friends) friend.Enter(await friend.WhenReadyAsync(match));
            await Friend.PlayAsync(friends, () => friends.All(f => f.Match!.State.Newest?.Tick > 5));
            var old = friends[1].Match!;
            await friends[1].DoAsync(RoomAction.Leave);
            Assert.True((await friends[0].SeeAsync()).Seats[1].IsAway);
            friends[1].Enter(await friends[1].TokenAsync(match));
            await Friend.PlayAsync(friends, () =>
            {
                old.Update(Friend.Clock.ElapsedMilliseconds);
                return friends[1].Match!.Status == ClientStatus.Playing;
            });
            await friends[0].UntilAsync(r => !r.Seats[1].IsAway, 5);
            await Friend.PlayAsync(friends, () => friends.All(f => f.Match!.Status == ClientStatus.Finished));
            await friends[1].UntilAsync(RoomPhase.Results);
        }

        /// <summary>Somebody opens many connections to the match and says nothing, or shows tokens that he has made up.</summary>
        [Fact]
        public async Task A_crowd_at_the_door_of_a_match()
        {
            await using var place = await Place.OpenAsync(new ServiceSettings { Bots = "beginner" });
            var mia = (await place.RoomAsync("Mia"))[0];
            await mia.DoAsync(RoomAction.FillWithBots);
            ulong match = await PickAsync(new[] { mia });
            var at = await mia.WhenReadyAsync(match);
            var idle = Enumerable.Range(0, 60).Select(_ => UdpDevChannel.Connect(new IPEndPoint(IPAddress.Loopback, at.Port))).ToArray();
            var liars = Enumerable.Range(0, 100).Select(i => new Friend(place, $"Liar{i}")).ToArray();
            foreach (var liar in liars) liar.Enter(at with { Token = new string('0', 64) });
            int lines = place.Log.Count;
            for (int i = 0; i < 20; i++, await Task.Delay(5))
                foreach (var channel in idle) channel.Poll(Friend.Clock.ElapsedMilliseconds);
            mia.Enter(at);
            await Friend.PlayAsync(liars.Append(mia), () =>
            {
                foreach (var channel in idle) channel.Poll(Friend.Clock.ElapsedMilliseconds);
                return mia.Match!.Status is ClientStatus.Playing or ClientStatus.Refused && liars.All(l => l.Match!.Status == ClientStatus.Refused);
            });
            Assert.Equal(ClientStatus.Playing, mia.Match!.Status);
            Assert.True(place.Log.Count < lines + 10, place.AllLog);
            foreach (var channel in idle) channel.Dispose();
            foreach (var liar in liars) liar.Dispose();
        }

        [Fact]
        public void The_gate_keeps_the_newest_and_not_for_ever()
        {
            var gate = new SeatGate();
            for (int i = 0; i < SeatGate.MostWaiting + 50; i++) gate.Add(MemoryChannel.CreatePair(LinkConditions.Perfect, 1).Item2, 0);
            Assert.Equal(SeatGate.MostWaiting, gate.WaitingCount);
            Assert.Empty(gate.LetIn(5_000));
            Assert.Equal(SeatGate.MostWaiting, gate.WaitingCount);
            Assert.Empty(gate.LetIn(5_001));
            Assert.Equal(0, gate.WaitingCount);
        }

        /// <summary>Each connection that has had a seat is another one, or nobody would hear that he is back.</summary>
        [Fact]
        public void The_gate_tells_one_connection_from_the_next()
        {
            var gate = new SeatGate();
            var buffer = new byte[MessageCodec.MaxMessageBytes];
            Enter(1);
            var first = Assert.Single(gate.LetIn(10));
            int number = gate.NumberOf(4);
            Assert.NotEqual(0, number);
            Assert.Equal(0, gate.NumberOf(3));

            // The second one is let in when the match has let go of the first, and not before.
            Enter(2);
            Assert.Empty(gate.LetIn(20));
            Assert.Equal((ChannelState.Closed, 0), (first.State, gate.NumberOf(4)));
            first.Dispose();
            var second = Assert.Single(gate.LetIn(30));
            Assert.NotEqual(number, gate.NumberOf(4));
            Assert.NotEqual(0, gate.NumberOf(4));
            Assert.True(second.TryReceive(out var message));
            Assert.Equal(MessageRefusal.None, MessageCodec.Decode(message.Payload.Span, MessageSender.Client, out var join));
            Assert.Equal((4, "Mia"), (((JoinMessage)join!).Token.Span[0], ((JoinMessage)join).Name));
            second.Dispose();
            Assert.Equal(0, gate.NumberOf(4));

            void Enter(byte token)
            {
                gate.Expect(4, "Mia", Secrets.HashOf(new[] { token }), 1000, 0);
                var (client, server) = MemoryChannel.CreatePair(LinkConditions.Perfect, token);
                client.Poll(0);
                server.Poll(0);
                client.Poll(0);
                Assert.Equal(MessageRefusal.None, MessageCodec.Encode(new JoinMessage(GameVersion.Build, GameVersion.RulesHash, 7, new[] { token }), buffer, out int length));
                Assert.Equal(ChannelSendResult.Accepted, client.Send(ChannelLane.Reliable, buffer.AsSpan(0, length)));
                client.Poll(1);
                gate.Add(server, 1);
            }
        }

        [Fact]
        public void A_match_that_talks_too_much_does_not_fill_the_log()
        {
            var said = new List<string>();
            var notes = new MatchServer.NoteLimit(said.Add);
            for (int i = 0; i < 10_000; i++) notes.Say("x");
            Assert.InRange(said.Count, 10, 100);
            int before = said.Count;
            notes.Pass(1_000);
            Assert.Equal($"{10_000 - before} more lines are left out", said[^1]);
            notes.Say("x");
            Assert.Equal(before + 1, said.Count);
        }

        /// <summary>A process that stands still reads nothing. Whoever talks to it may not stand still with it, because that is the whole service.</summary>
        [Fact]
        public async Task A_frozen_match_server_freezes_nobody_else()
        {
            using var isReady = new ManualResetEventSlim();
            var server = new ProcessServers().Start(new MatchOrder(1, 1, new[] { "kite", "braum", "jinwoo", "kite", "braum", "jinwoo" }, 1, "beginner", null),
                line => { if (line.Word == MatchWord.Ready) isReady.Set(); }, () => { });
            try
            {
                Assert.True(isReady.Wait(60_000));
                var child = Assert.Single(Children());
                Process.Start("kill", $"-STOP {child}")!.WaitForExit();
                var clock = Stopwatch.StartNew();
                await Task.Run(() =>
                {
                    for (int i = 0; i < 20_000; i++) server.Tell(new MatchLine(MatchWord.Ticket, Name: "Mia", Hash: new string('a', 64), LifeMs: 1));
                }).WaitAsync(TimeSpan.FromSeconds(10));
                server.Kill();
                await NoneLeftAsync(new[] { child });
            }
            finally { server.Kill(); }
        }

        /// <summary>A match server that hangs gets one ticket for each seat and no pile of them.</summary>
        [Fact]
        public async Task A_player_gets_his_token_when_the_match_server_knows_of_it()
        {
            Assert.Equal(TimeSpan.FromSeconds(60), new ServiceSettings().TicketLife);
            var servers = new HandServers();
            await using var place = await Place.OpenAsync(null, servers);
            var (mia, match, server) = await AloneAsync(place, servers);
            server.IsDeaf = true;
            server.Say(new MatchLine(MatchWord.Ready, Port: 1234));
            var asked = mia.TokenAsync(match);
            await Task.Delay(700);
            Assert.False(asked.IsCompleted, "The player could be at the door before the ticket.");
            Assert.Equal(ConnectOutcome.Starting, (await mia.TokenAsync(match)).Outcome);
            var ticket = Assert.Single(server.Heard, l => l.Word == MatchWord.Ticket);
            Assert.Equal(60_000, ticket.LifeMs);
            server.Say(new MatchLine(MatchWord.Ticketed, Hash: ticket.Hash));
            var reply = await asked;
            Assert.Equal((ConnectOutcome.Done, 60_000L), (reply.Outcome, reply.LifeMs));
            Assert.Equal(ticket.Hash, Secrets.HashOf(Convert.FromHexString(reply.Token!)));
        }

        [Fact]
        public async Task When_the_service_stops_it_ends_its_match_servers()
        {
            var servers = new HandServers();
            HandServer server;
            await using (var place = await Place.OpenAsync(null, servers)) (_, _, server) = await AloneAsync(place, servers);
            Assert.True(server.IsKilled);
        }

        /// <summary>An update waits for what is played, and nothing new begins that would be lost.</summary>
        [Fact]
        public async Task Told_to_end_it_lets_matches_end_and_starts_nothing_new()
        {
            var servers = new HandServers();
            await using var place = await Place.OpenAsync(new ServiceSettings { FetchTime = TimeSpan.FromSeconds(1), PlayerRate = (500, 500) }, servers);
            var (mia, match, server) = await RunningAsync(place, servers, "Mia");
            var (ben, _, benServer) = await AloneAsync(place, servers, "Ben"); // his still loads
            var tom = (await place.RoomAsync("Tom"))[0];
            await tom.DoAsync(RoomAction.FillWithBots);
            await tom.DoAsync(RoomAction.StartCheck);
            var ida = (await place.RoomAsync("Ida"))[0];
            await ida.DoAsync(RoomAction.FillWithBots);
            Assert.False((await ida.LookAsync()).IsEnding);
            string tag = (await ida.SendAsync(HttpMethod.Get, "/v1/room")).Headers.ETag!.ToString();
            var news = ida.SendAsync(HttpMethod.Get, "/v1/room", null, ("If-None-Match", tag), ("Prefer", "wait=20"));

            var end = place.Host.EndAsync(default);
            Assert.True((await Friend.ReadAsync<RoomReply>(await news.WaitAsync(TimeSpan.FromSeconds(5)))).IsEnding);
            var uli = new Friend(place, "Uli");
            await uli.SignInAsync();
            await RefusedAsync(uli.SendAsync(HttpMethod.Post, "/v1/rooms", new OpenRequest(Guid.NewGuid())));
            await RefusedAsync(ida.SendAsync(HttpMethod.Post, "/v1/room/action", new RoomRequest(Guid.NewGuid(), (await ida.SeeAsync()).Revision, RoomAction.StartCheck)));
            await tom.DoAsync(RoomAction.LockHero, hero: "kite");
            Assert.Equal((RoomPhase.Open, RoomNote.MatchWasVoid), ((await tom.SeeAsync()).Phase, (await tom.SeeAsync()).Note));
            Assert.Equal(2, servers.All.Count);

            // Mia can still leave and come back, and Ben's begins.
            string code = (await mia.SeeAsync()).Code;
            await mia.DoAsync(RoomAction.Leave);
            Assert.Equal(RoomOutcome.Done, (await mia.JoinAsync(code)).Outcome);
            server.End(MatchOutcome.BlueWins);
            benServer.Say(new MatchLine(MatchWord.Ready, Port: 1234));
            benServer.SeatAll();
            await ben.UntilAsync(RoomPhase.Playing);
            await Task.Delay(1500);
            Assert.False(end.IsCompleted, "Ben still plays.");
            Assert.Equal(MatchOutcome.BlueWins, (await mia.ResultAsync(match)).Outcome);
            var clock = Stopwatch.StartNew();
            benServer.End(MatchOutcome.RedWins);
            await end.WaitAsync(TimeSpan.FromSeconds(20));
            Assert.True(clock.ElapsedMilliseconds >= 900, "Nobody could fetch the result.");

            static async Task RefusedAsync(Task<HttpResponseMessage> sent)
            {
                using var answer = await sent;
                Assert.Equal((HttpStatusCode.ServiceUnavailable, "ServiceIsEnding"), (answer.StatusCode, (await answer.Content.ReadFromJsonAsync<Refusal>(ServiceHost.Json))!.Why));
            }
        }

        /// <summary>The real program with real signals.</summary>
        [Fact]
        public async Task One_signal_waits_for_the_match_and_two_do_not()
        {
            using (var idle = StartService(asOwnProgram: false))
            {
                await AddressOfAsync(idle);
                Terminate(idle);
                await idle.WaitForExitAsync().WaitAsync(TimeSpan.FromSeconds(15));
                Assert.Equal(0, idle.ExitCode);
            }
            using var service = StartService(asOwnProgram: false);
            try
            {
                using var mia = await PlaysAsync(service);
                var children = Children(service.Id);
                Terminate(service);
                await Task.Delay(2000);
                Assert.False(service.HasExited);
                Assert.True((await mia.LookAsync()).IsEnding);
                Terminate(service);
                await service.WaitForExitAsync().WaitAsync(TimeSpan.FromSeconds(15));
                Assert.Equal(0, service.ExitCode);
                await NoneLeftAsync(children);
            }
            finally { service.Kill(entireProcessTree: true); }

            static void Terminate(Process process) => Process.Start("kill", $"-TERM {process.Id}")!.WaitForExit();
        }

        /// <summary>A terminal sends Ctrl+C to the match servers too, and so does whatever stops a whole service. The match goes on all the same.</summary>
        [Theory]
        [InlineData("INT")]
        [InlineData("TERM")]
        public async Task A_signal_to_the_whole_group_ends_no_match(string signal)
        {
            using var service = StartService(asOwnProgram: false, inOwnGroup: true);
            try
            {
                using var mia = await PlaysAsync(service);
                var children = Children(service.Id);
                Assert.Single(children);
                ulong match = (await mia.SeeAsync()).MatchId!.Value;
                Send();
                await Task.Delay(2000);
                Assert.True((await mia.LookAsync()).IsEnding);
                Assert.Equal((null, RoomPhase.Loading), ((await mia.ResultAsync(match)).Outcome, (await mia.SeeAsync()).Phase));
                Assert.Equal(children, Children(service.Id));
                Send();
                await service.WaitForExitAsync().WaitAsync(TimeSpan.FromSeconds(15));
                await NoneLeftAsync(children);
            }
            finally { service.Kill(entireProcessTree: true); }

            void Send() => Process.Start("kill", new[] { $"-{signal}", "--", $"-{service.Id}" })!.WaitForExit();
        }

        /// <summary>The match is over a moment before the signal comes, and nobody has asked for its result yet.</summary>
        [Fact]
        public async Task Told_to_end_just_after_a_match_it_waits_for_the_result_to_be_fetched()
        {
            var time = new HandTime();
            var servers = new HandServers();
            await using var place = await Place.OpenAsync(null, servers, time);
            var (mia, match, server) = await RunningAsync(place, servers, "Mia");
            server.End(MatchOutcome.BlueWins);
            time.Pass(5);
            var end = place.Host.EndAsync(default);
            time.Pass(14);
            await Task.Delay(700);
            Assert.False(end.IsCompleted);
            Assert.Equal(MatchOutcome.BlueWins, (await mia.ResultAsync(match)).Outcome);
            time.Pass(1);
            await end.WaitAsync(TimeSpan.FromSeconds(10));
        }

        /// <summary>A machine that only has the packed program may have no "dotnet" at all. This one cannot find it.</summary>
        [Fact]
        public async Task Its_own_program_starts_matches_without_dotnet()
        {
            using var service = StartService(asOwnProgram: true);
            try
            {
                using var mia = await PlaysAsync(service);
                Assert.EndsWith("/Relay.Service", Read(Assert.Single(Children(service.Id)), "cmdline").Split('\0')[0]);
            }
            finally { service.Kill(entireProcessTree: true); }
        }

        private static Process StartService(bool asOwnProgram, bool inOwnGroup = false)
        {
            string dll = typeof(ServiceHost).Assembly.Location, dotnet = Environment.ProcessPath!.EndsWith("dotnet") ? Environment.ProcessPath : "dotnet";
            var start = new ProcessStartInfo(asOwnProgram ? dll[..^4] : dotnet) { RedirectStandardOutput = true };
            if (asOwnProgram)
            {
                start.Environment["DOTNET_ROOT"] = Path.GetFullPath(Path.Combine(Path.GetDirectoryName(typeof(object).Assembly.Location)!, "../../.."));
                start.Environment["PATH"] = "/nowhere";
            }
            else foreach (string word in new[] { "exec", "--runtimeconfig", dll[..^4] + ".runtimeconfig.json", dll }) start.ArgumentList.Add(word);
            foreach (string word in new[] { "--identity", "stand-in", "--port", "0" }) start.ArgumentList.Add(word);
            if (inOwnGroup)
            {
                start.ArgumentList.Insert(0, start.FileName);
                start.FileName = "setsid"; // becomes the program, with the same number
            }
            return Process.Start(start)!;
        }

        private static async Task<Uri> AddressOfAsync(Process service) => new Uri((await service.StandardOutput.ReadLineAsync())!.Split(' ', ',')[2]);

        /// <summary>Mia alone with bots, up to the moment when her match server is ready.</summary>
        private static async Task<Friend> PlaysAsync(Process service)
        {
            var mia = new Friend(await AddressOfAsync(service), "Mia");
            await mia.SignInAsync();
            await mia.OpenAsync();
            await mia.DoAsync(RoomAction.FillWithBots);
            await mia.WhenReadyAsync(await PickAsync(new[] { mia }));
            return mia;
        }

        /// <summary>Nobody is left to end them then. They notice themselves.</summary>
        [Fact]
        public async Task When_the_service_is_killed_its_match_servers_end()
        {
            using var service = StartService(asOwnProgram: false);
            try
            {
                using var mia = await PlaysAsync(service);
                var children = Children(service.Id);
                Assert.Single(children);
                service.Kill();
                await NoneLeftAsync(children);
            }
            finally { service.Kill(entireProcessTree: true); }
        }

        /// <summary>The processes that this one, or that one, has started and that are match servers.</summary>
        private static int[] Children(int? of = null)
        {
            string parent = (of ?? Environment.ProcessId).ToString();
            return Directory.GetDirectories("/proc").Select(d => int.TryParse(Path.GetFileName(d), out int id) ? id : 0).Where(id => id != 0 && Read(id, "cmdline").Split('\0').Any(w => Path.GetFileName(w) is "Relay.Service.dll" or "Relay.Service")
                && Read(id, "stat") is var stat && stat.Length > 0 && stat[(stat.LastIndexOf(')') + 2)..].Split(' ')[1] == parent).ToArray();
        }

        private static string Read(int process, string what)
        {
            try { return File.ReadAllText($"/proc/{process}/{what}"); }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException) { return ""; }
        }

        private static async Task NoneLeftAsync(int[] processes)
        {
            for (int i = 0; i < 100 && processes.Any(p => Read(p, "cmdline").Length > 0); i++) await Task.Delay(100);
            Assert.All(processes, p => Assert.Equal("", Read(p, "cmdline")));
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
            int entered = tom.Match.State.Newest!.Tick;
            await Friend.PlayAsync(friends, () => mia.Match!.Status == ClientStatus.Playing);
            Assert.Equal(0, mia.Match!.Seat);
            Assert.Equal(ClientStatus.Playing, tom.Match.Status);
            // Until the new one had the seat the match went on for the old one, and nobody has read that yet. How long that took is a matter of the machine. After it there is nothing.
            int takenOver = mia.Match.State.Newest!.Tick;
            // Not only when the old one has been silent for ten seconds. Half of that is time enough for a busy machine.
            Assert.InRange(takenOver, entered, entered + 150);
            await Friend.PlayAsync(friends, () =>
            {
                first.Update(Friend.Clock.ElapsedMilliseconds);
                return mia.Match.State.Newest!.Tick > takenOver + 30;
            });
            Assert.True(first.State.Newest!.Tick <= takenOver, "the old window still watches");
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
            for (int i = 0; i < 10; i++)
                Assert.Equal(i < 3 ? HttpStatusCode.OK : HttpStatusCode.TooManyRequests, (await many.SendAsync(HttpMethod.Post, "/v1/sessions", Friend.Hello($"Many{i}"))).StatusCode);
            Assert.Equal(4, place.Host.Lobby.Counts.Sessions);
            await mia.LookAsync();
        }

        /// <summary>Many people can be behind one address. Someone among them who signs in again and again throws none of the others out.</summary>
        [Fact]
        public async Task A_flood_from_the_same_address()
        {
            var time = new HandTime();
            await using var place = await Place.OpenAsync(new ServiceSettings { SessionsPerAddress = 4, PlayerRate = (500, 500) }, new HandServers(), time);
            var mia = (await place.RoomAsync("Mia"))[0]; // she is in a room, and now and then her window asks
            using var tom = new Friend(place, "Tom");    // he is in none and has his window open
            await tom.SignInAsync();
            using var bad = new Friend(place, "Bad");
            for (int i = 0; i < 12; i++)
            {
                time.Pass(25);
                Assert.Null((await tom.LookAsync()).Room);
                await bad.SendAsync(HttpMethod.Post, "/v1/sessions", Friend.Hello($"Bad{i}"));
                if (i % 2 == 1) Assert.NotNull((await mia.LookAsync()).Room);
            }
            Assert.NotNull((await mia.LookAsync()).Room);
            Assert.Equal(4, place.Host.Lobby.Counts.Sessions);
            // From somewhere else to a full address: there is no place, and so he keeps the session that he has.
            using var ida = new Friend(place, "Ida", "127.0.0.2");
            await ida.SignInAsync();
            using (var moved = new Friend(place, "Ida")) Assert.Equal(HttpStatusCode.TooManyRequests, (await moved.SendAsync(HttpMethod.Post, "/v1/sessions", Friend.Hello("Ida"))).StatusCode);
            await ida.LookAsync();
            // Whoever has a session can always have it anew. And nonsense from the same address does not keep anybody from signing in.
            await tom.SignInAsync();
            var refused = new List<HttpStatusCode>();
            for (int i = 0; i < 2000 && !refused.Contains(HttpStatusCode.TooManyRequests); i++) refused.Add((await bad.SendAsync(HttpMethod.Get, "/v1/room")).StatusCode);
            Assert.Contains(HttpStatusCode.TooManyRequests, refused);
            for (int i = 0; i < 8; i++)
            {
                // A new window, which has no session to show yet.
                using var again = new Friend(place, "Mia");
                await again.SignInAsync();
                if (i == 7) Assert.NotNull((await again.LookAsync()).Room);
            }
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
