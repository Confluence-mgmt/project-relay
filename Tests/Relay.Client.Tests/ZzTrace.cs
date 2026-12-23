#pragma warning disable
using System.Reflection;
using Relay.Content;
using Relay.Protocol;
using Relay.Sim;

namespace Relay.Client.Tests
{
    /// <summary>A button the server refuses never begins here, whatever comes first: the refusal or the snapshot (T-145).</summary>
    public class ZzTrace
    {
        private static readonly Vec2 East = new(1_000, 0);

        /// <summary>
        /// Both dashes are spent, and he presses E at every moment around the tick on which one is back. A tick too early the server refuses it. The snapshot
        /// only says that it was read on one of two ticks, and on the later one it would have been in time.
        /// </summary>
        
        
        
        
        internal void A_dash_pressed_a_tick_too_early_does_not_begin(int roundTripMs)
        {
            int refused = 0, came = 0;
            for (int laterTicks = 0; laterTicks < 2; laterTicks++) // the snapshots come on even ticks only
                for (int pressMs = 400; pressMs < 800; pressMs += 5)
                {
                    var server = new SmallServer(roundTripMs, JinwooKit.Hero);
                    server.Run(1_000);
                    int back = server.World.Tick + 20 + laterTicks;
                    server.Me.Abilities[(int)AbilitySlot.E] = new AbilityState(0, back, 0);
                    server.Run(pressMs);
                    server.Client.Cast(AbilitySlot.E, East);
                    bool began = false;
                    server.Run(800, () => began |= server.Own.Cast.HasValue);
                    bool comes = server.Events.Any(e => e.Kind == SimEventKind.CastStarted);
                    if (comes) came++;
                    else refused++;
                    string when = $"pressed after {pressMs} ms, back on {back}, server {comes}, largest {server.Corrections.Select(c => c.SizeMm).DefaultIfEmpty().Max()}";
                    Assert.True(comes == began, when);
                    Assert.True(server.Corrections.All(c => c.SizeMm < OwnHero.SnapMm), when);
                }
            Assert.True(refused > 20 && came > 20, $"{refused} refused, {came} came");
        }

        /// <summary>
        /// 200 matches of a player who presses anything at any time, on a clean line, against somebody who stands there. The server and he never differ by half
        /// a metre. (docs/design/PING.md)
        /// </summary>
        [Fact]
        public void Two_hundred_random_matches_without_a_jump()
        {
            var heroes = new[] { JinwooKit.Hero, BraumKit.Hero, KiteKit.Hero };
            var jumps = new List<string>();
            int casts = 0, refusals = 0; string prev = "";
            for (int match = 0; match < 200; match++)
            {
                var random = new Random(match);
                int roundTripMs = new[] { 30, 80, 140 }[match / 3 % 3];
                var server = new SmallServer(roundTripMs, heroes[match % 3], setUp: w => w.Heroes[3].Position = new Vec2(1_800, 0));
                server.Me.RaiseTo(3); // R from the start: the client cannot know of a new level before he is told
                server.Run(1_000 + match % 7 * 5);
                for (int i = 0; i < Presses; i++)
                {
                    server.World.Heroes[3].Hp = server.World.Heroes[3].MaxHp;
                    var way = new Vec2(random.Next(8_000) - 4_000, random.Next(8_000) - 3_999);
                    int what = random.Next(7);
                    if (what < 2) server.Client.Move(way);
                    else if (what == 2) server.Client.Attack(4);
                    else server.Client.Cast((AbilitySlot)random.Next(4), way);
                    int before = server.Corrections.Count;
                    int ms = 155 + 5 * random.Next(80); int last = -1; var log = new System.Text.StringBuilder($"M{match} {roundTripMs} press {i} what {what} way {way.X},{way.Y}\n");
                    server.Run(ms, () => { if (server.World.Tick == last) return; last = server.World.Tick; var m = server.Me; var o = server.Small.Heroes[0]; var f = server.World.Heroes[3]; log.Append($"  srv {last} {m.Position.X},{m.Position.Y} {m.Order} goal {m.MoveGoal} wind {m.Windup?.StartTick} cast {m.Cast?.Slot} foe {f.Position.X},{f.Position.Y} | own {server.Own.Tick:0.0} {o.Position.X},{o.Position.Y} {o.Order} goal {o.MoveGoal} wind {o.Windup?.StartTick} cast {o.Cast?.Slot} foe {server.Small.Heroes[3].Position.X},{server.Small.Heroes[3].Position.Y}\n"); });
                    if (server.Corrections.Skip(before).Any(c => c.IsSnap)) System.IO.File.AppendAllText("/tmp/zz.txt", prev + log); prev = log.ToString();
                    foreach (var c in server.Corrections.Skip(before).Where(c => c.IsSnap))
                        jumps.Add($"match {match}, {roundTripMs} ms, press {i}: {c.SizeMm} mm on tick {c.Tick}, {string.Join(" ", server.Events.Where(e => e.Tick > c.Tick - 25).Select(e => $"{e.Kind}/{e.SourceId}/{e.Amount}@{e.Tick}"))}");
                }
                casts += server.Events.Count(e => e.Kind == SimEventKind.CastStarted);
                while (server.Client.State.TryTakeRefusal(out _)) refusals++;
            }
            Assert.True(jumps.Count == 0, string.Join("\n", jumps));
            Assert.True(casts > 1_000 && refusals > 1_000, $"{casts} casts, {refusals} refusals");
        }

