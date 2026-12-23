using System.Net;
using System.Text;
using Relay.Client.Rooms;
using Relay.Protocol;

namespace Relay.Client.Tests.Rooms
{
    public class RoomClientTests
    {
        private static readonly string[] Heroes = { "kite", "braum", "jinwoo" };

        /// <summary>The whole way over the real service, twice: open, join, choose, ready, pick, load, play, result, again.</summary>
        [Fact]
        public async Task Six_friends()
        {
            await using var place = await Place.OpenAsync();
            var friends = new[] { "Mia", "Tom", "Ali", "Zoe", "Ben", "Ida" }.Select(n => new Friend(place.Address, n)).ToArray();
            var mia = friends[0];
            Assert.Equal(RoomClientStatus.Connecting, mia.Client.Status);
            Assert.Equal(RoomOutcome.Done, (await mia.DoneAsync(mia.Client.Open())).Outcome); // pressed before there was a line
            string typed = $" {mia.Room.Code[..3].ToLowerInvariant()}-{mia.Room.Code[3..]}\n";
            foreach (var friend in friends[1..]) Assert.Equal(RoomOutcome.Done, (await friend.DoneAsync(friend.Client.Join(typed))).Outcome);
            await AllAsync(() => friends.All(f => f.Room.Seats.All(s => s.Kind == SeatKind.Player)), "six in the room");
            Assert.Equal(friends.Select(f => f.Name), mia.Room.Seats.Select(s => mia.Client.NameOf(s.Guest)!));
            Assert.Equal((RoomSide.East, RoomRole.Jungle), (mia.Room.Seats[4].Side, mia.Room.Seats[4].Role));
            Assert.Null(mia.Client.NameOf(0));

            // Tom and Ben change seats, and only the leader may start.
            Assert.Equal(RoomOutcome.Done, await friends[1].DoAsync(RoomAction.AskSwap, seat: 4));
            await AllAsync(() => friends[4].Room.Swaps.Count == 1, "the question");
            Assert.InRange(friends[4].Client.MsUntil(friends[4].Room.Swaps[0].EndsAtMs), 10_000, 15_000);
            Assert.Equal(RoomOutcome.Done, await friends[4].DoAsync(RoomAction.AcceptSwap, seat: friends[4].Room.Swaps[0].FromSeat));
            await AllAsync(() => friends[1].Room.YourSeat == 4 && friends[4].Room.YourSeat == 1, "the change");
            Assert.Equal(RoomOutcome.OnlyTheLeader, await friends[1].DoAsync(RoomAction.StartCheck));

            ulong first = await PlayAsync(friends);
            Assert.Equal(RoomOutcome.Done, await friends[5].DoAsync(RoomAction.Leave));
            Assert.Equal((null, RoomGoodbye.Left, false), (friends[5].Client.Room, friends[5].Client.Goodbye, friends[5].Client.IsForgotten));
            var five = friends[..5];
            foreach (var friend in five) Assert.Equal(RoomOutcome.Done, await friend.DoAsync(RoomAction.PlayAgain));
            await AllAsync(() => five.All(f => f.Room.Phase == RoomPhase.Open), "open again");
            Assert.Equal(RoomOutcome.Done, await mia.DoAsync(RoomAction.FillWithBots));
            ulong second = await PlayAsync(five);
            Assert.NotEqual(first, second);
            Assert.Equal(RoomProblem.NoSuchMatch, (await friends[5].DoneAsync(friends[5].Client.AskForResult(second))).Problem);
            Assert.Equal(RoomProblem.NoSuchMatch, (await friends[5].DoneAsync(friends[5].Client.AskForSeat(second))).Problem);
            Assert.All(friends, f => Assert.InRange(f.Wire.Most, 1, 2)); // some systems open no more connections to one address
            foreach (var friend in friends) friend.Dispose();

            Task AllAsync(Func<bool> isSo, string what) => Friend.UntilAsync(friends, isSo, what);

            async Task<ulong> PlayAsync(Friend[] who)
            {
                Assert.Equal(RoomOutcome.Done, await mia.DoAsync(RoomAction.StartCheck));
                await AllAsync(() => who.All(f => f.Room.Phase == RoomPhase.ReadyCheck), "the check");
                foreach (var friend in who[1..]) Assert.Equal(RoomOutcome.Done, await friend.DoAsync(RoomAction.Accept));
                await AllAsync(() => who.All(f => f.Room.Phase == RoomPhase.Picking), "picking");
                Assert.InRange(mia.Client.MsUntil(mia.Room.EndsAtMs!.Value), 25_000, 35_000);
                foreach (var friend in who)
                {
                    var hover = Enumerable.Range(0, 9).Select(i => friend.Client.Do(RoomAction.PreviewHero, hero: Heroes[i % 3])).ToArray();
                    await friend.DoneAsync(hover[^1]);
                    Assert.All(hover[1..^1], p => Assert.Equal(RoomProblem.Replaced, p.Problem));
                    Assert.Equal(RoomOutcome.Done, await friend.DoAsync(RoomAction.LockHero, hero: Heroes[friend.Room.YourSeat % 3]));
                }
                await AllAsync(() => who.All(f => f.Room.Phase == RoomPhase.Loading), "loading");
                ulong match = mia.Room.MatchId!.Value;
                var seats = who.Select(f => f.Client.AskForSeat(match)).ToArray();
                await AllAsync(() => seats.All(s => s.IsDone), "the way in");
                foreach (var (friend, seat) in who.Zip(seats)) friend.Enter(seat.Seat!);
                Assert.Null((await mia.DoneAsync(mia.Client.AskForResult(match))).Outcome);
                await AllAsync(() => who.All(f => f.Match!.Status == ClientStatus.Finished && f.Room.Phase == RoomPhase.Results), "the end");
                foreach (var friend in who)
                {
                    Assert.Equal(friend.Room.YourSeat, friend.Match!.Seat);
                    Assert.Equal(friend.Name, friend.Match.State.LineUp!.Seats[friend.Match.Seat].Name);
                    var result = await friend.DoneAsync(friend.Client.AskForResult(match));
                    Assert.Equal((RoomProblem.None, MatchOutcome.Draw, 90), (result.Problem, result.Outcome, result.Tick));
                    Assert.Null(friend.Room.Winner);
                }
                return match;
            }
        }

