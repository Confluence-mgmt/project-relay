using Relay.Sim;

namespace Relay.Client.Tests
{
    /// <summary>T-085 on top of T-092: the held block and the quick kick are only rules to the prediction. Nothing in it knows of them.</summary>
    public class BlockAndKickPredictionTests
    {
        private static readonly Vec2 East = new(Direction.Scale, 0);

        [Theory]
        [InlineData(0)]
        [InlineData(80)]
        [InlineData(140)]
        public void The_block_goes_to_the_cursor_at_once_and_he_steps_aside_behind_it(int roundTripMs)
        {
            var server = new SmallServer(roundTripMs, setUp: w => w.Heroes[0].Position = default);
            server.Run(1_000);
            server.Client.Move(new Vec2(0, 20_000));
            server.Run(500);
            Assert.Equal(new Vec2(0, Direction.Scale), server.Own.Facing);
            Assert.True(server.Client.CastAt(AbilitySlot.W, new Vec2(9_000, server.Own.Position.Y)));
            server.Run(40);
            Assert.InRange(server.Own.Facing.X, Direction.Scale - 20, Direction.Scale);
            Vec2 front = server.Own.Facing, at = server.Own.Position;
            server.Client.Move(new Vec2(-20_000, 0));
            int wrong = 0;
            server.Run(1_500, () => wrong += server.Own.Facing == front ? 0 : 1);
            Assert.Equal(0, wrong);
            Assert.InRange((server.Own.Position - at).Length, 2_300, 4_500); // slowly
            Assert.Equal((0, 0, 0), (server.Own.Snaps, server.Own.Hops, server.Own.Faults));
            server.Run(3_000);
            Assert.True((server.Own.Position - server.Me.Position).Length < 1_000);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(80)]
        [InlineData(140)]
        public void The_kick_leaves_from_where_he_is_drawn(int roundTripMs)
        {
            var server = new SmallServer(roundTripMs, setUp: w => w.Heroes[0].Position = default);
            server.Run(1_000);
            server.Client.CastAt(AbilitySlot.R, new Vec2(9_000, 0));
            server.Run(40);
            Assert.Equal((AbilitySlot.R, East), (server.Own.Cast!.Value.Slot, server.Own.Cast.Value.Aim));
            server.Run(1_500);
            Assert.Equal(server.Me.Position, server.Own.Position);
            Assert.True(server.Me.Position.X > 1_900);
            Assert.Equal((0, 0, 0), (server.Own.Snaps, server.Own.Hops, server.Own.Faults));
        }

        [Fact]
        public void Both_are_aimed_from_the_truth_in_a_glide()
        {
            foreach (var slot in new[] { AbilitySlot.W, AbilitySlot.R })
            {
                var server = new SmallServer(0, setUp: w => w.Heroes[0].Position = default);
                server.Run(1_000);
                server.Me.Position += new Vec2(0, 1_200);
                Assert.True(server.RunUntil(() => server.Own.Corrections == 1, 200));
                Assert.True(server.Client.CastAt(slot, new Vec2(4_000, 1_200)));
                server.Run(40);
                Assert.Equal(East, server.Own.Facing);
                Assert.True(server.Own.Position.Y < 600);
                server.Run(100);
                Assert.Equal((Direction.Scale, 0), (server.Me.Facing.X, server.Me.Facing.Y));
            }
        }
    }
}
