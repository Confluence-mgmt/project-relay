using Relay.Sim;

namespace Relay.Client.Tests
{
    /// <summary>Mira's beacon and jump in the own game of the client.</summary>
    public class MysticPredictionTests
    {
        private static SmallServer Alone(int roundTripMs)
        {
            var server = new SmallServer(roundTripMs, MiraKit.Practice, setUp: w => w.Heroes[0].Position = default);
            server.Run(1_000);
            return server;
        }

        [Theory]
        [InlineData(30)]
        [InlineData(80)]
        [InlineData(140)]
        public void She_jumps_at_once_and_nothing_jumps_back(int roundTripMs)
        {
            var there = new Vec2(3_000, 4_000);
            var server = Alone(roundTripMs);
            Assert.True(server.Client.Cast(AbilitySlot.E, there));
            server.Run(1_000);
            Assert.Equal(there, Assert.Single(server.World.Beacons).Place);
            Assert.Equal(default, server.Own.Position);

            Assert.True(server.Client.Cast(AbilitySlot.E, new Vec2(1_000, 0)));
            var drawn = new List<Vec2>();
            server.Run(75, () => drawn.Add(server.Own.Position));
            // There within two ticks, and never drawn on the way.
            Assert.Equal(there, server.Own.Position);
            Assert.All(drawn, p => Assert.True(p == default || p == there, $"{p}"));
            server.Run(1_000, () => Assert.Equal(there, server.Own.Position));
            Assert.Equal(there, server.Me.Position);
            Assert.Equal((0, 0), (server.Own.Hops, server.Own.Faults));
        }

        [Fact]
        public void She_walks_on_from_there()
        {
            var server = Alone(80);
            server.Client.Cast(AbilitySlot.E, new Vec2(5_000, 0));
            server.Run(1_000);
            server.Client.Cast(AbilitySlot.E, default);
            server.Run(75);
            server.Client.Move(new Vec2(5_000, 5_000));
            server.Run(1_500);
            Assert.Equal((new Vec2(5_000, 5_000), 0), (server.Own.Position, server.Own.Hops));
            Assert.Equal(server.Me.Position, server.Own.Position);
        }

        /// <summary>Pressed while Q holds her: it waits here as there.</summary>
        [Fact]
        public void The_jump_waits_through_her_own_cast()
        {
            var server = Alone(80);
            server.Client.Cast(AbilitySlot.E, new Vec2(4_000, 0));
            server.Run(1_000);
            server.Client.Cast(AbilitySlot.Q, new Vec2(0, 1_000));
            server.Run(100);
            server.Client.Cast(AbilitySlot.E, new Vec2(1_000, 0));
            server.Run(100);
            Assert.Equal(default, server.Own.Position);
            server.Run(400);
            Assert.Equal(new Vec2(4_000, 0), server.Own.Position);
            server.Run(500);
            Assert.Equal((new Vec2(4_000, 0), 0), (server.Me.Position, server.Own.Hops));
        }

        /// <summary>
        /// Two presses in quick succession, at every moment while the first one still holds her: the jump is shown once, and it is never taken back (ruling R138).
        /// </summary>
        [Theory]
        [InlineData(30)]
        [InlineData(80)]
        [InlineData(140)]
        public void A_quick_double_press_jumps_here_as_there(int roundTripMs)
        {
            var there = new Vec2(4_000, 0);
            for (int gapMs = 0; gapMs <= 500; gapMs += 5)
            {
                var server = Alone(roundTripMs);
                server.Client.Cast(AbilitySlot.E, there);
                if (gapMs > 0) server.Run(gapMs);
                server.Client.Cast(AbilitySlot.E, there);
                int moves = 0, apartMs = 0;
                Vec2 last = server.Own.Position;
                server.Run(1_500, () =>
                {
                    if (server.Own.Position != last) moves++;
                    last = server.Own.Position;
                    if (server.Me.Position == there && last != there) apartMs += 5;
                });
                Assert.True((there, there, 1, 0) == (server.Me.Position, last, moves, server.Own.Hops), $"{gapMs} ms: {server.Me.Position} {last}, {moves} moves, {server.Own.Hops} hops");
                Assert.True(apartMs == 0, $"{gapMs} ms: shown {apartMs} ms after the server had it");
            }
        }

        /// <summary>The first press is stunned away at the server. The jump that waited for the beacon does not come here either.</summary>
        [Fact]
        public void A_stun_that_takes_the_beacon_ends_the_waiting_here_too()
        {
            var server = Alone(80);
            server.Client.Cast(AbilitySlot.E, new Vec2(4_000, 0));
            server.Run(60);
            server.Client.Cast(AbilitySlot.E, default);
            Assert.True(server.RunUntil(() => server.World.Beacons.Length == 1 && server.Me.BufferedCast.HasValue, 300));
            server.Me.Statuses = new[] { new Status(StatusKind.Stun, 4, 0, server.World.Tick + 30) };
            server.Run(300);
            Assert.Empty(server.World.Beacons);
            Assert.Empty(server.Small.Beacons);
            server.Run(2_000, () => Assert.Equal(default, server.Own.Position));
            Assert.False(server.Small.Heroes[0].BufferedCast.HasValue);
        }

        /// <summary>A friend's beacon is no way for her: her own E sets one up, also when his stands already.</summary>
        [Fact]
        public void A_friends_beacon_is_not_her_own()
        {
            var server = Alone(80);
            server.World.SetBeacons(new[] { new Beacon(Team.Blue, 2, 0, new Vec2(0, 4_000), 0, server.World.Tick + 300) });
            server.Run(300);
            server.Client.Cast(AbilitySlot.E, new Vec2(3_000, 0));
            server.Run(1_000, () => Assert.Equal(default, server.Own.Position));
            Assert.Equal(new Vec2(3_000, 0), Assert.Single(server.Small.Beacons).Place);
            Assert.Equal(2, server.World.Beacons.Length);
        }

        /// <summary>She was rooted at the server before the press came. The own game was wrong, and is put right.</summary>
        [Fact]
        public void The_server_has_the_last_word()
        {
            var server = Alone(140);
            server.Client.Cast(AbilitySlot.E, new Vec2(4_000, 0));
            server.Run(1_000);
            server.Me.Statuses = new[] { new Status(StatusKind.Root, 4, 0, server.World.Tick + 60) };
            server.Client.Cast(AbilitySlot.E, default);
            server.Run(60);
            Assert.Equal(new Vec2(4_000, 0), server.Own.Position);
            server.Run(400);
            Assert.Equal((default(Vec2), default(Vec2)), (server.Own.Position, server.Me.Position));
        }
    }
}