        /// <summary>Whatever the line does, a press counts once, and in the end the window shows what is true.</summary>
        [Fact]
        public async Task Bad_lines()
        {
            await using var place = await Place.OpenAsync();
            using var mia = new Friend(place.Address, "Mia");
            await mia.DoneAsync(mia.Client.Open());

            // The press arrives and its answer is lost, twice. It still counts once: a second "take a seat" at once would be too soon.
            int lost = 0;
            mia.Wire.Fault = async (request, real) =>
            {
                var answer = await real();
                if (request.Method != HttpMethod.Post || lost++ >= 2) return answer;
                throw new HttpRequestException("cut");
            };
            Assert.Equal(RoomOutcome.Done, await mia.DoAsync(RoomAction.TakeSeat, seat: 5));
            Assert.Equal((3, 5), (lost, mia.Room.YourSeat));
            Assert.Single(mia.Wire.Sent.Where(s => s.Contains("TakeSeat")).Distinct());

            // Two presses stay in order, also when the first one has to be sent again. And leaving is only over when the service has said so.
            await Task.Delay(1100);
            lost = 1;
            string code = mia.Room.Code;
            var leave = mia.Client.Do(RoomAction.Leave);
            var open = mia.Client.Open();
            await mia.DoneAsync(open);
            Assert.Equal((RoomOutcome.Done, RoomOutcome.Done), (leave.Outcome, open.Outcome));
            Assert.NotEqual(code, mia.Room.Code);

            // An older picture comes after a newer one: the old one does not count.
            await mia.UntilAsync(() => mia.Client.Status == RoomClientStatus.Online, "online");
            var free = new TaskCompletionSource();
            bool isStuck = false;
            mia.Wire.Fault = async (request, real) =>
            {
                var answer = await real();
                if (request.Method == HttpMethod.Get && answer.StatusCode == HttpStatusCode.OK && !isStuck)
                {
                    isStuck = true;
                    await free.Task;
                }
                return answer;
            };
            int asked = Questions();
            Assert.Equal(RoomOutcome.Done, await mia.DoAsync(RoomAction.AddBot, seat: 1));
            await mia.UntilAsync(() => Questions() > asked, "the next question");
            await Task.Delay(200);
            Assert.Equal(RoomOutcome.Done, await mia.DoAsync(RoomAction.AddBot, seat: 2));
            await mia.UntilAsync(() => isStuck, "an answer on its way");
            Assert.Equal(RoomOutcome.Done, await mia.DoAsync(RoomAction.FillWithBots));
            free.SetResult();
            for (int i = 0; i < 40; i++)
            {
                await mia.UntilAsync(() => true, "");
                Assert.All(mia.Room.Seats.Skip(1), s => Assert.Equal(SeatKind.Bot, s.Kind));
                await Task.Delay(5);
            }

            // No line at all: it says so, shows the last that it knew, and gives up on a press after a while.
            mia.Wire.Fault = (_, _) => throw new HttpRequestException("no route");
            var hopeless = mia.Client.Do(RoomAction.ClearSeat, seat: 1);
            await mia.UntilAsync(() => mia.Client.Status == RoomClientStatus.LineLost, "that it notices", 10);
            Assert.False(hopeless.IsDone);
            mia.Ahead += 15_000;
            await mia.DoneAsync(hopeless);
            Assert.Equal((null, RoomProblem.NoAnswer), (hopeless.Outcome, hopeless.Problem));
            Assert.Equal(SeatKind.Bot, mia.Room.Seats[1].Kind);
            mia.Wire.Fault = null;
            await mia.UntilAsync(() => mia.Client.Status == RoomClientStatus.Online, "that the line is back", 15);

            // A service that takes the question and never answers.
            mia.Wire.Fault = async (_, _) =>
            {
                await Task.Delay(-1);
                return null!;
            };
            await mia.UntilAsync(() => Later() && mia.Client.Status == RoomClientStatus.LineLost, "that silence counts", 20);
            Assert.EndsWith("took too long", mia.Client.LastFault);
            mia.Wire.Fault = null;
            await mia.UntilAsync(() => Later() && mia.Client.Status == RoomClientStatus.Online, "that the line is back", 20);

            // Started anew it knows nothing of rooms. Its clock begins again, and news still count.
            await place.StopAsync();
            await mia.UntilAsync(() => mia.Client.Status == RoomClientStatus.LineLost, "that the service is gone");
            Assert.NotNull(mia.Client.Room);
            await place.StartAgainAsync();
            await mia.UntilAsync(() => mia.Client.Status == RoomClientStatus.Online, "the new service");
            Assert.Equal((null, true), (mia.Client.Room, mia.Client.IsForgotten));
            Assert.Equal(RoomOutcome.NotInARoom, await mia.DoAsync(RoomAction.StartCheck));
            Assert.Equal(RoomOutcome.Done, (await mia.DoneAsync(mia.Client.Open())).Outcome);
            Assert.False(mia.Client.IsForgotten);

            // Its clock runs faster, so that nobody has to wait.
            bool Later() => (mia.Ahead += 50) > 0;

            int Questions() => mia.Wire.Sent.Count(s => s.StartsWith("GET"));
        }

