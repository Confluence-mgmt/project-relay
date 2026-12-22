using System.Diagnostics;
using Relay.Content;
using Relay.Protocol;
using Relay.Sim;
using Xunit.Abstractions;

namespace Relay.Server.Tests
{
    /// <summary>
    /// How big and how slow the network part of a match may get. The limits:
    /// <list type="bullet">
    /// <item>One snapshot is one packet of at most 1,100 bytes, never two (SPEC section 39). Quake 3 and others split a bigger one, and
    /// then one lost piece loses all of it.</item>
    /// <item>20 kB a second to each player in the worst fight, events included. Dota 2 takes 15 to 20 kB a second on average.</item>
    /// <item>For all six players together a tenth of a tick, 3.3 ms, on one core that has nothing else to do.</item>
    /// </list>
    /// </summary>
    public class SnapshotSizeTests
    {
        private const int MaxBytesPerSecond = 20_000;
        private const double MaxMsPerTick = 3.3;
        private readonly ITestOutputHelper _output;

        public SnapshotSizeTests(ITestOutputHelper output) => _output = output;

        // Everyone in the middle of the map: they all see each other, walk, turn, attack, lose HP, die and are replaced.
        private static ScriptedUnits Brawl(int minions, bool hasSweeps = false)
        {
            var random = new RandomStream(80, "brawl");
            Vec2 Somewhere() => new(random.Next(14_000) - 7_000, random.Next(8_000) - 4_000);
            return new ScriptedUnits
            {
                EachTick = (world, tick) =>
                {
                    for (int i = world.Minions.Length; i < minions; i++)
                    {
                        Vec2 place = Somewhere();
                        ScriptedUnits.Spawn(world, (Team)(i % 2), place.X, place.Y, UnitKind.MeleeMinion + random.Next(5) / 2);
                    }
                    // All at once are dead and others stand there: then a delta is longer than a full one.
                    if (hasSweeps && world.Tick % 45 == 0) foreach (var minion in world.Minions) ScriptedUnits.Hit(world, tick, 11, minion.Id, 10_000);
                    for (int i = 0; i < world.Minions.Length; i++)
                    {
                        ref Minion minion = ref world.Minions[i];
                        Vec2 step = new(random.Next(267) - 133, random.Next(267) - 133);
                        if ((minion.Place + step).LengthSquared < 64_000_000) minion.Place += step;
                        if (Direction.TryFrom(step, out var facing)) minion.Facing = facing;
                        // Six ticks of windup in about forty, and each blow lands on somebody.
                        if (random.Next(40) != 0) continue;
                        int target = world.Minions[random.Next(world.Minions.Length)].Id;
                        if (random.Next(8) == 0) target = 1 + random.Next(6);
                        tick.AddEvent(world, SimEventKind.AttackStarted, world.TakeCastId(), minion.Id, target);
                        ScriptedUnits.Hit(world, tick, minion.Id, target, 26);
                    }
                },
            };
        }

        private static (HostRig Rig, List<RawClient> Clients) Fight(int minions, bool hasSweeps = false)
        {
            var real = JinwooKit.Practice;
            var tough = new HeroDef(5_000_000, real.SpeedMmPerSec, real.RadiusMm, real.Basic, real.Q, real.W, real.E, real.R);
            var rig = ScriptedUnits.Rig(Brawl(minions, hasSweeps), hero: tough);
            var clients = Enumerable.Range(0, 6).Select(seat => rig.Seated(seat, acknowledges: true)).ToList();
            var random = new RandomStream(81, "heroes");
            for (int seat = 0; seat < 6; seat++)
            {
                rig.Host.World.Heroes[seat].Position = new Vec2(-5_000 + 2_000 * seat, 1_000 * (seat % 3));
                int sequence = 0, next = 0, foe = seat < 3 ? 4 : 1;
                clients[seat].EachUpdate = c =>
                {
                    if (rig.Host.World.Tick < next) return;
                    next = rig.Host.World.Tick + 5 + random.Next(10);
                    if (random.Next(2) == 0) c.Order(++sequence, Verb.AttackTarget, target: foe + random.Next(3));
                    else c.Order(++sequence, Verb.CastQ + random.Next(4), x: random.Next(200) - 100, y: random.Next(200) - 101);
                };
            }
            foreach (var client in clients) { client.Received.Clear(); client.Packets.Clear(); }
            return (rig, clients);
        }

