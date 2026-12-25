using Relay.Content;
using Relay.DevNet;
using Relay.Protocol;
using Relay.Server;
using Relay.Sim;

namespace Relay.Client.Tests
{
    /// <summary>T-091: the server says who is who, and the client goes by it. The real server and the real client, over a line with a delay.</summary>
    public class LineUpTests
    {
        private const HeroKind Jinwoo = HeroKind.Jinwoo, Braum = HeroKind.Braum, Kite = HeroKind.Kite;

        private sealed class Rig
        {
            private readonly List<(MatchClient Client, MemoryChannel Channel)> _clients = new();
            private readonly int _oneWayMs;

            public Rig(string heroes, bool hasBots = false, bool isPractice = false, int players = 1, int oneWayMs = 30)
            {
                _oneWayMs = oneWayMs;
                var map = hasBots ? MatchMaps.FullCrossroads : null;
                Host = new MatchHost(new MatchSettings { MatchId = 7, StartPlayers = players, Map = map, Heroes = HeroPicks.Of(heroes, isPractice), Bots = hasBots ? BotSkill.Regular : null }, Log.Add);
            }

            public MatchHost Host { get; }
            public List<string> Log { get; } = new();
            public long Now { get; private set; }

            /// <summary>As the game does it: it guesses six Jinwoos and knows no better before the server has answered.</summary>
            public MatchClient Join(int seat, string name = "")
            {
                var (near, far) = MemoryChannel.CreatePair(new LinkConditions(_oneWayMs), (ulong)_clients.Count + 1);
                Host.Add(far);
                var guess = Enumerable.Repeat(JinwooKit.Hero, WorldState.SeatCount).ToArray();
                var client = new MatchClient(near, 7, seat, new OwnHeroRules(guess, Host.Map?.Map, isNamedByServer: true), name);
                _clients.Add((client, near));
                Run(400);
                Assert.Equal(ClientStatus.Playing, client.Status);
                return client;
            }

            public void Leave(MatchClient client)
            {
                client.Close();
                Run(200);
            }

            public void Run(int ms, Action? everyFrame = null)
            {
                for (long end = Now + ms; Now < end;)
                {
                    Now += 5;
                    foreach (var (client, _) in _clients) client.Update(Now);
                    everyFrame?.Invoke();
                    Host.Advance(Now);
                }
            }
        }

        private static string Told(MatchClient client) => string.Join(" | ", client.State.LineUp!.Seats.Select((s, i) => $"{LineUp.TeamOf(i)} {s.Hero} {s.Holder} {s.Name}".TrimEnd()));

        [Fact]
        public void Everybody_knows_who_is_who()
        {
            var rig = new Rig("jinwoo,braum,kite", hasBots: true, players: 2);
            var jo = rig.Join(0, " Jo ");
            Assert.Equal("Blue Jinwoo Player Jo | Blue Braum Nobody | Blue Kite Nobody | Red Jinwoo Nobody | Red Braum Nobody | Red Kite Nobody", Told(jo));
            var li = rig.Join(4);
            const string all = "Blue Jinwoo Player Jo | Blue Braum Bot | Blue Kite Bot | Red Jinwoo Bot | Red Braum Player Player 5 | Red Kite Bot";
            Assert.Equal((all, all), (Told(jo), Told(li)));

            // He leaves, a bot comes, and he comes back under another name. The other one hears of each.
            rig.Leave(li);
            Assert.Equal(all.Replace("Player Player 5", "Nobody"), Told(jo));
            rig.Run(6_000);
            Assert.Equal(all.Replace("Player Player 5", "Bot"), Told(jo));
            var back = rig.Join(4, "<b>Li</b>");
            Assert.Equal(all.Replace("Player 5", "bLi/b"), Told(jo));
            Assert.Equal(Told(jo), Told(back));
            Assert.All(rig.Host.World.Heroes, h => Assert.Equal(h.Team, LineUp.TeamOf(h.Seat)));

            // Nobody who has only a name got into the log, which may be kept.
            Assert.DoesNotContain(rig.Log, line => line.Contains("Jo") || line.Contains("Li"));
        }