        /// <summary>His press and a question for news, answered in one millisecond: what he has just done is what he sees.</summary>
        [Fact]
        public async Task In_the_same_millisecond()
        {
            await using var place = await Place.OpenAsync();
            using var mia = new Friend(place.Address, "Mia");
            mia.Wire.Fault = async (_, real) =>
            {
                var answer = await real();
                string text = System.Text.RegularExpressions.Regex.Replace(await answer.Content.ReadAsStringAsync(), "\"nowMs\":\\d+", "\"nowMs\":5");
                answer.Content = new StringContent(text, Encoding.UTF8, "application/json");
                return answer;
            };
            await mia.UntilAsync(() => mia.Client.Status == RoomClientStatus.Online, "online");
            Assert.Null(mia.Client.Room);
            Assert.Equal(RoomOutcome.Done, (await mia.DoneAsync(mia.Client.Open())).Outcome);
            Assert.NotNull(mia.Client.Room);
            Assert.Equal(RoomOutcome.Done, await mia.DoAsync(RoomAction.FillWithBots));
            Assert.Equal(SeatKind.Bot, mia.Room.Seats[5].Kind);
            Assert.Equal(RoomOutcome.Done, await mia.DoAsync(RoomAction.Leave));
            Assert.Equal((null, RoomGoodbye.Left), (mia.Client.Room, mia.Client.Goodbye));
        }

