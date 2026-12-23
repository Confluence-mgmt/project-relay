using System.Diagnostics;
using System.Net;
using Relay.Client;
using Relay.DevNet;
using Relay.Content;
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
            Assert.Equal(new[] { 880, 880, 880, 0, 880, 880 }, hp);
            foreach (var player in players)
            {
                Assert.Equal(ClientStatus.Finished, player.Client.Status);
                Assert.Equal(host.World.Tick, player.Client.State.Newest!.Tick);
                // The two are next to each other. The rest of the other team stands at its fountain, out of sight.
                bool isBlue = player.Client.Seat == 0;
                Assert.Equal(isBlue ? new[] { 1, 2, 3, 4 } : new[] { 1, 4, 5, 6 }, player.Client.State.Newest.Heroes.Select(h => h.EntityId));
                Assert.All(player.Client.State.Newest.Heroes, h => Assert.Equal(hp[h.EntityId - 1], h.Hp));

                // Eleven hits of 80 (100 against 25 armor), each heard of exactly once.
                var hits = player.Events.Where(e => e.Kind == SimEventKind.Damage).ToList();
                Assert.Equal(11, hits.Count);
                Assert.Equal(11, hits.Select(e => e.CastId).Distinct().Count());
                Assert.Equal(880, hits.Sum(e => e.Amount));
                Assert.Equal(player.Events.Count, player.Events.Select(e => e.Number).Distinct().Count());
            }
            Assert.Equal(ReplayOutcome.Match, ReplayVerifier.Verify(host.ToReplay(), RulesVersion.Current, MatchMaps.Crossroads).Outcome);
        }

        /// <summary>The practice kit, so that Dragon Kick is there from the start.</summary>
        [Theory]
        [InlineData(3UL)]
        [InlineData(7UL)]
        [InlineData(22UL)]
        public void A_duel_with_every_button(ulong seed)
        {
            var match = new BotMatch(new MatchSettings { MatchId = MatchId, Seed = seed, PracticeKit = true }, seed, LinkConditions.Perfect, 0, 3);
            match.Play();
            match.AssertAllAgree();
            Assert.Equal(FinishReason.HeroDefeated, match.Host.Result!.Reason);
            foreach (int seat in new[] { 0, 3 })
                Assert.All(Enum.GetValues<AbilitySlot>(), slot => Assert.True(match.Host.Tally.Casts(seat, slot) > 0, $"seat {seat} never used {slot}\n{match}"));
            Assert.True(match.Host.Tally.Blocks(0) + match.Host.Tally.Blocks(3) > 0, match.ToString());

            // The same seed plays the same duel.
            var again = new BotMatch(new MatchSettings { MatchId = MatchId, Seed = seed, PracticeKit = true }, seed, LinkConditions.Perfect, 0, 3);
            again.Play();
            Assert.Equal(match.Host.ToReplay().ToBytes(), again.Host.ToReplay().ToBytes());
        }

        /// <summary>From the fountains through the jungle into the pit, where they meet, with walls and forest on the way.</summary>
        [Theory]
        [InlineData(3UL)]
        [InlineData(7UL)]
        public void A_duel_on_the_real_map(ulong seed)
        {
            var match = new BotMatch(new MatchSettings { MatchId = MatchId, Seed = seed, PracticeKit = true }, seed, LinkConditions.Perfect, 0, 3);
            Assert.Equal(CrossroadsMap.Spawns, match.Host.World.Heroes.Select(h => h.Position));
            match.Play();
            match.AssertAllAgree();
            Assert.Equal(FinishReason.HeroDefeated, match.Host.Result!.Reason);
            foreach (int seat in new[] { 0, 3 })
                Assert.All(Enum.GetValues<AbilitySlot>(), slot => Assert.True(match.Host.Tally.Casts(seat, slot) > 0, $"seat {seat} never used {slot}\n{match}"));

            // The server's own record: the two came together, and nobody was ever inside a wall, the forest or a core.
            var replay = match.Host.ToReplay();
            Assert.Equal(MatchMaps.Crossroads.Name, replay.MapName);
            bool[] ground = CrossroadsMap.Ground(FallenGates.None);
            var player = new ReplayPlayer(replay, MatchMaps.Crossroads);
            long nearest = long.MaxValue;
            while (!player.IsAtEnd)
            {
                player.Step();
                var heroes = player.World.Heroes;
                nearest = Math.Min(nearest, (heroes[0].Position - heroes[3].Position).Length);
                foreach (var hero in heroes)
                {
                    Vec2 at = hero.Position - CrossroadsMap.GridOrigin;
                    Assert.True(ground[at.Y / NavGrid.CellMm * CrossroadsMap.GridWidth + at.X / NavGrid.CellMm], $"tick {player.World.Tick}: seat {hero.Seat} is in a wall at {hero.Position}");
                }
            }
            Assert.InRange(nearest, 1, 2_800);

            // On open ground the same orders lead elsewhere, so the walls had a part in it.
            var open = new ReplayPlayer(new MatchReplay(replay.RulesVersion, replay.Seed, replay.HeroDefs, replay.FinalTick, replay.Commands, replay.Checksums));
            Assert.NotNull(ReplayVerifier.FirstDifference(new ReplayPlayer(replay, MatchMaps.Crossroads), open));
        }

        [Fact]
        public void Bots_dash_in_and_out()
        {
            int into = 0, away = 0;
            for (ulong seed = 1; seed <= 12; seed++)
            {
                var match = new BotMatch(new MatchSettings { MatchId = MatchId, Seed = seed, PracticeKit = true }, seed, LinkConditions.Perfect, 0, 3);
                match.Play();
                var player = new ReplayPlayer(match.Host.ToReplay(), MatchMaps.Crossroads);
                while (!player.IsAtEnd)
                {
                    foreach (var e in player.Step().Events)
                    {
                        if (e.Kind != SimEventKind.CastStarted || e.Amount != (int)AbilitySlot.E) continue;
                        HeroState me = player.World.Heroes[e.SourceId - 1], foe = player.World.Heroes[3 - me.Seat];
                        if (Vec2.Dot(me.Facing.Offset(1000), foe.Position - me.Position) > 0) into++;
                        else away++;
                    }
                }
            }
            Assert.True(into >= 5 && away >= 5, $"{into} in, {away} out");
        }

        /// <summary>The real kit has no Dragon Kick below level 3, and as soon as the level is there the bots use it.</summary>
        [Fact]
        public void The_real_kit_gets_its_last_button_with_its_level()
        {
            // Two who are not touched until then: their HP is far above what a duel takes away.
            var real = JinwooKit.Hero;
            var tough = new HeroDef(12_000, real.SpeedMmPerSec, real.RadiusMm, real.Basic, real.Q, real.W, real.E, real.R);
            var settings = new MatchSettings { MatchId = MatchId, Heroes = Enumerable.Repeat(tough, WorldState.SeatCount).ToArray(), TickLimit = 100 * Simulation.TicksPerSecond };
            static Simulation Rules(WorldState world) => new Simulation(world, new StageSet { Intake = new LevelThree() }, MatchMaps.Crossroads.Map);
            // Three matches, because a kick needs an opening and one bot may not get any in the time that is left.
            var kicks = new List<Relay.Protocol.CombatEventMessage>();
            for (ulong seed = 5; seed <= 7; seed++)
            {
                var match = new BotMatch(settings, seed, LinkConditions.Perfect, new[] { 0, 3 }, simulation: Rules(new WorldState(seed, settings.Heroes.ToArray())));
                match.Play();
                match.AssertAllAgree(Rules);
                // Each side tells of its own.
                kicks.AddRange(match.Bots.SelectMany(b => b.Events.Where(e => e.SourceId == b.Client.HeroId)).Where(e => e.Kind == SimEventKind.CastStarted && e.Amount == (int)AbilitySlot.R));
            }
            Assert.Equal(new[] { 1, 4 }, kicks.Select(k => k.SourceId).Distinct().Order());
            Assert.All(kicks, k => Assert.True(k.Tick >= LevelThree.Tick));
        }

        /// <summary>There is nothing in a duel to learn from, so here the level comes by the clock.</summary>
        private sealed class LevelThree : ICommandIntake
        {
            public const int Tick = 60 * Simulation.TicksPerSecond;
            private readonly CommandIntake _real = new();

            public void Accept(WorldState world, IReadOnlyList<StampedCommand> arrived, TickData tick)
            {
                if (world.Tick == Tick) foreach (var hero in world.Heroes) hero.RaiseTo(StatTable.UltimateLevel);
                _real.Accept(world, arrived, tick);
            }
        }

        /// <summary>
        /// Two to six players, good and bad connections, both kits. Some play well and some press anything at any moment,
        /// so that casts come at every odd time and place: in the middle of others, on the edge of the map, with no aim.
        /// </summary>
        [Fact]
        public void Random_duels_never_void()
        {
            var kinds = new HashSet<SimEventKind>();
            var used = new HashSet<(bool, AbilitySlot)>();
            var ends = new List<FinishReason>();
            for (ulong seed = 1; seed <= 30; seed++) // a dash out of a fist is rare, and only that is a miss
            {
                var random = new RandomStream(seed, "random-duels");
                int players = 2 + (int)(seed % 5);
                var link = new LinkConditions(delayMs: random.Next(80), jitterMs: random.Next(20), lossPerThousand: random.Next(30), reorderPerThousand: random.Next(20));
                var settings = new MatchSettings { MatchId = MatchId, Seed = seed, StartPlayers = players, PracticeKit = seed % 2 == 0, TickLimit = 120 * Simulation.TicksPerSecond };
                var seats = Enumerable.Range(0, players).Select(i => i / 2 + i % 2 * 3).ToArray();
                var match = new BotMatch(settings, seed, link, seats, mashes: i => (seed / 2 + (ulong)i) % 3 == 0 || seed % 4 == 1);
                match.Play();
                match.AssertAllAgree();
                ends.Add(match.Host.Result!.Reason);
                kinds.UnionWith(match.Bots[0].Events.Select(e => e.Kind));
                foreach (var slot in Enum.GetValues<AbilitySlot>())
                    if (seats.Any(s => match.Host.Tally.Casts(s, slot) > 0)) used.Add((settings.PracticeKit, slot));
            }
            // Every button of both kits. Only the last one of the real kit needs level 3, and nobody rises in a duel.
            Assert.Equal(2 * AbilitySlots.Count - 1, used.Count);
            Assert.DoesNotContain((false, AbilitySlot.R), used);
            // Everything two Jinwoos can do to each other came through.
            Assert.Superset(new HashSet<SimEventKind>
            {
                SimEventKind.AttackStarted, SimEventKind.AttackCancelled, SimEventKind.Damage, SimEventKind.Miss, SimEventKind.CastStarted,
                SimEventKind.CastReleased, SimEventKind.Blocked, SimEventKind.Executed,
            }, kinds);
            Assert.Contains(FinishReason.HeroDefeated, ends);
            Assert.Contains(FinishReason.TimeLimit, ends);
        }

        /// <summary>Six players for 15 minutes on a poor connection, with so much HP that nobody dies. Nothing gets lost or out of step.</summary>
        [Fact]
        public void A_match_of_full_length_agrees()
        {
            var real = JinwooKit.Hero;
            var tough = new HeroDef(900_000, real.SpeedMmPerSec, real.RadiusMm, real.Basic, real.Q, real.W, real.E, real.R);
            var settings = new MatchSettings { MatchId = MatchId, StartPlayers = 6, Heroes = Enumerable.Repeat(tough, WorldState.SeatCount).ToArray(), TickLimit = 15 * 60 * Simulation.TicksPerSecond };
            var match = new BotMatch(settings, 1, new LinkConditions(delayMs: 40, jitterMs: 20, lossPerThousand: 30, reorderPerThousand: 20), new[] { 0, 1, 2, 3, 4, 5 }, mashes: i => i % 2 == 0);
            match.Play();
            match.AssertAllAgree();
            Assert.Equal(settings.TickLimit, match.Host.World.Tick);
        }

        /// <summary>No hero can stun, slow or shield yet. So here the match itself does, now and then, and the bots play on.</summary>
        [Fact]
        public void Every_kind_of_event_gets_through()
        {
            var kinds = new HashSet<SimEventKind>();
            for (ulong seed = 1; seed <= 8; seed++)
            {
                static Simulation Troubled(WorldState world) =>
                    new(world, new CommandIntake(), new MovementStage(), new CombatStage(), new Trouble(), new ProjectileStage(), MatchMaps.Crossroads.Map);
                var simulation = Troubled(new WorldState(seed, Enumerable.Repeat(JinwooKit.Practice, WorldState.SeatCount).ToArray()));
                var settings = new MatchSettings { MatchId = MatchId, StartPlayers = 4, TickLimit = 75 * Simulation.TicksPerSecond };
                var match = new BotMatch(settings, seed, new LinkConditions(delayMs: 40, lossPerThousand: 20), new[] { 0, 3, 1, 4 }, simulation: simulation);
                match.Play();
                match.AssertAllAgree(Troubled); // a replay knows nothing of the trouble
                kinds.UnionWith(match.Bots[0].Events.Select(e => e.Kind));
            }
            // Jinwoo heals nobody: Mira's own tests send that one.
            Assert.Equal(Enum.GetValues<SimEventKind>().Where(k => k != SimEventKind.HealthGained).Order(), kinds.Order());
        }

        /// <summary>
        /// 80 ms delay, counted both ways a player may mean it: there and back, and one way. Every duel must agree and end with a kill.
        /// The buttons are counted over all of them: a bot that wins early may never have needed its dash.
        /// </summary>
        [Theory]
        [InlineData(40)]
        [InlineData(80)]
        public void Duels_on_a_bad_connection(int oneWayMs)
        {
            const int duels = 10;
            var link = new LinkConditions(delayMs: oneWayMs, jitterMs: 10, lossPerThousand: 20, reorderPerThousand: 10);
            var used = new Dictionary<(int Seat, AbilitySlot Slot), int>();
            int withBlock = 0;
            for (ulong seed = 1; seed <= duels; seed++)
            {
                var match = new BotMatch(new MatchSettings { MatchId = MatchId, Seed = seed, PracticeKit = true }, seed, link, 0, 3);
                match.Play();
                match.AssertAllAgree();
                Assert.Equal(FinishReason.HeroDefeated, match.Host.Result!.Reason);
                foreach (int seat in new[] { 0, 3 })
                    foreach (var slot in Enum.GetValues<AbilitySlot>())
                        if (match.Host.Tally.Casts(seat, slot) > 0) used[(seat, slot)] = used.GetValueOrDefault((seat, slot)) + 1;
                // Seeing a hit come and blocking it still works.
                if (match.Host.Tally.Blocks(0) + match.Host.Tally.Blocks(3) > 0) withBlock++;
            }
            string counts = string.Join(", ", used.OrderBy(u => u.Key).Select(u => $"seat {u.Key.Seat} {u.Key.Slot}: {u.Value}")) + $", blocks: {withBlock}";
            foreach (int seat in new[] { 0, 3 })
                Assert.All(Enum.GetValues<AbilitySlot>(), slot => Assert.True(used.GetValueOrDefault((seat, slot)) >= duels / 2, counts));
            Assert.True(withBlock >= duels / 2, counts);
        }

        [Fact]
        public void A_refusal_reaches_the_player()
        {
            var link = new LinkConditions(delayMs: 70, jitterMs: 10, lossPerThousand: 20, reorderPerThousand: 10);
            var host = new MatchHost(new MatchSettings { MatchId = MatchId, StartPlayers = 1 });
            var clients = new List<MatchClient>();
            long now = 0;
            MatchClient Join(int seat, ulong match = MatchId)
            {
                var (near, far) = MemoryChannel.CreatePair(link, (ulong)clients.Count + 1);
                host.Add(far);
                var client = new MatchClient(near, match, seat);
                clients.Add(client);
                Run(3000);
                return client;
            }
            void Run(int ms)
            {
                for (long end = now + ms; now < end; now += 5)
                {
                    foreach (var client in clients) client.Update(now);
                    host.Advance(now);
                }
            }

            var player = Join(0);
            Assert.Equal(ClientStatus.Playing, player.Status);
            var second = Join(0);
            Assert.Equal((ClientStatus.Refused, JoinRefusal.SeatTaken), (second.Status, second.State.JoinRefusal));
            var lost = Join(1, match: MatchId + 1);
            Assert.Equal((ClientStatus.Refused, JoinRefusal.WrongMatch), (lost.Status, lost.State.JoinRefusal));

            // A teammate is no target, and beyond the edge there is no ground.
            Assert.True(player.Attack(2));
            Run(500);
            Assert.True(player.Hold());
            Run(500);
            Assert.True(player.Move(new Vec2(Crossroads.HalfWidthMm + 1, 0)));
            Run(500);
            var told = new List<(int, OrderRefusal)>();
            while (player.State.TryTakeRefusal(out var refused)) told.Add((refused!.Sequence, refused.Reason));
            Assert.Equal(new[] { (1, OrderRefusal.TargetIsAlly), (3, OrderRefusal.OutsideMap) }, told);
            Assert.Equal(3, player.State.Newest!.LastSequence);
            Assert.Equal(ClientStatus.Playing, player.Status);
        }

        [Fact]
        public async Task The_program_prints_why_the_join_was_refused()
        {
            using var listener = new UdpDevListener(new IPEndPoint(IPAddress.Loopback, 0));
            var host = new MatchHost(new MatchSettings { MatchId = MatchId, StartPlayers = 1 });
            var output = new StringWriter();
            var program = Task.Run(() => new DuelClientCommand(output).Run(new[] { $"{listener.LocalEndPoint.Port}", $"{MatchId + 1}", "0" }));
            // The program ends by itself when nobody answers, so this always ends.
            for (var clock = Stopwatch.StartNew(); !program.IsCompleted; Thread.Sleep(1))
            {
                while (listener.TryAccept(out var channel)) host.Add(channel);
                host.Advance(clock.ElapsedMilliseconds);
            }
            Assert.Equal(1, await program);
            Assert.Equal("no result: Refused, WrongMatch", output.ToString().Trim());
        }

        /// <summary>The real casts, and on top of them a shield, a hit with a status or a push for everyone from time to time.</summary>
        private sealed class Trouble : ICastingStage
        {
            private readonly CastingStage _real = new();

            public void StartCasts(WorldState world, TickData tick)
            {
                _real.StartCasts(world, tick);
                if (world.Tick % 90 == 0) foreach (var hero in world.Heroes) HeroEffects.GiveShield(world, tick, hero, world.TakeCastId(), hero.EntityId, 60, 200);
            }

            public void MoveDashes(WorldState world, TickData tick) => _real.MoveDashes(world, tick);

            public void ReleaseCasts(WorldState world, TickData tick)
            {
                _real.ReleaseCasts(world, tick);
                if (world.Tick % 50 != 49) return;
                int turn = world.Tick / 50;
                foreach (var hero in world.Heroes)
                {
                    if (!hero.IsAlive) continue;
                    var status = new HitStatus((StatusKind)(turn % 3 + 1), turn % 3 == 0 ? 2_500 : 0, 12);
                    // Back, so that two who fight are torn apart: a blow misses only someone who is suddenly far away.
                    var push = turn % 2 == 0 ? new HitPush(-hero.Facing, 2_000) : (HitPush?)null;
                    tick.Hits.Add(new PendingHit(world.TakeCastId(), (hero.EntityId + 2) % 6 + 1, hero.EntityId, 20, toSource: new Vec2(turn % 5 - 2, 1), status: status, push: push, markTicks: 30));
                }
            }
        }

        private sealed class Player
        {
            private readonly BasicsBot _bot;

            public Player(MatchClient client)
            {
                Client = client;
                _bot = new BasicsBot(client);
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
