using System.Reflection;
using Relay.Content;
using Relay.Protocol;
using Relay.Sim;

namespace Relay.Client.Tests
{
    /// <summary>A button the server refuses never begins here, whatever comes first: the refusal or the snapshot (T-145).</summary>
    public class RefusedPressTests
    {
        private static readonly Vec2 East = new(1_000, 0);

        /// <summary>
        /// Both dashes are spent, and he presses E at every moment around the tick on which one is back. A tick too early the server refuses it. The snapshot
        /// only says that it was read on one of two ticks, and on the later one it would have been in time.
        /// </summary>
        [Theory]
        [InlineData(30)]
        [InlineData(80)]
        [InlineData(140)]
        public void A_dash_pressed_a_tick_too_early_does_not_begin(int roundTripMs)
        {
            int refused = 0, came = 0;
            for (int laterTicks = 0; laterTicks < 2; laterTicks++) // the snapshots come on even ticks only
                for (int pressMs = 0; pressMs < 400; pressMs += 5)
                {
                    var server = new SmallServer(roundTripMs, JinwooKit.Hero);
                    server.Run(1_000);
                    int back = server.World.Tick + 20 + laterTicks;
                    server.Me.Abilities[(int)AbilitySlot.E] = new AbilityState(0, back, 0);
                    server.Run(300 + pressMs);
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
        /// The server read E on tick 100, one before the dash is back, and refused it. The snapshot of tick 102 leaves open whether that was on 100 or on 101.
        /// The refusal is sent two ticks earlier, so it usually comes first. When it is lost on the way and comes later, it ends the guess.
        /// </summary>
        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public void The_refusal_counts_whether_it_comes_before_the_snapshot_or_after_it(bool isFirst)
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