        /// <summary>Everything that it can answer instead of a room, and nonsense.</summary>
        [Fact]
        public async Task Refusals()
        {
            await using var place = await Place.OpenAsync();
            using var stranger = new Friend(place.Address, "Eve", "a lie");
            var open = stranger.Client.Open();
            await stranger.DoneAsync(open);
            Assert.Equal((RoomClientStatus.Refused, RoomProblem.WrongProof, RoomProblem.WrongProof), (stranger.Client.Status, stranger.Client.Problem, open.Problem));
            int sent = stranger.Wire.Sent.Count;
            stranger.Ahead += 60_000;
            await stranger.UntilAsync(() => stranger.Client.Open().IsDone, "at once");
            Assert.Equal(sent, stranger.Wire.Sent.Count);

            using var old = new Friend(place.Address, "Old");
            old.Wire.Fault = (_, _) => Say(HttpStatusCode.Conflict, "{\"why\":\"WrongVersion\"}");
            await old.UntilAsync(() => old.Client.Status == RoomClientStatus.Refused, "the version");
            Assert.Equal(RoomProblem.WrongVersion, old.Client.Problem);

            using var many = new Friend(place.Address, "Many");
            many.Wire.Fault = (_, _) => Say(HttpStatusCode.TooManyRequests, "{\"why\":\"TooManyFromHere\"}");
            await many.UntilAsync(() => many.Client.Problem == RoomProblem.TooManyFromHere, "the address");
            many.Wire.Fault = null;
            many.Ahead += 5_000;
            await many.UntilAsync(() => many.Client.Status == RoomClientStatus.Online, "that it tries again", 10);

            using var mia = new Friend(place.Address, "Mia");
            Assert.Equal(RoomOutcome.NoSuchCode, (await mia.DoneAsync(mia.Client.Join("BCDFGH"))).Outcome);
            Assert.Equal(RoomOutcome.NoSuchCode, (await mia.DoneAsync(mia.Client.Join("\ud800\"} \u0000é"))).Outcome);
            foreach (var (status, text, problem) in new[]
            {
                (HttpStatusCode.ServiceUnavailable, "{\"why\":\"TooManyRooms\"}", RoomProblem.TooManyRooms),
                (HttpStatusCode.ServiceUnavailable, "{\"why\":\"ServiceIsEnding\"}", RoomProblem.ServiceIsEnding),
                (HttpStatusCode.BadRequest, "", RoomProblem.Misunderstood),
                (HttpStatusCode.OK, "<html>", RoomProblem.Misunderstood),
                (HttpStatusCode.OK, "{\"outcome\":\"7\"}", RoomProblem.Misunderstood),
                (HttpStatusCode.OK, "{\"outcome\":\"Done\",\"goodbye\":\"None\",\"room\":{\"code\":\"X\"},\"names\":[],\"nowMs\":1,\"isEnding\":false}", RoomProblem.Misunderstood),
                (HttpStatusCode.OK, new string('[', 5000), RoomProblem.Misunderstood),
            })
            {
                mia.Wire.Fault = (request, real) => request.Method == HttpMethod.Post ? Say(status, text) : real();
                Assert.Equal((problem, (RoomOutcome?)null), Of(await mia.DoneAsync(mia.Client.Open())));
                Assert.Null(mia.Client.Room);
            }
            // Almost right is not right.
            foreach (var (from, to) in new[]
            {
                ("\"outcome\":\"Done\"", "\"outcome\":\"0\""), ("\"outcome\":\"Done\"", "\"outcome\":\"77\""), ("\"outcome\":\"Done\"", "\"outcome\":\"Party\""), ("\"yourSeat\":0", "\"yourSeat\":6"),
                ("\"seat\":5", "\"seat\":4"), ("\"phase\":\"Open\"", "\"phase\":null"), ("\"nowMs\":", "\"now\":"),
            })
            {
                using var ali = new Friend(place.Address, "Ali");
                await ali.UntilAsync(() => ali.Client.Status == RoomClientStatus.Online, "online");
                bool isChanged = false;
                ali.Wire.Fault = async (request, real) =>
                {
                    var answer = await real();
                    string text = await answer.Content.ReadAsStringAsync();
                    if (request.Method != HttpMethod.Post || request.RequestUri!.AbsolutePath != "/v1/rooms") return answer;
                    isChanged = text.Contains(from);
                    return await Say(HttpStatusCode.OK, text.Replace(from, to));
                };
                Assert.Equal((RoomProblem.Misunderstood, (RoomOutcome?)null), Of(await ali.DoneAsync(ali.Client.Open())));
                Assert.True(isChanged, from);
                ali.Wire.Fault = null;
                await ali.UntilAsync(() => ali.Client.Room != null, "the room");
                await ali.DoAsync(RoomAction.Leave);
            }
            foreach (string matchId in new[] { "8", "-7", "7.0", "" })
            {
                mia.Wire.Fault = (request, real) => request.Method == HttpMethod.Post
                    ? Say(HttpStatusCode.OK, $"{{\"outcome\":\"Done\",\"host\":\"127.0.0.1\",\"port\":1,\"matchId\":\"{matchId}\",\"seat\":0,\"token\":\"{new string('a', 64)}\",\"lifeMs\":1}}") : real();
                var way = await mia.DoneAsync(mia.Client.AskForSeat(7));
                Assert.Equal((RoomProblem.Misunderstood, null), (way.Problem, way.Seat));
            }

            // Busy, or broken for a moment: it comes back by itself.
            int times = 0;
            mia.Wire.Fault = (request, real) => request.Method == HttpMethod.Post && times++ < 2 ? Say(times == 1 ? HttpStatusCode.TooManyRequests : HttpStatusCode.InternalServerError, "") : real();
            Assert.Equal((RoomProblem.None, RoomOutcome.Done), Of(await mia.DoneAsync(mia.Client.Open())));

            // Nonsense as news is no news, and it is not Online.
            mia.Wire.Fault = (request, real) => request.Method == HttpMethod.Get ? Say(HttpStatusCode.OK, "{}") : real();
            mia.Client.Do(RoomAction.FillWithBots);
            await mia.UntilAsync(() => mia.Client.Problem == RoomProblem.Misunderstood, "nonsense");
            Assert.Equal(RoomClientStatus.LineLost, mia.Client.Status);
            Assert.NotNull(mia.Client.Room);
            mia.Wire.Fault = null;
            await mia.UntilAsync(() => mia.Client.Status == RoomClientStatus.Online, "sense again");

            // The real word that it will end.
            _ = place.EndAsync();
            await mia.UntilAsync(() => mia.Client.IsEnding, "the end");
            Assert.Equal((RoomProblem.ServiceIsEnding, null), Of(await mia.DoneAsync(mia.Client.Do(RoomAction.StartCheck))));

            static (RoomProblem, RoomOutcome?) Of(RoomPress press) => (press.Problem, press.Outcome);

            static Task<HttpResponseMessage> Say(HttpStatusCode status, string text) =>
                Task.FromResult(new HttpResponseMessage(status) { Content = new StringContent(text, Encoding.UTF8, "application/json") });
        }

