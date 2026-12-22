using Relay.Client;
using Relay.DevNet;
using Relay.Protocol;
using Relay.Server;
using Relay.Sim;

namespace Relay.Tools.Tests
{
    public class DuelTests
    {
        private const ulong MatchId = 7;

        [Fact]
        public void Client_and_server_mean_the_same_version()
        {
            Assert.Equal(HostVersion.Build, ClientVersion.Build);
            Assert.Equal(HostVersion.RulesHash, ClientVersion.RulesHash);
        }

        [Theory]
        [InlineData(1UL)]
        [InlineData(2UL)]
        [InlineData(3UL)]
        [InlineData(4UL)]
        public void Everyone_agrees_on_hp(ulong seed)
        {
            // 140 ms round trip, 2% loss.
            var link = new LinkConditions(delayMs: 70, jitterMs: 10, lossPerThousand: 20, reorderPerThousand: 10);
            var host = new MatchHost(new MatchSettings { MatchId = MatchId, StartPlayers = 2 });
            var players = new[] { 0, 3 }.Select(seat =>
            {
                var (client, server) = MemoryChannel.CreatePair(link, seed * 100 + (ulong)seat);
                host.Add(server);
                return new Player(new MatchClient(client, MatchId, seat));
            }).ToArray();

            for (long now = 0; now < 90_000 && host.State != HostState.Done; now += 5)
            {
                foreach (var player in players) player.Update(now);
                host.Advance(now);
            }

            Assert.Equal(HostState.Done, host.State);
            Assert.Equal(MatchOutcome.BlueWins, host.Result!.Outcome);
            var hp = host.World.Heroes.Select(h => h.Hp).ToArray();
            Assert.Equal(new[] { 1200, 1200, 1200, 0, 1200, 1200 }, hp);
            foreach (var player in players)
            {
                Assert.Equal(ClientStatus.Finished, player.Client.Status);
                Assert.Equal(host.World.Tick, player.Client.State.Newest!.Tick);
                Assert.Equal(hp, player.Client.State.Newest.Heroes.Select(h => h.Hp));

                // Twelve hits of 100, each heard of exactly once.
                var hits = player.Events.Where(e => e.Kind == SimEventKind.Damage).ToList();
                Assert.Equal(12, hits.Count);
                Assert.Equal(12, hits.Select(e => e.CastId).Distinct().Count());
                Assert.Equal(1200, hits.Sum(e => e.Amount));
                Assert.Equal(player.Events.Count, player.Events.Select(e => e.Number).Distinct().Count());
            }
            Assert.Equal(ReplayOutcome.Match, ReplayVerifier.Verify(host.ToReplay(), RulesVersion.Current).Outcome);
        }

        private sealed class Player
        {
            private readonly DuelBot _bot;

            public Player(MatchClient client)
            {
                Client = client;
                _bot = new DuelBot(client);
            }

            public MatchClient Client { get; }
            public List<CombatEventMessage> Events { get; } = new();

            public void Update(long now)
            {
                Client.Update(now);
                while (Client.State.TryTakeEvent(out var e)) Events.Add(e!);
                _bot.Think();
            }
        }
    }
}
