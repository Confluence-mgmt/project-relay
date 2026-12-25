using System.Reflection;
using Relay.Content;
using Relay.DevNet;
using Relay.Protocol;
using Relay.Server;
using Relay.Sim;
using Xunit.Abstractions;

namespace Relay.Client.Tests
{
    /// <summary>
    /// T-144: guessing ahead makes nothing new on the heap. A fight of six on the whole map is played once, and every snapshot and order of the player is
    /// written down. Then a new own hero gets all of it again, at the same moments, and everything that he makes after the first seconds is counted.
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
            fight.Play(); // so that everything is compiled
            var (made, own) = fight.Play();
            _output.WriteLine($"{hero}, {roundTripMs} ms: {made / Seconds} bytes a second; {fight.Snapshots.Count} snapshots, {fight.Orders.Count} orders, {own.Corrections} corrections");
            Assert.True(fight.Orders.Count > 200 && fight.Snapshots.Count > 1_000 && own.Corrections > 0, "that was no fight");
            Assert.Equal(0, own.Faults);
            return made;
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
                var tap = new Tap(near, Orders);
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
                    if (now % 256 < FrameMs && client.State.Newest is { Tick: > 0 } view && view.Find(1) is HeroSnapshot me) Think(client, view, me, random);
                    client.Update(now);
                    if (client.State.Newest is { } newest && (Snapshots.Count == 0 || Snapshots[^1].Message != newest)) Snapshots.Add((now, newest));
                    host.Advance(now);
                }
            }

            public List<(long At, SnapshotMessage Message)> Snapshots { get; } = new();
            public List<(long At, CommandIntent Order)> Orders { get; } = new();

            private OwnHeroRules Rules() => new(_heroes, _map.Map);

            // Hits, casts and steps as somebody in a fight does.
            private void Think(MatchClient client, SnapshotMessage view, HeroSnapshot me, RandomStream random)
            {
                var foes = view.Heroes.Where(h => h.Team == Team.Red && h.Hp > 0).OrderBy(h => (h.Position - me.Position).LengthSquared).ToList();
                Vec2 aim = foes.Count > 0 ? foes[0].Position - me.Position : new Vec2(1_000, 0);
                int what = random.Next(10);
                if (what < 3 && foes.Count > 0) client.Attack(foes[0].EntityId);
                else if (what < 6) client.Move(me.Position + new Vec2(random.Next(8_001) - 4_000, random.Next(8_001) - 4_000));
                else client.Cast((AbilitySlot)(what - 6), aim);
            }

            /// <summary>All of it again to a new own hero, as <see cref="MatchClient"/> hands it to him. In bytes.</summary>
            public (long Made, OwnHero Own) Play()
            {
                const BindingFlags inside = BindingFlags.NonPublic | BindingFlags.Instance;
                var own = (OwnHero)Activator.CreateInstance(typeof(OwnHero), inside, null, new object[] { Rules() }, null)!;
                var advance = typeof(OwnHero).GetMethod("Advance", inside)!.CreateDelegate<Action<long>>(own);
                var take = typeof(OwnHero).GetMethod("Take", inside)!.CreateDelegate<Action<SnapshotMessage, int>>(own);
                var give = typeof(OwnHero).GetMethod("Give", inside)!;
                var orderType = give.GetParameters()[0].ParameterType;
                long made = 0;
                int nextOrder = 0, nextSnapshot = 0;
                for (long now = FrameMs; now <= 1_000 * (WarmSeconds + Seconds); now += FrameMs)
                {
                    object? given = null;
                    int sequence = 0;
                    if (nextOrder < Orders.Count && Orders[nextOrder].At <= now)
                    {
                        var order = Orders[nextOrder++].Order;
                        given = Activator.CreateInstance(orderType, order.Verb, order.TargetId, new Vec2(order.AimXMm, order.AimYMm))!;
                        sequence = order.Sequence;
                        give.Invoke(own, new[] { given });
                    }
                    long before = GC.GetAllocatedBytesForCurrentThread();
                    advance(now);
                    made += Since(before, now);
                    if (given != null) orderType.GetProperty("Sequence")!.SetValue(given, sequence); // it has left
                    before = GC.GetAllocatedBytesForCurrentThread();
                    for (; nextSnapshot < Snapshots.Count && Snapshots[nextSnapshot].At <= now; nextSnapshot++) take(Snapshots[nextSnapshot].Message, 0);
                    made += Since(before, now);
                }
                return (made, own);
            }

            private static long Since(long before, long now) => now <= 1_000 * WarmSeconds ? 0 : GC.GetAllocatedBytesForCurrentThread() - before;
        }

        /// <summary>The line, which notes when an order leaves for the first time.</summary>
        private sealed class Tap : IChannel
        {
            private readonly IChannel _line;
            private readonly List<(long At, CommandIntent Order)> _orders;

            public Tap(IChannel line, List<(long, CommandIntent)> orders) => (_line, _orders) = (line, orders);

            public long Now { get; set; }
            public ChannelState State => _line.State;
            public ChannelCloseReason CloseReason => _line.CloseReason;
            public void Poll(long nowMs) => _line.Poll(nowMs);
            public bool TryReceive(out ChannelMessage message) => _line.TryReceive(out message);

            public ChannelSendResult Send(ChannelLane lane, ReadOnlySpan<byte> message)
            {
                if (FakeChannel.Read(message.ToArray()) is CommandMessage packet)
                    foreach (var order in packet.Commands)
                        if (_orders.Count == 0 || order.Sequence > _orders[^1].Order.Sequence) _orders.Add((Now, order));
                return _line.Send(lane, message);
            }

            public void Close() => _line.Close();
            public void Dispose() => _line.Dispose();
        }
    }
}