        /// <summary>Two windows of one person would sign each other out for ever. One gives in and says so.</summary>
        [Fact]
        public async Task The_same_person_twice()
        {
            await using var place = await Place.OpenAsync();
            using var one = new Friend(place.Address, "Mia");
            using var two = new Friend(place.Address, "Mia");
            var both = new[] { one, two };
            await Friend.UntilAsync(both, () => both.Any(f => f.Client.Status == RoomClientStatus.Refused), "that one gives in", 40);
            var loser = both.First(f => f.Client.Status == RoomClientStatus.Refused);
            Assert.Equal(RoomProblem.SignedInElsewhere, loser.Client.Problem);
            var winner = both.Single(f => f != loser);
            Assert.Equal(RoomOutcome.Done, (await winner.DoneAsync(winner.Client.Open())).Outcome);
        }

        /// <summary>A service that is started anew again and again is not another window.</summary>
        [Fact]
        public async Task A_service_that_dies_again_and_again()
        {
            await using var place = await Place.OpenAsync();
            using var mia = new Friend(place.Address, "Mia");
            await mia.UntilAsync(() => mia.Client.Status == RoomClientStatus.Online, "online");
            for (int i = 0; i < 5; i++)
            {
                await Task.Delay(700);
                int before = mia.Wire.Received.Count(r => r.Contains("\"session\""));
                await place.StopAsync();
                await place.StartAgainAsync();
                await mia.UntilAsync(() => mia.Client.Status == RoomClientStatus.Refused || mia.Client.Status == RoomClientStatus.Online && mia.Wire.Received.Count(r => r.Contains("\"session\"")) > before, "the next one", 30);
                Assert.Equal(RoomClientStatus.Online, mia.Client.Status);
            }
        }