        private static readonly int Presses = int.Parse(Environment.GetEnvironmentVariable("PRESSES") ?? "40");

        /// <summary>
        /// The server read E on tick 100, one before the dash is back, and refused it. The snapshot of tick 102 leaves open whether that was on 100 or on 101.
        /// The refusal is sent two ticks earlier, so it usually comes first. When it is lost on the way and comes later, it ends the guess.
        /// </summary>
        
        
        
        internal void The_refusal_counts_whether_it_comes_before_the_snapshot_or_after_it(bool isFirst)
        {
            var (client, channel, world) = Pressed();
            world.Heroes[0].Abilities[(int)AbilitySlot.E] = new AbilityState(1, 341, 0);
            if (isFirst) channel.FromServer(new OrderRefusedMessage(1, OrderRefusal.NotReady));
            Hear(client, channel, world, 102);
            Assert.Equal(!isFirst, client.Own!.Cast.HasValue);
            if (!isFirst) channel.FromServer(new OrderRefusedMessage(1, OrderRefusal.NotReady));
            Hear(client, channel, world, 104);
            Assert.Null(client.Own.Cast);
        }

        /// <summary>
        /// He presses E in his own Q, and the dash is back before Q ends, so it waits. Then a stun breaks off Q, and with it the waiting (ruling R73). Without
        /// that he would begin a dash on the tick on which it is back, long after the stun. The server's refusal is still on its way.
        /// </summary>
        [Fact]
        public void A_new_stun_ends_the_waiting_for_good()
        {
            var (client, channel, world) = Pressed();
            var me = world.Heroes[0];
            me.Cast = new ActiveCast(1, AbilitySlot.Q, 98, Direction.From(East));
            me.Abilities[(int)AbilitySlot.E] = new AbilityState(0, 130, 0);
            Hear(client, channel, world, 102);
            Assert.True(Small(client).BufferedCast.HasValue);

            me.Cast = null;
            me.Statuses = new[] { new Status(StatusKind.Stun, 4, 0, 118) };
            for (int tick = 104; tick < 140; tick += 2)
            {
                if (tick >= 118) me.Statuses = Array.Empty<Status>();
                if (tick > 130) me.Abilities[(int)AbilitySlot.E] = new AbilityState(1, 370, 0);
                Hear(client, channel, world, tick);
                Assert.False(Small(client).BufferedCast.HasValue, $"tick {tick}");
                Assert.Null(client.Own!.Cast);
            }
        }

        // By hand: the client has pressed E, and the server's next snapshot will be the first that has read it.
        private static (MatchClient Client, FakeChannel Channel, WorldState World) Pressed()
        {
            var heroes = Enumerable.Repeat(JinwooKit.Practice, WorldState.SeatCount).ToArray();
            var world = new WorldState(1, heroes) { Tick = 100 };
            world.Heroes[0].Abilities[(int)AbilitySlot.E] = new AbilityState(0, 101, 0);
            var channel = new FakeChannel();
            var client = new MatchClient(channel, 7, 0, new OwnHeroRules(heroes, null));
            client.Update(0);
            channel.FromServer(new SeatMessage(0));
            channel.FromServer(Told(world, 0));
            client.Update(10);
            Assert.True(client.Cast(AbilitySlot.E, East));
            client.Update(50);
            return (client, channel, world);
        }

        private static void Hear(MatchClient client, FakeChannel channel, WorldState world, int tick)
        {
            world.Tick = tick;
            channel.FromServer(Told(world, 1));
            client.Update(60 + (tick - 100) * 1_000 / Simulation.TicksPerSecond);
        }

        private static SnapshotMessage Told(WorldState world, int read) =>
            new(world.Tick, read, world.Heroes.Select(h => HeroSnapshot.From(h, 1, 0)).ToArray(), OwnSnapshot.From(world.Heroes[0], 1, 0));

        private static HeroState Small(MatchClient client) =>
            ((WorldState)typeof(OwnHero).GetField("_world", BindingFlags.NonPublic | BindingFlags.Instance)!.GetValue(client.Own)!).Heroes[0];
    }
}
