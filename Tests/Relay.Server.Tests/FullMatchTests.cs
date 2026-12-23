using Relay.Content;
using Relay.Protocol;
using Relay.Sim;
using Xunit.Abstractions;

namespace Relay.Server.Tests
{
    /// <summary>The whole match on the server: the real rules, all of them, and six players who know only what they are sent.</summary>
    public class FullMatchTests
    {
        private readonly ITestOutputHelper _output;

        public FullMatchTests(ITestOutputHelper output) => _output = output;

        private static MatchSettings Settings(HeroDef[]? heroes = null) => new()
        {
            MatchId = 7, StartPlayers = 6, Map = MatchMaps.FullCrossroads, Heroes = heroes ?? Enumerable.Repeat(JinwooKit.Hero, 6).ToArray(),
        };

        /// <summary>
        /// Plays by the snapshots alone: blue goes for the gates and the core, red for the camps and for what it sees. It reads every message once
        /// and keeps no more than it needs, because a match has ten thousand of them.
        /// </summary>
        private sealed class Player
        {
            private readonly RawClient _client;
            private readonly int _seat;
            private int _sequence, _nextOrder, _lastNumber, _lastEvent;

            public Player(HostRig rig, int seat)
            {
                _seat = seat;
                _client = rig.Seated(seat, acknowledges: true);
                _client.EachUpdate = _ => Think();
            }

            public SnapshotMessage Last => _client.Views[^1];
            public int MaxBytes { get; private set; }
            public long Bytes { get; private set; }
            public FinishMessage? Finish { get; private set; }
            public ScoresMessage? Scores { get; private set; }
            public HashSet<UnitKind> Kinds { get; } = new();
            public List<AnnouncementMessage> Heard { get; } = new();
            public int LastHits { get; private set; }

            /// <summary>Also to call once at the end, for what came with the result.</summary>
            public void Read()
            {
                foreach (var packet in _client.Packets)
                {
                    MaxBytes = Math.Max(MaxBytes, packet.Length);
                    Bytes += packet.Length;
                }
                foreach (var message in _client.Received)
                {
                    if (message is FinishMessage finish) Finish = finish;
                    if (message is ScoresMessage scores) Scores = scores;
                    if (message is AnnouncementMessage told)
                    {
                        Assert.Equal(++_lastNumber, told.Number);
                        Heard.Add(told);
                    }
                    if (message is not CombatEventMessage e) continue;
                    Assert.Equal(++_lastEvent, e.Number);
                    if (e.SourceId == _seat + 1 && e.Flags == SimEventFlags.Lethal) LastHits++;
                }
                _client.Received.Clear();
                _client.Packets.Clear();
                if (_client.Views.Count > 400) _client.Views.RemoveRange(0, 200);
                foreach (var unit in Last.Match!.Units) Kinds.Add(unit.Kind);
            }

            private void Think()
            {
                Read();
                var view = Last;
                var me = view.Find(_seat + 1)!.Value;
                if (Finish != null || view.Tick < _nextOrder || me.Hp == 0) return;
                _nextOrder = view.Tick + 15;
                var foes = view.Match!.Units.Where(u => u.Team != me.Team && u.Hp > 0 && u.Mode != CampMode.Returning).ToList();
                var target = me.Team == Team.Blue
                    ? foes.OrderBy(u => u.Kind == UnitKind.Gate ? 0 : u.Kind == UnitKind.Core ? 1 : 2).ThenBy(u => (u.Position - me.Position).LengthSquared).First()
                    : foes.Where(u => !EntityIds.IsStructure(u.Id)).OrderBy(u => (u.Position - me.Position).LengthSquared).FirstOrDefault();
                if (target.Id != EntityIds.None) _client.Order(++_sequence, Verb.AttackTarget, target: target.Id);
                else _client.Order(++_sequence, Verb.Move, x: 39_000, y: _seat == 3 ? 26_000 : _seat == 4 ? 0 : -26_000);
            }
        }

        /// <summary>The table at the end agrees with what everybody was told on the way.</summary>
        private static void AssertTables(Player[] players, WorldState world)
        {
            foreach (var player in players)
            {
                var seats = player.Scores!.Seats;
                Assert.True(player.Scores.IsFinal);
                Assert.Equal(Enumerable.Range(0, 6).Select(world.EconomyMemory.GoldOf), seats.Select(s => s.Final!.Value.Gold));
                Assert.Equal(Enumerable.Range(1, 6).Select(id => player.Heard.Count(a => a.Kind == MatchEventKind.HeroFell && a.UnitId == id)), seats.Select(s => s.Deaths));
                Assert.True(seats.Sum(s => s.Takedowns) <= seats.Sum(s => s.Deaths));
            }
            Assert.Contains(players[0].Scores!.Seats, s => s.LastHits > 0);
        }

