using Relay.Content;
using Relay.DevNet;
using Relay.Protocol;
using Relay.Server;
using Relay.Sim;
using Xunit.Abstractions;

namespace Relay.Client.Tests
{
    /// <summary>
    /// T-144: guessing ahead makes nothing new on the heap. A fight of six on the whole map is played once and everything that the player hears and orders is
    /// written down. Then it is played to two clients, one that guesses and one that does not. What the first one makes more is the guess.
    /// </summary>
    public class QuietGuessTests
    {
        private const int FrameMs = 16, WarmSeconds = 20, Seconds = 60;

        private readonly ITestOutputHelper _output;

        public QuietGuessTests(ITestOutputHelper output) => _output = output;

        [Theory]
        [InlineData(HeroKind.Jinwoo, 0)]
        [InlineData(HeroKind.Jinwoo, 80)]
        [InlineData(HeroKind.Braum, 80)]
        [InlineData(HeroKind.Kite, 140)]
        public void A_guess_makes_no_garbage(HeroKind hero, int roundTripMs) => Assert.Equal(0, Measure(hero, roundTripMs, false));

        /// <summary>While a wall of Braum stands the ground is made anew on every tick. That is allowed, as long as it stays little.</summary>
        [Fact]
        public void Walls_make_little() => Assert.InRange(Measure(HeroKind.Braum, 80, true), 1, 10_000 * Seconds);

        private long Measure(HeroKind hero, int roundTripMs, bool hasUltimates)
        {
            var fight = new Fight(hero, roundTripMs, hasUltimates);
            fight.Play(new Said(fight.Said), true); // so that everything is compiled
            var (with, own) = fight.Play(new Said(fight.Said), true);
            var (without, _) = fight.Play(new Said(fight.Said), false);
            long more = with - without;
            _output.WriteLine($"{hero}, {roundTripMs} ms: {more / Seconds} bytes a second, {without / Seconds} without a guess; {fight.Orders.Count} orders, {own!.Corrections} corrections");
            Assert.Equal(0, own.Faults);
            return more;
        }

        /// <summary>One match, once.</summary>
        private sealed class Fight
        {
            private static readonly HeroKind[] Three = { HeroKind.Jinwoo, HeroKind.Braum, HeroKind.Kite };
            private readonly HeroDef[] _heroes;
            private readonly NamedMap _map = MatchMaps.FullCrossroads;

            public Fight(HeroKind hero, int roundTripMs, bool hasUltimates)
            {
                var kinds = Three.Where(k => k != hero).Prepend(hero).Concat(Three).ToArray();
                _heroes = HeroPicks.Of(string.Join(",", kinds), hasUltimates).ToArray();
                var world = new WorldState(1, _heroes);
                var host = new MatchHost(new MatchSettings { MatchId = 7, StartPlayers = 1, Map = _map, Heroes = _heroes, Bots = BotSkill.Regular }, _ => { }, new Simulation(world, new StageSet(), _map.Map));
                var (near, far) = MemoryChannel.CreatePair(new LinkConditions(roundTripMs / 2), 1);
                host.Add(far);
                var tap = new Tap(near, Said);
                var client = new MatchClient(tap, 7, 0, Rules());
                var random = new RandomStream(1, "fight");
                for (long now = FrameMs; now <= 1_000 * (WarmSeconds + Seconds); now += FrameMs)
                {
                    tap.Now = now;
                    // They always meet in the middle, and nobody has to walk back from home.
                    if (now % 8_000 < FrameMs)
                        foreach (var h in world.Heroes)
                            if (h.IsAlive) h.Position = new Vec2((h.Team == Team.Blue ? -1 : 1) * 4_000, (h.Seat % 3 - 1) * 3_000);
                    foreach (var h in world.Heroes) if (h.IsAlive) h.Hp = h.MaxHp;
                    if (now % 256 < FrameMs && client.State.Newest is { Tick: > 0 } view && view.Find(1) is HeroSnapshot me) Think(client, view, me, random, now);
                    client.Update(now);
                    host.Advance(now);
                }
            }

            public List<(long At, ReadOnlyMemory<byte> Bytes)> Said { get; } = new();
            public List<(long At, Verb Verb, int Target, Vec2 Aim)> Orders { get; } = new();

