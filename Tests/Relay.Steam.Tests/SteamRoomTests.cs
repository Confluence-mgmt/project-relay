using Relay.Client;
using Relay.Client.Rooms;
using Relay.Protocol;
using Relay.Service;
using Relay.Steam.Server;

namespace Relay.Steam.Tests
{
    /// <summary>T-146: friends meet and play over Steam. The service, its match server and the client are the real ones, only Steam is pretended.</summary>
    public class SteamRoomTests
    {
        /// <summary>Mia opens a room, Tom joins with the code, both are in the match.</summary>
        private static async Task<(SteamFriend Mia, SteamFriend Tom, MatchSeat[] Seats)> ToTheDoorAsync(SteamRooms rooms)
        {
            var (mia, tom) = (new SteamFriend(rooms, 1, "Mia"), new SteamFriend(rooms, 2, "Tom"));
            var both = new[] { mia, tom };
            Assert.Equal(RoomOutcome.Done, (await mia.DoneAsync(mia.Client.Open())).Outcome);
            Assert.Equal(RoomOutcome.Done, (await tom.DoneAsync(tom.Client.Join(mia.Client.Room!.Code))).Outcome);
            await SteamFriend.UntilAsync(both, () => mia.Client.Room!.Seats[1].Kind == SeatKind.Player, "Tom");
            await mia.DoAsync(RoomAction.FillWithBots);
            await mia.DoAsync(RoomAction.StartCheck);
            await SteamFriend.UntilAsync(both, () => tom.Client.Room!.Phase == RoomPhase.ReadyCheck, "the check");
            await tom.DoAsync(RoomAction.Accept);
            await SteamFriend.UntilAsync(both, () => both.All(f => f.Client.Room!.Phase == RoomPhase.Picking), "picking");
            await mia.DoAsync(RoomAction.LockHero, "kite");
            await tom.DoAsync(RoomAction.LockHero, "braum");
            await SteamFriend.UntilAsync(both, () => both.All(f => f.Client.Room!.MatchId != null), "the match");
            var asked = both.Select(f => f.Client.AskForSeat(f.Client.Room!.MatchId!.Value)).ToArray();
            await SteamFriend.UntilAsync(both, () => asked.All(a => a.IsDone), "the way in");
            return (mia, tom, asked.Select(a => a.Seat!).ToArray());
        }

        [Fact]
        public async Task Two_friends_an_evening()
        {
            await using var rooms = await SteamRooms.OpenAsync(ticks: 300);
            var (mia, tom, seats) = await ToTheDoorAsync(rooms);
            var both = new[] { mia, tom };
            Assert.Equal(new[] { SteamRooms.ServerId(1), SteamRooms.ServerId(1) }, seats.Select(s => s.SteamId));
            mia.Enter(seats[0]);
            tom.Enter(seats[1]);
            await SteamFriend.UntilAsync(both, () => both.All(f => f.Match!.State.Newest?.Tick > 5 && f.Client.Room!.Phase == RoomPhase.Playing), "that both play");
            Assert.Equal(new[] { "Mia", "Tom" }, mia.Match!.State.LineUp!.Seats.Take(2).Select(s => s.Name));

            // Mia's line is cut. The server has not noticed yet, and she comes back into her own seat.
            mia.Steam.Cut();
            await SteamFriend.UntilAsync(both, () => mia.Match.Status == ClientStatus.Disconnected, "the loss");
            var again = (await mia.DoneAsync(mia.Client.AskForSeat(seats[0].MatchId))).Seat!;
            mia.Enter(again);
            await SteamFriend.UntilAsync(both, () => mia.Match!.Status == ClientStatus.Playing, "the way back");
            Assert.Equal((0, ClientStatus.Playing), (mia.Match!.Seat, tom.Match!.Status));

            await SteamFriend.UntilAsync(both, () => both.All(f => f.Match!.Status == ClientStatus.Finished && f.Client.Room!.Phase == RoomPhase.Results), "the end");
            foreach (var friend in both) Assert.Equal(MatchOutcome.Draw, (await friend.DoneAsync(friend.Client.AskForResult(seats[0].MatchId))).Outcome);

            // No address anywhere on the way into the match, and nothing in the log that says who they are on Steam or lets somebody in.
            Assert.All(seats.Append(again), s => Assert.Equal($"steam:{s.SteamId}", s.Host));
            Assert.All(rooms.Servers.Lines, l => Assert.DoesNotContain("127.0.0.1", l));
            string log = string.Join('\n', rooms.Log);
            foreach (string secret in both.Select(f => f.Steam.Me.ToString()).Concat(seats.Select(s => Convert.ToHexString(s.Token.Span)))) Assert.DoesNotContain(secret, log, StringComparison.OrdinalIgnoreCase);
            foreach (var friend in both) friend.Dispose();
        }