        /// <summary>Six times the hero as he is, however long it takes and whoever wins.</summary>
        [Fact]
        public void Six_ordinary_players_get_to_the_end()
        {
            var rig = new HostRig(Settings());
            var players = Enumerable.Range(0, 6).Select(seat => new Player(rig, seat)).ToArray();
            var world = rig.Host.World;
            while (rig.Host.State == HostState.Playing && world.Tick <= MatchClock.DrawTick) rig.Run(1_000);
            rig.Run(2_000);
            foreach (var player in players) player.Read();
            _output.WriteLine($"tick {world.Tick}, {rig.Host.Result?.Outcome} {rig.Host.Result?.Reason}, levels {string.Join(' ', world.Heroes.Select(h => h.Level))}, "
                + $"most bytes {players.Max(p => p.MaxBytes)}, {players.Max(p => p.Bytes) * 30 / world.Tick} B/s");
            Assert.True(rig.Host.Result != null && rig.Host.Result.Outcome != MatchOutcome.Void && world.IsOver, string.Join("\n", rig.Log));
            Assert.All(players, p => Assert.Equal((rig.Host.Result.Outcome, rig.Host.Result.Reason), (p.Finish!.Outcome, p.Finish.Reason)));
            Assert.All(players, p => Assert.InRange(p.MaxBytes, 200, ChannelLimits.MaxUnreliableBytes));
            Assert.Contains(world.Heroes, h => h.Level > 3);
            AssertTables(players, world);
            _output.WriteLine(string.Join(" | ", players[0].Scores!.Seats.Select(s => $"{s.Takedowns}/{s.Deaths}/{s.Assists} {s.LastHits} hits, {s.Final!.Value.Damage} damage, {s.Final.Value.Gold} gold")));
            var verdict = ReplayVerifier.Verify(rig.Host.ToReplay(), RulesVersion.Current, MatchMaps.FullCrossroads);
            Assert.True(verdict.Outcome == ReplayOutcome.Match, verdict.Message);
        }

        [Fact]
        public void Runs_to_the_end()
        {
            // Blue hits hard enough to be done in some minutes. Everything else is as in any match.
            var real = JinwooKit.Hero;
            var strong = new HeroDef(4_000, real.SpeedMmPerSec, real.RadiusMm, new BasicAttackDef(300, 2_000, 30, 6, 0), real.Q, real.W, real.E, real.R);
            var rig = new HostRig(Settings(new[] { strong, strong, strong, real, real, real }));
            var players = Enumerable.Range(0, 6).Select(seat => new Player(rig, seat)).ToArray();
            var world = rig.Host.World;
            while (rig.Host.State == HostState.Playing && world.Tick < MatchClock.DrawTick) rig.Run(1_000);
            rig.Run(2_000);
            foreach (var player in players) player.Read();

            _output.WriteLine($"tick {world.Tick}, {rig.Host.Result?.Outcome} {rig.Host.Result?.Reason}, gold {string.Join(' ', Enumerable.Range(0, 6).Select(world.EconomyMemory.GoldOf))}, "
                + $"most bytes {players.Max(p => p.MaxBytes)}, {players.Max(p => p.Bytes) * 30 / world.Tick} B/s");
            Assert.True(rig.Host.State == HostState.Done, string.Join("\n", rig.Log));
            Assert.Equal((MatchStatus.BlueWins, MatchOutcome.BlueWins, FinishReason.CoreDestroyed), (world.Status, rig.Host.Result!.Outcome, rig.Host.Result.Reason));

            // The replay knows the map and leads to the same end.
            Assert.Equal(ReplayReadStatus.Ok, MatchReplay.TryRead(rig.Host.ToReplay().ToBytes(), out var replay, out _));
            Assert.Equal("crossroads-full", replay!.MapName);
            var verdict = ReplayVerifier.Verify(replay, RulesVersion.Current, MatchMaps.Find(replay.MapName));
            Assert.True(verdict.Outcome == ReplayOutcome.Match, verdict.Message);

            for (int seat = 0; seat < 6; seat++)
            {
                var player = players[seat];
                var last = player.Last.Match!;
                Assert.Equal((MatchOutcome.BlueWins, world.Tick), (player.Finish!.Outcome, player.Finish.Tick));
                // Whoever knows the result also knows how it came to it.
                Assert.Equal((world.Tick, MatchStatus.BlueWins, 0), (player.Last.Tick, last.Phase.Status, last.Find(14)!.Value.Hp));
                Assert.Equal(world.EconomyMemory.GoldOf(seat), last.Gold);
                Assert.Equal((world.Heroes[seat].Level, world.Heroes[seat].MaxHp), (player.Last.Find(seat + 1)!.Value.Level, player.Last.Find(seat + 1)!.Value.MaxHp));
                Assert.InRange(player.MaxBytes, 200, ChannelLimits.MaxUnreliableBytes);
                // A match, and not only a race for the core.
                Assert.Superset(new HashSet<UnitKind> { UnitKind.MeleeMinion, UnitKind.RangedMinion, UnitKind.Gate, UnitKind.Core }, player.Kinds);
                Assert.Contains(player.Heard, a => a.Kind == MatchEventKind.HeroFell);
                Assert.Equal(1, player.Heard.Count(a => a.Kind == MatchEventKind.MatchEnded));
                Assert.All(player.Heard.Where(a => a.Kind == MatchEventKind.GoldEarned), a => Assert.Equal(seat + 1, a.UnitId));
            }
            AssertTables(players, world);
            Assert.Contains(players, p => p.LastHits > 3 && p.Heard.Any(a => a.Kind == MatchEventKind.GoldEarned));
            Assert.Contains(players, p => p.Kinds.Contains(UnitKind.Camp));
            Assert.Contains(players, p => p.Heard.Any(a => a.Kind == MatchEventKind.CampWoke));
        }