        /// <summary>It is said when it changes, and not on every tick.</summary>
        [Fact]
        public void Says_it_once()
        {
            var host = new MatchHost(new MatchSettings { MatchId = 7, StartPlayers = 1, Map = null, Heroes = HeroPicks.Of("kite,braum,jinwoo") });
            var (near, far) = MemoryChannel.CreatePair(LinkConditions.Perfect, 1);
            host.Add(far);
            var heard = new List<Message>();
            for (int now = 0; now < 5_000; now += 5)
            {
                near.Poll(now);
                if (now == 50) Send(new JoinMessage(GameVersion.Build, GameVersion.RulesHash, 7, SeatToken.For(1)));
                while (near.TryReceive(out var bytes))
                {
                    Assert.Equal(MessageRefusal.None, MessageCodec.Decode(bytes.Payload.Span, MessageSender.Server, out var message));
                    heard.Add(message!);
                }
                host.Advance(now);
            }
            Assert.Equal(new[] { Kite, Braum, Jinwoo, Kite, Braum, Jinwoo }, heard.OfType<SeatMessage>().Single().LineUp.Seats.Select(s => s.Hero));
            Assert.Empty(heard.OfType<LineUpMessage>());

            void Send(Message message)
            {
                var buffer = new byte[MessageCodec.MaxMessageBytes];
                Assert.Equal(MessageRefusal.None, MessageCodec.Encode(message, buffer, out int length));
                near.Send(ChannelLane.Reliable, buffer.AsSpan(0, length));
            }
        }

        [Theory]
        [InlineData(0, false)]
        [InlineData(1, false)]
        [InlineData(2, false)]
        [InlineData(2, true)]
        [InlineData(4, true)]
        public void Predicts_the_right_hero(int seat, bool isPractice)
        {
            var rig = new Rig("jinwoo,braum,kite", isPractice: isPractice);
            var client = rig.Join(seat);
            Walk();

            // The one who comes back has a new client that guessed wrong again.
            rig.Run(13_000); // until the dash is ready again
            rig.Leave(client);
            client = rig.Join(seat);
            Walk();

            void Walk()
            {
                Assert.Equal(rig.Host.World.Heroes.Select(h => h.Def), client.Heroes);
                var me = rig.Host.World.Heroes[seat];
                rig.Run(500);
                int corrections = client.Own!.Corrections;
                Vec2 from = client.Own.Position;
                int side = me.Team == Team.Blue ? 1 : -1;
                Assert.True(client.Move(from + new Vec2(side * 30_000, 0)));
                rig.Run(1_000);
                // Kite is a good deal faster than Braum. With the wrong legs every snapshot would correct him.
                long expected = me.Def.SpeedMmPerSec;
                Assert.InRange((client.Own.Position - from).Length, expected * 97 / 100, expected * 103 / 100);

                // His dash goes as far as his own does, and starts when his own does.
                Assert.True(client.Cast(AbilitySlot.E, new Vec2(side * 1_000, 0)));
                Vec2 before = client.Own.Position;
                rig.Run(1_000);
                double dashed = (client.Own.Position - before).Length;
                Assert.True(dashed > expected + 500, $"{dashed} mm");
                Assert.True(client.Own.Corrections - corrections <= 2 && client.Own.Snaps == 0, $"{client.Own.Corrections - corrections} corrections, {client.Own.Snaps} snaps");
                Assert.True(client.Own.IsPredicting, $"{client.Own.LastFault}");
                Assert.True(client.Stop());
                rig.Run(300);
            }
        }

        /// <summary>So that the test above means something: with six Jinwoos from the start script it goes wrong.</summary>
        [Fact]
        public void The_wrong_hero_is_corrected_all_the_time()
        {
            var host = new MatchHost(new MatchSettings { MatchId = 7, StartPlayers = 1, Map = null, Heroes = HeroPicks.Of("kite,kite,kite") });
            var (near, far) = MemoryChannel.CreatePair(new LinkConditions(30), 1);
            host.Add(far);
            var client = new MatchClient(near, 7, 0, new OwnHeroRules(HeroPicks.Of("braum,braum,braum"), null));
            for (int now = 0; now < 3_000; now += 5)
            {
                client.Update(now);
                if (now == 1_000) Assert.True(client.Move(client.Own!.Position + new Vec2(30_000, 0)));
                host.Advance(now);
            }
            Assert.True(client.Own!.Corrections > 10);
        }