        /// <summary>The game crashes while he picks, and he starts it again. The service remembers the last of his previews.</summary>
        [Fact]
        public async Task A_new_window_while_picking()
        {
            await using var place = await Place.OpenAsync();
            using var old = new Friend(place.Address, "Mia");
            using var tom = new Friend(place.Address, "Tom");
            await old.DoneAsync(old.Client.Open());
            await tom.DoneAsync(tom.Client.Join(old.Room.Code));
            await old.UntilAsync(() => old.Room.Seats[1].Kind == SeatKind.Player, "Tom");
            await old.DoAsync(RoomAction.FillWithBots);
            await old.DoAsync(RoomAction.StartCheck);
            await tom.UntilAsync(() => tom.Room.Phase == RoomPhase.ReadyCheck, "the check");
            await tom.DoAsync(RoomAction.Accept);
            await old.UntilAsync(() => old.Room.Phase == RoomPhase.Picking, "picking");
            for (int i = 0; i < 5; i++) Assert.Equal(RoomOutcome.Done, await old.DoAsync(RoomAction.PreviewHero, hero: Heroes[i % 2]));
            old.Dispose();

            using var mia = new Friend(place.Address, "Mia");
            await mia.UntilAsync(() => mia.Client.Room != null, "back");
            foreach (string hero in Heroes)
            {
                Assert.Equal(RoomOutcome.Done, await mia.DoAsync(RoomAction.PreviewHero, hero: hero));
                Assert.Equal(hero, mia.Room.Seats[0].Hero);
            }
        }

        /// <summary>Real answers, broken by chance, and texts that .NET's own reader falls over. Never more than "misunderstood".</summary>
        [Fact]
        public async Task Broken_answers()
        {
            await using var place = await Place.OpenAsync();
            using var mia = new Friend(place.Address, "Mia");
            await mia.DoneAsync(mia.Client.Open());
            string good = mia.Wire.Received.Last(r => r.Contains("\"seats\""));
            string[] bits = { "null", "-9223372036854775808", "9223372036854775807", "1e400", "\"\\ud800\"", "\"\\", "\\u12", "[]", "{}", "[[[[[[[[[[[[[[[[[[[[", "\"__type\":\"x\",", "\"\":1,", "}", "]", ",", "NaN" };
            var random = new Random(5);
            int broken = 0;
            foreach (string text in new[] { "", "\"\\", "{\"a\":\"\\", "{\"a\":\"\\u12", "\"\\u" }.Concat(Enumerable.Range(0, 20_000).Select(_ => Break())))
            {
                try { new RoomPress("", null, 0).Read(JsonNode.Parse(Encoding.UTF8.GetBytes(text))); }
                catch (FormatException) { broken++; }
            }
            Assert.InRange(broken, 5_000, 20_004);

            // The same through the front door, as an answer and as a refusal.
            foreach (var status in new[] { HttpStatusCode.OK, HttpStatusCode.BadRequest })
            {
                mia.Wire.Fault = (request, real) => request.Method == HttpMethod.Post ? Task.FromResult(new HttpResponseMessage(status) { Content = new StringContent("{\"why\":\"\\") }) : real();
                Assert.Equal(RoomProblem.Misunderstood, (await mia.DoneAsync(mia.Client.Do(RoomAction.FillWithBots))).Problem);
            }

            // Times that nobody can calculate with, and the picture goes on afterwards.
            foreach (string field in new[] { "nowMs", "endsAtMs", "leaderPassesAtMs" })
            foreach (string time in new[] { "9223372036854775807", "-1", "-9223372036854775808", "400000000000" })
            {
                bool isChanged = false;
                mia.Wire.Fault = async (request, real) =>
                {
                    var answer = await real();
                    string text = await answer.Content.ReadAsStringAsync();
                    if (request.Method != HttpMethod.Post || !text.Contains(field)) return answer;
                    isChanged = true;
                    return new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(System.Text.RegularExpressions.Regex.Replace(text, $"\"{field}\":(null|\\d+)", $"\"{field}\":{time}")) };
                };
                Assert.Equal(RoomProblem.Misunderstood, (await mia.DoneAsync(mia.Client.Do(RoomAction.FillWithBots))).Problem);
                Assert.True(isChanged);
                mia.Wire.Fault = null;
                await mia.UntilAsync(() => mia.Room.Seats[3].Kind == SeatKind.Bot, "the news");
                await mia.DoAsync(RoomAction.ClearSeat, seat: 3);
                Assert.Equal(SeatKind.Empty, mia.Room.Seats[3].Kind);
            }