        [Fact]
        public async Task Another_ones_seat()
        {
            await using var rooms = await SteamRooms.OpenAsync(ticks: 300);
            var (mia, tom, seats) = await ToTheDoorAsync(rooms);
            // Tom has Mia's token. He is who he is, and it is not his seat.
            tom.Enter(seats[0]);
            await SteamFriend.UntilAsync(new[] { mia, tom }, () => tom.Match!.Status == ClientStatus.Refused, "that he is refused");
            Assert.Equal(JoinRefusal.BadToken, tom.Match!.State.JoinRefusal);
            // Eva has it too. She has Steam and a session, but no seat, so she does not even get to the door.
            using var eva = new SteamFriend(rooms, 3, "Eva");
            await eva.DoneAsync(eva.Client.Open());
            eva.Enter(seats[0]);
            await SteamFriend.UntilAsync(new[] { mia, tom, eva }, () => eva.Match!.Status == ClientStatus.Refused, "that she is turned away");
            Assert.Null(eva.Match!.State.JoinRefusal);
            // None of that has used up the token: Mia gets in with it, and Tom with his own.
            mia.Enter(seats[0]);
            tom.Enter(seats[1]);
            await SteamFriend.UntilAsync(new[] { mia, tom }, () => mia.Match!.Status == ClientStatus.Playing && tom.Match!.Status == ClientStatus.Playing, "that both play");
            Assert.Equal((0, 1), (mia.Match!.Seat, tom.Match!.Seat));
            mia.Dispose();
            tom.Dispose();
        }

        /// <summary>For us: signed in with Steam, and the match is on this machine. There nobody vouches for an account, so none is asked for.</summary>
        [Fact]
        public async Task A_match_on_this_machine()
        {
            await using var rooms = await SteamRooms.OpenAsync(ticks: 90, new ThreadServers(() => new LocalDoor()));
            using var mia = new SteamFriend(rooms, 1, "Mia");
            await mia.DoneAsync(mia.Client.Open());
            await mia.DoAsync(RoomAction.FillWithBots);
            await mia.DoAsync(RoomAction.StartCheck);
            await mia.DoAsync(RoomAction.LockHero, "kite");
            var seat = (await mia.DoneAsync(mia.Client.AskForSeat(mia.Client.Room!.MatchId!.Value))).Seat!;
            Assert.Equal(("127.0.0.1", 0UL), (seat.Host, seat.SteamId));
            using var channel = Relay.DevNet.UdpDevChannel.Connect(new System.Net.IPEndPoint(System.Net.IPAddress.Loopback, seat.Port));
            mia.Enter(seat, channel);
            await SteamFriend.UntilAsync(new[] { mia }, () => mia.Match!.Status == ClientStatus.Finished, "the end");
        }