        /// <summary>The host ends the match when the rules say so and never because heroes are dead, and it says why.</summary>
        [Theory]
        [InlineData(MatchStatus.BlueWins, MatchStatus.Playing, 14, MatchOutcome.BlueWins, FinishReason.CoreDestroyed)]
        [InlineData(MatchStatus.RedWins, MatchStatus.Playing, 11, MatchOutcome.RedWins, FinishReason.CoreDestroyed)]
        [InlineData(MatchStatus.Draw, MatchStatus.Playing, 11, MatchOutcome.Draw, FinishReason.CoreDestroyed)]
        [InlineData(MatchStatus.RedWins, MatchStatus.Playing, 0, MatchOutcome.RedWins, FinishReason.TimeScore)]
        [InlineData(MatchStatus.BlueWins, MatchStatus.Overtime, 0, MatchOutcome.BlueWins, FinishReason.RingCaptured)]
        [InlineData(MatchStatus.Draw, MatchStatus.Overtime, 0, MatchOutcome.Draw, FinishReason.OvertimeDraw)]
        public void Ends_by_the_rules(MatchStatus end, MatchStatus before, int fallenCore, MatchOutcome outcome, FinishReason reason)
        {
            var units = new ScriptedUnits
            {
                EachTick = (world, tick) =>
                {
                    // A core can only be hurt once a gate of its team has fallen.
                    if (fallenCore == 0 || world.Tick is not (58 or 60)) return;
                    ref Structure falling = ref world.Structures[fallenCore + (world.Tick == 58 ? 1 : 0) - EntityIds.FirstStructure];
                    falling.State = falling.State.Hit(world.Tick, 1_000_000, 10_000).Next;
                    Assert.False(falling.IsAlive);
                },
                AtTheEnd = (world, tick) =>
                {
                    if (world.Tick == 50) world.Status = before;
                    if (world.Tick == 60) world.Status = end;
                },
            };
            var rig = ScriptedUnits.Rig(units, players: 2);
            var blue = rig.Seated(0, acknowledges: true);
            rig.Seated(3, acknowledges: true);
            // All of blue is dead. In a duel that would be the end.
            for (int seat = 0; seat < 3; seat++) rig.Host.World.Heroes[seat].Hp = 0;
            for (int i = 0; i < 1_000 && rig.Host.World.Tick < 55; i++) rig.Run(5);
            Assert.Equal((HostState.Playing, before), (rig.Host.State, blue.Views[^1].Match!.Phase.Status));
            rig.Run(1_000);
            Assert.Equal((outcome, reason, 61), (blue.Finish!.Outcome, blue.Finish.Reason, blue.Finish.Tick));
            Assert.Equal((61, end), (blue.Views[^1].Tick, blue.Views[^1].Match!.Phase.Status));
        }

        /// <summary>A gate that falls opens new ways. Making those takes long, so all of it is done before the server takes in anyone.</summary>
        [Fact]
        public void Ready_before_the_first_player()
        {
            var done = MatchMaps.FullCrossroads.Map;
            int radius = JinwooKit.Hero.RadiusMm, made = 0;
            // The real map once more, and it counts what it makes.
            var fresh = new MatchMap(done.Sight, CrossroadsMap.Gates.Count, r => done.GridOf(r, 0), fallen =>
            {
                Interlocked.Increment(ref made);
                return CrossroadsMap.Ground((FallenGates)fallen);
            }, radius, LaneNumbers.Of(UnitKind.MeleeMinion).RadiusMm);
            var rig = new HostRig(new MatchSettings { MatchId = 7, StartPlayers = 1, Map = new NamedMap("crossroads-full", fresh.With(done.Field!)) });
            Assert.Equal((HostState.Waiting, 0), (rig.Host.State, rig.Host.World.Tick));
            Assert.Equal(2 * (fresh.StateCount - 1), made);
            Assert.All(Enumerable.Range(1, fresh.StateCount - 1), fallen => Assert.NotNull(fresh.GridOf(radius, fallen)));
            Assert.Equal(2 * (fresh.StateCount - 1), made);

            // A duel needs none of them, and does not wait for them.
            made = 0;
            var duel = new MatchMap(done.Sight, CrossroadsMap.Gates.Count, r => done.GridOf(r, 0), _ => throw new InvalidOperationException("not needed"), radius, 350);
            Assert.Equal(HostState.Waiting, new HostRig(new MatchSettings { MatchId = 7, StartPlayers = 1, Map = new NamedMap("crossroads", duel) }).Host.State);
        }
    }
}