        [Theory]
        [InlineData(0)] // missing
        [InlineData(200)] // from a newer game
        [InlineData(255)]
        public void Unknown_hero(int number)
        {
            var channel = new FakeChannel();
            var client = new MatchClient(channel, 7, 1, new OwnHeroRules(Enumerable.Repeat(JinwooKit.Hero, 6).ToArray(), null, isNamedByServer: true));
            client.Update(0);
            channel.FromServer(Snapshots.At(0));
            var seats = Enumerable.Repeat(new SeatEntry(Jinwoo), 6).ToArray();
            seats[5] = new SeatEntry((HeroKind)number, SeatHolder.Bot);
            channel.FromServer(new SeatMessage(1, new LineUp(seats, false)));
            channel.FromServer(Snapshots.At(2));
            client.Update(5);
            Assert.Equal((ClientStatus.Refused, number, null, null), (client.Status, client.State.UnknownHero, client.State.Seat, client.State.JoinRefusal));
            Assert.Equal(ChannelState.Closed, channel.State);
            Assert.Null(client.Heroes);
            Assert.False(client.Move(default));
            int sent = channel.Sent.Count;
            for (int now = 10; now < 200; now += 10) client.Update(now);
            Assert.Equal(sent, channel.Sent.Count);
        }

        /// <summary>A server with kits that no hero has says so, and a game leaves it. A test or tool that brings the kits itself plays on.</summary>
        [Fact]
        public void A_server_that_does_not_know_its_heroes()
        {
            var made = new HeroDef(4_000, 5_000, 500, JinwooKit.Hero.Basic, JinwooKit.Hero.Q, JinwooKit.Hero.W, JinwooKit.Hero.E, JinwooKit.Hero.R);
            foreach (bool isNamed in new[] { true, false })
            {
                var host = new MatchHost(new MatchSettings { MatchId = 7, StartPlayers = 1, Map = null, Heroes = Enumerable.Repeat(made, 6).ToArray() });
                var (near, far) = MemoryChannel.CreatePair(LinkConditions.Perfect, 1);
                host.Add(far);
                var client = new MatchClient(near, 7, 0, new OwnHeroRules(Enumerable.Repeat(made, 6).ToArray(), null, isNamed));
                for (int now = 0; now < 500; now += 5)
                {
                    client.Update(now);
                    host.Advance(now);
                }
                Assert.Equal(isNamed ? ClientStatus.Refused : ClientStatus.Playing, client.Status);
                Assert.Equal(isNamed ? 0 : null, client.State.UnknownHero);
            }
        }

        [Fact]
        public void Nobody_changes_his_hero()
        {
            var channel = new FakeChannel();
            var client = new MatchClient(channel, 7, 0, new OwnHeroRules(Enumerable.Repeat(JinwooKit.Hero, 6).ToArray(), null, isNamedByServer: true));
            client.Update(0);
            LineUp Six(HeroKind hero, bool isPractice, SeatHolder holder) => new(Enumerable.Repeat(new SeatEntry(hero, holder), 6).ToArray(), isPractice);
            channel.FromServer(new LineUpMessage(Six(Kite, false, SeatHolder.Bot))); // before the seat it is about nothing
            channel.FromServer(new SeatMessage(0, Six(Braum, false, SeatHolder.Nobody)));
            channel.FromServer(new LineUpMessage(Six(Kite, false, SeatHolder.Bot)));
            channel.FromServer(new LineUpMessage(Six(Braum, true, SeatHolder.Bot)));
            client.Update(5);
            Assert.All(client.State.LineUp!.Seats, s => Assert.Equal((Braum, SeatHolder.Nobody), (s.Hero, s.Holder)));
            channel.FromServer(new LineUpMessage(Six(Braum, false, SeatHolder.Bot)));
            client.Update(10);
            Assert.All(client.State.LineUp!.Seats, s => Assert.Equal(SeatHolder.Bot, s.Holder));
        }
    }
}