            string Break()
            {
                string text = good;
                for (int i = random.Next(3); i >= 0; i--)
                {
                    int at = random.Next(text.Length), end = Math.Min(text.Length, at + random.Next(30));
                    text = text[..at] + bits[random.Next(bits.Length)] + text[(random.Next(2) == 0 ? at : end)..];
                }
                return random.Next(4) == 0 ? text[..random.Next(text.Length)] : text;
            }
        }

        [Fact]
        public async Task A_frame_without_news_makes_no_garbage()
        {
            await using var place = await Place.OpenAsync();
            using var mia = new Friend(place.Address, "Mia");
            await mia.DoneAsync(mia.Client.Open());
            // Until its question is held open, and nothing else is under way.
            await mia.UntilAsync(() => mia.Client.Status == RoomClientStatus.Online, "online");
            await mia.UntilAsync(() => mia.Wire.Sent.Count > mia.Wire.Received.Count, "the question");
            for (int i = 0; i < 100; i++, await Task.Delay(5)) await mia.UntilAsync(() => true, "");
            long before = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 1000; i++) mia.Client.Update(0);
            Assert.Equal(0, GC.GetAllocatedBytesForCurrentThread() - before);
        }

        /// <summary>Neither what it shows, nor what it says of a failure, nor its errors hold anything that lets somebody in.</summary>
        [Fact]
        public async Task Says_no_secret()
        {
            await using var place = await Place.OpenAsync();
            using var mia = new Friend(place.Address, "Mia");
            var said = new List<string>();
            await mia.DoneAsync(mia.Client.Open());
            await mia.DoAsync(RoomAction.FillWithBots);
            await mia.DoAsync(RoomAction.StartCheck);
            await mia.DoAsync(RoomAction.LockHero, hero: "kite");
            var asked = await mia.DoneAsync(mia.Client.AskForSeat(mia.Room.MatchId!.Value));
            mia.Enter(asked.Seat!);
            string session = JsonNode(mia.Wire.Received.First(r => r.Contains("\"session\"")), "session"), token = Convert.ToHexString(asked.Seat!.Token.Span);
            string code = mia.Room.Code;
            Assert.Equal(64, session.Length);
            said.AddRange(new object[] { asked, asked.Seat, mia.Client, mia.Room, mia.Match! }.Select(o => o.ToString()!));

            // Failures whose own text holds all of it.
            mia.Wire.Fault = (request, _) => throw new HttpRequestException($"{request.Headers.Authorization} {session} {token} {code} proof of Mia");
            foreach (var request in new RoomRequest[] { mia.Client.Join(code), mia.Client.AskForSeat(asked.MatchId), mia.Client.AskForResult(asked.MatchId) })
            {
                string path = request is RoomPress ? "/join" : request is SeatRequest ? "/connect" : "/result";
                await mia.UntilAsync(() => mia.Client.LastFault?.Contains(path) == true, "a fault");
                Keep();
                said.Add(request.ToString()!);
            }
            await mia.UntilAsync(() => mia.Client.Status == RoomClientStatus.LineLost, "the line", 40);
            Keep();
            foreach (string body in new[] { $"{{\"session\":\"{session}\\n\"}}", $"{{\"session\":\"{session}", $"{{\"outcome\":\"{session}\"}}" })
            {
                using var other = new Friend(place.Address, "Tom");
                other.Wire.Fault = (_, _) => Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(body) });
                await other.UntilAsync(() => other.Client.LastFault != null, "a fault");
                Assert.Equal(RoomProblem.Misunderstood, other.Client.Problem);
                said.Add(other.Client.LastFault!);
            }
            using (var broken = new RoomClient(place.Address, () => throw new InvalidOperationException(session)))
            {
                for (int i = 0; i < 200 && broken.LastFault == null; i++, await Task.Delay(5)) broken.Update(i);
                said.Add(broken.LastFault!);
            }
            said.Add(Assert.Throws<ArgumentException>(() => new RoomClient(new Uri($"http://rooms.example/{session}"), () => Task.FromResult(""))).ToString());
            said.Add(Assert.Throws<ArgumentException>(() => new MatchClient(new FakeChannel(), 7, 0, new byte[300], null)).ToString());

            Assert.All(said, s => Assert.All(new[] { session, token, code, "proof of Mia" }, secret => Assert.DoesNotContain(secret, s, StringComparison.OrdinalIgnoreCase)));
            Assert.Contains(said, s => s.StartsWith("POST /v1/rooms/join: HttpRequestException "));
            // A session goes into its header only, never into an address.
            Assert.All(mia.Wire.Sent, s => Assert.DoesNotContain(session, s));

            void Keep() => said.Add($"{mia.Client.LastFault} {mia.Client.Problem} {mia.Client.Status}");
            static string JsonNode(string text, string name) => System.Text.Json.JsonDocument.Parse(text).RootElement.GetProperty(name).GetString()!;
        }

        [Theory]
        [InlineData("https://rooms.example", true)]
        [InlineData("http://127.0.0.1:47700", true)]
        [InlineData("http://localhost:47700", true)]
        [InlineData("http://rooms.example", false)]
        [InlineData("http://127.0.0.1.rooms.example", false)]
        [InlineData("ftp://127.0.0.1", false)]
        public void A_session_never_goes_over_an_open_line(string address, bool isFine)
        {
            var error = Record.Exception(() => new RoomClient(new Uri(address), () => Task.FromResult("")).Dispose());
            Assert.Equal(isFine, error == null);
        }

        /// <summary>The game compiles its own list of words, so the two could drift apart.</summary>
        [Fact]
        public void Its_words_are_those_of_the_service()
        {
            foreach (var (ours, theirs) in new[]
            {
                (typeof(RoomSide), typeof(Relay.Rooms.RoomSide)), (typeof(RoomRole), typeof(Relay.Rooms.RoomRole)), (typeof(RoomPhase), typeof(Relay.Rooms.RoomPhase)),
                (typeof(RoomAction), typeof(Relay.Rooms.RoomAction)), (typeof(RoomOutcome), typeof(Relay.Rooms.RoomOutcome)), (typeof(RoomGoodbye), typeof(Relay.Rooms.RoomGoodbye)),
                (typeof(RoomNote), typeof(Relay.Rooms.RoomNote)), (typeof(SeatKind), typeof(Relay.Rooms.SeatKind)),
            }) Assert.Equal(Enum.GetNames(theirs), Enum.GetNames(ours));
            foreach (var (ours, theirs) in new[]
            {
                (typeof(RoomView), typeof(Relay.Rooms.RoomView)), (typeof(SeatView), typeof(Relay.Rooms.SeatView)), (typeof(SwapView), typeof(Relay.Rooms.SwapView)),
            }) Assert.Equal(theirs.GetProperties().Select(p => p.Name).Order(), ours.GetProperties().Select(p => p.Name).Order());
            Assert.Equal(new[] { "Done", "Starting", "NoSuchMatch" }, Enum.GetNames<Relay.Service.ConnectOutcome>());
        }
    }
}
