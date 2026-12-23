using Relay.Content;
using Relay.Sim;

namespace Relay.Client.Tests
{
    public class RecallPredictionTests
    {
        /// <summary>The own hero stands still at once, stays until the server says that it is home, and the jump counts as no error.</summary>
        [Fact]
        public void The_own_hero_waits_and_jumps()
        {
            var server = new SmallServer(140, map: MatchMaps.FullCrossroads.Map, setUp: w => w.Heroes[0].Position = new Vec2(-50_000, 0));
            server.Run(1_000);
            Assert.True(server.Client.Move(new Vec2(-30_000, 0)));
            server.Run(1_000);
            Assert.True(server.Client.Recall());
            server.Run(80);
            Vec2 stands = server.Own.Position;
            Assert.True((stands - new Vec2(-50_000, 0)).Length > 3_000);
            for (int i = 0; i < 48; i++)
            {
                server.Run(100);
                Assert.InRange((server.Own.Position - stands).Length, 0, 400);
            }
            Assert.NotNull(server.Client.State.Newest!.Find(1)!.Value.RecallStartTick);
            int snaps = server.Own.Snaps;
            server.Run(800);
            Assert.Equal((new Vec2(-68_000, 2_000), snaps, 0), (server.Own.Position, server.Own.Snaps, server.Own.Faults));
            // From there it goes on as always.
            Assert.True(server.Client.Move(new Vec2(-60_000, 5_000)));
            server.Run(3_000);
            Assert.Equal(new Vec2(-60_000, 5_000), server.Own.Position);
        }

        /// <summary>Whoever still presses the button when he arrives begins a new recall at the fountain. That is no reason to call the jump an error.</summary>
        [Fact]
        public void Pressing_all_the_time_is_no_error()
        {
            var server = new SmallServer(140, map: MatchMaps.FullCrossroads.Map, setUp: w => w.Heroes[0].Position = new Vec2(-50_000, 0));
            server.Run(1_000);
            int corrections = server.Own.Corrections;
            for (int i = 0; i < 170; i++)
            {
                server.Client.Recall();
                server.Run(35);
            }
            Assert.Equal(new Vec2(-68_000, 2_000), server.Me.Position);
            Assert.InRange(server.World.Tick - server.Me.RecallStartTick!.Value, 1, 60);
            Assert.Equal((server.Me.Position, corrections, 0), (server.Own.Position, server.Own.Corrections, server.Own.Snaps));
        }

        /// <summary>The client is some ticks ahead of the server, so it would be home first. But something can still end it there.</summary>
        [Fact]
        public void It_never_goes_home_by_itself()
        {
            var server = new SmallServer(140, map: MatchMaps.FullCrossroads.Map, setUp: w => w.Heroes[0].Position = new Vec2(-50_000, 0));
            server.Run(1_000);
            server.Client.Recall();
            Assert.True(server.RunUntil(() => server.World.Tick == server.Me.RecallStartTick + RecallStage.ChannelTicks - 1, 6_000));
            Assert.Equal(new Vec2(-50_000, 0), server.Own.Position);
            server.Me.Statuses = new[] { new Status(StatusKind.Stun, 4, 0, server.World.Tick + 10) };
            server.Run(1_000, () => Assert.Equal(new Vec2(-50_000, 0), server.Own.Position));
            Assert.Null(server.Me.RecallStartTick);
        }

        [Fact]
        public void A_stopped_recall_is_forgotten()
        {
            var server = new SmallServer(140, map: MatchMaps.FullCrossroads.Map, setUp: w => w.Heroes[0].Position = new Vec2(-50_000, 0));
            server.Run(1_000);
            server.Client.Recall();
            server.Run(1_000);
            server.Client.Move(new Vec2(-45_000, 0));
            server.Run(8_000);
            Assert.Null(server.Me.RecallStartTick);
            Assert.Equal((new Vec2(-45_000, 0), 0), (server.Own.Position, server.Own.Snaps));
        }
    }
}
