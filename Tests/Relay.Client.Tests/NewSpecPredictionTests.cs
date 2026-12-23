using Relay.Sim;

namespace Relay.Client.Tests
{
    /// <summary>The specs of Vex and Mira that move the own hero, or no longer do, before the server has answered.</summary>
    public class NewSpecPredictionTests
    {
        private static readonly Vec2 Start = new(-4_000, 0);

        /// <summary>He has marked somebody 4 m away.</summary>
        private static SmallServer Vex(int roundTripMs, UpgradeId upgrade)
        {
            var server = new SmallServer(roundTripMs, VexKit.Practice, setUp: w =>
            {
                w.Heroes[0].Position = Start;
                w.Heroes[3].Position = default;
                w.Heroes[0].Take(new HeroSpec(SpecId.HitAndRun, upgrade), 0);
                w.Heroes[0].Mark = new HeroMark(4, 0, 100_000);
            });
            server.Run(1_000);
            return server;
        }

        [Theory]
        [InlineData(30)]
        [InlineData(80)]
        [InlineData(140)]
        public void The_way_back_needs_no_answer(int roundTripMs)
        {
            var server = Vex(roundTripMs, UpgradeId.None);
            Assert.True(server.Client.Cast(AbilitySlot.E, new Vec2(1, 0)));
            server.Run(800);
            Assert.InRange(server.Own.Position.X, -1_100, -900);
            // The own hero is home before the server's is, and is never drawn on the way.
            bool wasAhead = false;
            server.Run(1_000, () =>
            {
                wasAhead |= server.Own.Position == Start && server.Me.Position != Start;
                Assert.True(server.Own.Position == Start || server.Own.Position.X >= -1_100, $"{server.Own.Position}");
            });
            Assert.True(wasAhead);
            Assert.Equal((Start, Start), (server.Own.Position, server.Me.Position));
            Assert.Equal((0, 0), (server.Own.Hops, server.Own.Faults));
        }

        [Fact]
        public void With_Patience_the_button_takes_him_back_at_once()
        {
            var server = Vex(100, UpgradeId.Patience);
            server.Client.Cast(AbilitySlot.E, new Vec2(1, 0));
            server.Run(1_000);
            var newest = server.Client.State.Newest!;
            Assert.Equal(1, newest.ButtonOf(server.Client.KitOf(1)!, AbilitySlot.E).Charges);
            Assert.Equal(0, newest.Own!.Abilities[(int)AbilitySlot.E].Charges);
            server.Client.Cast(AbilitySlot.E, new Vec2(1, 0));
            server.Run(70);
            Assert.Equal(Start, server.Own.Position);
            Assert.NotEqual(Start, server.Me.Position);
            server.Run(1_000, () => Assert.Equal(Start, server.Own.Position));
            Assert.Equal(Start, server.Me.Position);
        }

        [Fact]
        public void A_Healer_stays_where_she_is()
        {
            var server = new SmallServer(100, MiraKit.Practice, setUp: w =>
            {
                w.Heroes[0].Position = Start;
                w.Heroes[0].Take(new HeroSpec(SpecId.Healer), 0);
            });
            server.Run(1_000);
            server.Client.Cast(AbilitySlot.E, new Vec2(3_000, 0));
            server.Run(1_000);
            Assert.Single(server.World.Beacons);
            server.Client.Cast(AbilitySlot.E, new Vec2(1, 0));
            server.Run(1_000, () => Assert.Equal(Start, server.Own.Position));
            Assert.Empty(server.World.Beacons);
            Assert.Equal((0, 0), (server.Own.Hops, server.Own.Faults));
        }
    }
}