        [Fact]
        public void The_worst_fight()
        {
            const int minions = 80, seconds = 20;
            var (rig, clients) = Fight(minions);
            rig.Run(1_000 * seconds);

            foreach (var client in clients)
            {
                var snapshots = client.Received.Zip(client.Packets).Where(p => p.First is SnapshotMessage).Select(p => (((SnapshotMessage)p.First).IsFull, p.Second.Length)).ToArray();
                int full = snapshots.Where(s => s.IsFull).Max(s => s.Length), delta = snapshots.Where(s => !s.IsFull).Max(s => s.Length);
                int others = client.Packets.Sum(p => p.Length) - snapshots.Sum(s => s.Length);
                int perSecond = client.Packets.Sum(p => p.Length) / seconds;
                _output.WriteLine($"full {full}, delta {delta} at most and {snapshots.Where(s => !s.IsFull).Average(s => s.Length):0} on average, other messages {others / seconds} B/s in {(client.Packets.Count - snapshots.Length) / seconds} a second, all {perSecond} B/s");
                Assert.InRange(full, 500, ChannelLimits.MaxUnreliableBytes);
                Assert.InRange(delta, 300, ChannelLimits.MaxUnreliableBytes);
                Assert.InRange(perSecond, 5_000, MaxBytesPerSecond);
                Assert.True(snapshots.Count(s => !s.IsFull) > 10 * seconds);
                // Nobody had to be left out.
                Assert.All(client.Views.TakeLast(200), v => Assert.InRange(v.Match!.Units.Count(u => EntityIds.IsMinion(u.Id) && u.Hp > 0), minions - 12, minions));
            }
            Assert.All(clients, c => Assert.False(c.IsClosed));
        }

        /// <summary>
        /// More than a packet can hold: the rest of the match goes on, every packet still fits, and what is missing is the minions far from the player.
        /// </summary>
        [Fact]
        public void A_fight_that_is_too_big_leaves_out_the_farthest()
        {
            var (rig, clients) = Fight(200, hasSweeps: true);
            rig.Run(10_500);
            Assert.Equal(HostState.Playing, rig.Host.State);
            foreach (var client in clients)
            {
                Assert.All(client.Packets, p => Assert.InRange(p.Length, 1, ChannelLimits.MaxUnreliableBytes));
                var view = client.Views[^1];
                Assert.InRange(view.Match!.Units.Count, 60, 199);
                Assert.Equal(6, view.Match.Units.Count(u => EntityIds.IsStructure(u.Id)));
                Vec2 me = view.Heroes[clients.IndexOf(client)].Position;
                long farthest = view.Match.Units.Where(u => EntityIds.IsMinion(u.Id) && u.Hp > 0).Max(u => (u.Position - me).LengthSquared);
                // Nobody nearer is missing. Two centimetres of rounding can change the order at the edge.
                int nearer = rig.Host.World.Minions.Count(m => (m.Place - me).LengthSquared < farthest * 9 / 10);
                Assert.InRange(view.Match.Units.Count(u => EntityIds.IsMinion(u.Id) && u.Hp > 0 && (u.Position - me).LengthSquared < farthest * 9 / 10), nearer - 15, nearer + 15);
            }
        }

        /// <summary>The time for what the host does besides the rules: who sees what, the messages, and the bytes.</summary>
        [Fact]
        public void The_worst_fight_takes_a_tenth_of_a_tick()
        {
            var units = Brawl(80);
            var clock = Stopwatch.StartNew();
            long rulesStart = 0, rules = 0;
            units.AtTheStart = () => rulesStart = clock.ElapsedTicks;
            units.AtTheEnd = (_, _) => rules += clock.ElapsedTicks - rulesStart;
            var rig = ScriptedUnits.Rig(units);
            var clients = Enumerable.Range(0, 6).Select(seat => rig.Seated(seat, acknowledges: true)).ToList();
            for (int seat = 0; seat < 6; seat++) rig.Host.World.Heroes[seat].Position = new Vec2(-5_000 + 2_000 * seat, 1_000 * (seat % 3));
            rig.Run(1_000);

            // Two ticks at a time, because a snapshot goes out on every second one.
            var times = new List<double>();
            for (long now = rig.Now, end = now + 20_000; now < end;)
            {
                rules = 0;
                long all = 0;
                for (int ticks = 0; ticks < 2;)
                {
                    now += 5;
                    foreach (var client in clients) client.Update(now);
                    long start = clock.ElapsedTicks;
                    ticks += rig.Host.Advance(now);
                    all += clock.ElapsedTicks - start;
                }
                times.Add((all - rules) * 1000.0 / Stopwatch.Frequency / 2);
            }
            times.Sort();
            // The machine does other things too, and then all but the best say nothing about this code.
            double usual = times[times.Count / 50];
            _output.WriteLine($"network {usual:0.000} ms a tick at best, {times[times.Count / 2]:0.000} in the middle, {times[^1]:0.000} at worst");
            Assert.InRange(usual, 0, MaxMsPerTick);
        }
    }
}
