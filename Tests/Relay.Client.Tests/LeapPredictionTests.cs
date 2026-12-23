using Relay.Sim;

namespace Relay.Client.Tests
{
    /// <summary>Vex's leap in the picture of his own player (T-137): it answers at once, like every other button, and goes where the server says.</summary>
    public class LeapPredictionTests
    {
        private static SmallServer With(int roundTripMs, Vec2 foe, bool isMarked)
        {
            var server = new SmallServer(roundTripMs, VexKit.Practice, setUp: w =>
            {
                w.Heroes[0].Position = default;
                w.Heroes[3].Position = foe;
                if (isMarked) w.Heroes[0].Mark = new HeroMark(4, 500, 10_000);
            });
            server.RunUntil(() => server.World.Tick >= 30, 5_000);
            return server;
        }

        /// <summary>The picture moves long before an answer could be there, toward the marked one and not to the cursor, and is never put back.</summary>
        [Theory]
        [InlineData(0)]
        [InlineData(30)]
        [InlineData(80)]
        [InlineData(140)]
        public void It_leaps_at_once(int roundTripMs)
        {
            foreach (bool walks in new[] { false, true })
            {
                var server = With(roundTripMs, new Vec2(0, 4_500), isMarked: true);
                if (walks) server.Order(3, Verb.Move, 0, new Vec2(20_000, 4_500));
                server.Run(300);
                server.Client.Cast(AbilitySlot.E, new Vec2(-1, 0));
                server.Run(105);
                string about = $"{roundTripMs} ms, {(walks ? "walks" : "stands")}";
                Assert.True(server.Own.Position.Y > 700, $"{about}: after 0.1 s he is at {server.Own.Position}");
                Assert.Equal(AbilitySlot.E, server.Own.Cast?.Slot);
                server.Run(1_000);
                Assert.Equal(server.Me.Position, server.Own.Position);
                Assert.InRange((server.World.Heroes[3].Position - server.Me.Position).Length, 990, walks ? 7_000 : 1_003);
                Assert.Single(server.Events, e => e.Kind == SimEventKind.Damage && e.SourceId == 1);
                Assert.True(server.Own.Snaps == 0, $"{about}: {string.Join(", ", server.Corrections.Select(c => c.SizeMm))}");
            }
        }

        [Fact]
        public void Without_a_mark_the_picture_stands_still()
        {
            var server = With(80, new Vec2(0, 4_500), isMarked: false);
            server.Client.Cast(AbilitySlot.E, new Vec2(0, 1));
            server.Run(600, () => Assert.Equal((default, null), (server.Own.Position, server.Own.Cast)));
        }

        /// <summary>
        /// Twin Cut and Lunge right after each other. Lunge waits until 20, and by then the client has heard of the mark. A third press, for an afterimage of
        /// nothing, is refused and does not take Lunge away, here as there.
        /// </summary>
        [Theory]
        [InlineData(30)]
        [InlineData(80)]
        [InlineData(140)]
        public void A_leap_that_waits_for_its_mark_starts_once(int roundTripMs)
        {
            foreach (bool isHasty in new[] { false, true })
            {
                var server = With(roundTripMs, new Vec2(1_500, 0), isMarked: false);
                server.Client.Cast(AbilitySlot.Q, new Vec2(1, 0));
                server.Run(100);
                server.Client.Cast(AbilitySlot.E, new Vec2(1, 0));
                if (isHasty)
                {
                    server.Run(70);
                    server.Client.Cast(AbilitySlot.R, new Vec2(1, 0));
                }
                Assert.True(server.RunUntil(() => server.Events.Any(e => e.Kind == SimEventKind.Marked), 1_000));
                server.Order(3, Verb.Move, 0, new Vec2(20_000, 0));
                int furthest = 0, back = 0;
                server.Run(1_500, () =>
                {
                    back = Math.Max(back, furthest - server.Own.Position.X);
                    furthest = Math.Max(furthest, server.Own.Position.X);
                });
                string about = $"{roundTripMs} ms, {isHasty}: back {back}, {string.Join(", ", server.Corrections.Select(c => c.SizeMm))}";
                int[] starts = server.Events.Where(e => e.Kind == SimEventKind.CastStarted && e.SourceId == 1).Select(e => e.Tick).ToArray();
                Assert.Equal(2, starts.Length);
                Assert.Equal(20, starts[1] - starts[0]);
                Assert.True(back < 60, about);
                Assert.Equal(server.Me.Position, server.Own.Position);
                Assert.True(server.Own.Snaps == 0, about);
            }
        }
    }
}