        /// <summary>Its Steam does not answer. Nobody is told of a door that is not there, and the match server ends when it is told to.</summary>
        [Fact]
        public async Task A_match_server_without_Steam()
        {
            var steam = new PretendSteam();
            var side = steam.Open(SteamRooms.ServerId(5));
            side.IsReady = false;
            var said = new System.Collections.Concurrent.ConcurrentQueue<MatchLine>();
            var gone = new TaskCompletionSource();
            var servers = new ThreadServers(() => new SteamDoor(side));
            var order = new MatchOrder(1, 1, new[] { "kite", "braum", "jinwoo", "kite", "braum", "jinwoo" }, 1, "beginner", 90);
            var server = servers.Start(order, said.Enqueue, gone.SetResult);
            await Task.Delay(3000);
            Assert.DoesNotContain(said, l => l.Word == MatchWord.Ready);
            server.Kill();
            await gone.Task.WaitAsync(TimeSpan.FromSeconds(30));

            // And one whose Steam comes late.
            side = steam.Open(SteamRooms.ServerId(6));
            side.IsReady = false;
            gone = new TaskCompletionSource();
            server = new ThreadServers(() => new SteamDoor(side)).Start(order, said.Enqueue, gone.SetResult);
            await Task.Delay(500);
            side.IsReady = true;
            for (int i = 0; i < 600 && said.All(l => l.Word != MatchWord.Ready); i++) await Task.Delay(50);
            Assert.Equal((SteamRooms.ServerId(6), 1), (said.Single(l => l.Word == MatchWord.Ready).Steam, said.Single(l => l.Word == MatchWord.Ready).Port));
            server.Kill();
            await gone.Task.WaitAsync(TimeSpan.FromSeconds(30));
        }

        /// <summary>Who has signed in without Steam gets a token for a match over Steam, and nobody can use it.</summary>
        [Fact]
        public void A_token_belongs_to_an_account()
        {
            foreach (var (expected, comes, isIn) in new (ulong, ulong, bool)[] { (0, 0, true), (7, 7, true), (7, 8, false), (0, 8, false), (7, 0, false) })
            {
                var gate = new SeatGate();
                string token = Secrets.New();
                gate.Expect(2, "Mia", Secrets.HashOf(Convert.FromHexString(token)), 1000, 0, expected);
                Assert.Equal(expected != 0, gate.IsExpected(7));
                var (near, far) = Relay.DevNet.MemoryChannel.CreatePair(Relay.DevNet.LinkConditions.Perfect, 1);
                var client = new MatchClient(near, 5, 2, Convert.FromHexString(token), null);
                gate.Add(far, 0, comes);
                int came = 0;
                for (int now = 0; now < 200; now += 10)
                {
                    client.Update(now);
                    came += gate.LetIn(now).Count;
                }
                Assert.Equal(isIn ? 1 : 0, came);
            }
        }

        [Fact]
        public async Task A_wrong_number_is_no_way()
        {
            foreach (string host in new[] { "steam:", "steam:0", "steam:-5", "steam:x", "steam:99999999999999999999999", "steam: 5" })
            {
                using var client = new RoomClient(new Uri("http://127.0.0.1:1"), () => Task.FromResult("x"), new Says(host));
                var asked = client.AskForSeat(7);
                for (int i = 0; i < 400 && !asked.IsDone; i++, await Task.Delay(5)) client.Update(i * 5);
                Assert.Equal((RoomProblem.Misunderstood, null), (asked.Problem, asked.Seat));
            }
        }

        private sealed class Says(string host) : HttpMessageHandler
        {
            protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken stop) => Task.FromResult(new HttpResponseMessage
            {
                Content = new StringContent(request.RequestUri!.AbsolutePath.EndsWith("sessions") ? $"{{\"session\":\"{new string('a', 64)}\"}}"
                    : $"{{\"outcome\":\"Done\",\"host\":\"{host}\",\"port\":1,\"matchId\":\"7\",\"seat\":0,\"token\":\"{new string('a', 64)}\"}}"),
            });
        }
    }
}