            private OwnHeroRules Rules() => new(_heroes, _map.Map);

            // Hits, casts and steps as somebody in a fight does.
            private void Think(MatchClient client, SnapshotMessage view, HeroSnapshot me, RandomStream random, long now)
            {
                var foes = view.Heroes.Where(h => h.Team == Team.Red && h.Hp > 0).OrderBy(h => (h.Position - me.Position).LengthSquared).ToList();
                Vec2 aim = foes.Count > 0 ? foes[0].Position - me.Position : new Vec2(1_000, 0);
                int what = random.Next(10);
                var order = what < 3 && foes.Count > 0 ? (Verb.AttackTarget, foes[0].EntityId, default)
                    : what < 6 ? (Verb.Move, 0, me.Position + new Vec2(random.Next(8_001) - 4_000, random.Next(8_001) - 4_000))
                    : what == 6 ? (Verb.CastQ, 0, aim) : what == 7 ? (Verb.CastW, 0, aim) : what == 8 ? (Verb.CastE, 0, aim) : (Verb.CastR, 0, aim);
                Orders.Add((now, order.Item1, order.Item2, order.Item3));
                Give(client, Orders[^1]);
            }

            private static void Give(MatchClient client, (long At, Verb Verb, int Target, Vec2 Aim) order)
            {
                if (order.Verb == Verb.Move) client.Move(order.Aim);
                else if (order.Verb == Verb.AttackTarget) client.Attack(order.Target);
                else client.Cast(AbilitySlots.Of(order.Verb)!.Value, order.Aim);
            }

            /// <summary>All of it again to a new client. Bytes after the first seconds.</summary>
            public (long Bytes, OwnHero? Own) Play(Said said, bool isGuessing)
            {
                var client = new MatchClient(said, 7, 0, isGuessing ? Rules() : null);
                long before = 0;
                int next = 0;
                for (long now = FrameMs; now <= 1_000 * (WarmSeconds + Seconds); now += FrameMs)
                {
                    if (now - FrameMs < 1_000 * WarmSeconds && now >= 1_000 * WarmSeconds) before = GC.GetAllocatedBytesForCurrentThread();
                    said.Now = now;
                    while (next < Orders.Count && Orders[next].At <= now) Give(client, Orders[next++]);
                    client.Update(now);
                }
                return (GC.GetAllocatedBytesForCurrentThread() - before, client.Own);
            }
        }

        private sealed class Tap : IChannel
        {
            private readonly IChannel _line;
            private readonly List<(long, ReadOnlyMemory<byte>)> _said;

            public Tap(IChannel line, List<(long, ReadOnlyMemory<byte>)> said) => (_line, _said) = (line, said);

            public long Now { get; set; }
            public ChannelState State => _line.State;
            public ChannelCloseReason CloseReason => _line.CloseReason;
            public void Poll(long nowMs) => _line.Poll(nowMs);
            public ChannelSendResult Send(ChannelLane lane, ReadOnlySpan<byte> message) => _line.Send(lane, message);

            public bool TryReceive(out ChannelMessage message)
            {
                if (!_line.TryReceive(out message)) return false;
                _said.Add((Now, message.Payload.ToArray()));
                return true;
            }

            public void Close() => _line.Close();
            public void Dispose() => _line.Dispose();
        }

        private sealed class Said : IChannel
        {
            private readonly List<(long At, ReadOnlyMemory<byte> Bytes)> _all;
            private int _next;

            public Said(List<(long, ReadOnlyMemory<byte>)> all) => _all = all;

            public long Now { get; set; }
            public ChannelState State => ChannelState.Open;
            public ChannelCloseReason CloseReason => default;
            public void Poll(long nowMs) { }
            public ChannelSendResult Send(ChannelLane lane, ReadOnlySpan<byte> message) => ChannelSendResult.Accepted;

            public bool TryReceive(out ChannelMessage message)
            {
                message = default;
                if (_next == _all.Count || _all[_next].At > Now) return false;
                message = new ChannelMessage(ChannelLane.Reliable, _all[_next++].Bytes);
                return true;
            }

            public void Close() { }
            public void Dispose() { }
        }
    }
}
