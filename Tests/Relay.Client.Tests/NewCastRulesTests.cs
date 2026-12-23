using Relay.Sim;

namespace Relay.Client.Tests
{
    /// <summary>The own hero under rulings R69 to R73: what the server does there, the client has to expect.</summary>
    public class NewCastRulesTests
    {
        /// <summary>
        /// Ruling R73. The stun is over on tick 60. The dash is pressed so that it reaches the server in the last four ticks of it, and must
        /// then start once, on its tick, and go on. The snapshot in between says "stunned" and not that a press is kept.
        /// </summary>
        [Theory]
        [InlineData(0)]
        [InlineData(30)]
        [InlineData(80)]
        [InlineData(140)]
        public void A_press_in_the_end_of_a_stun_starts_once(int roundTripMs)
        {
            foreach (var kind in new[] { StatusKind.Stun, StatusKind.Root })
                foreach (int early in new[] { 2, 3 })
                {
                    const int end = 60;
                    var server = new SmallServer(roundTripMs, setUp: w => w.Heroes[0].Position = new Vec2(0, 0));
                    server.RunUntil(() => server.World.Tick >= 30, 5_000);
                    server.Me.Statuses = new[] { new Status(kind, 4, 0, end) };
                    Assert.True(server.RunUntil(() => server.Own.IsKnown && server.Own.Tick >= end - early - 0.5, 5_000));
                    server.Client.Cast(AbilitySlot.E, new Vec2(1, 0));

                    int furthest = 0, back = 0;
                    server.Run(600, () =>
                    {
                        int x = server.Own.Position.X;
                        back = Math.Max(back, furthest - x);
                        furthest = Math.Max(furthest, x);
                    });
                    string about = $"{kind}, {roundTripMs} ms, {early} early: started on {string.Join(", ", server.Events.Where(e => e.Kind == SimEventKind.CastStarted).Select(e => e.Tick))}, back by {back} mm, {server.Corrections.Count} corrections";
                    Assert.True(server.Events.Single(e => e.Kind == SimEventKind.CastStarted).Tick >= end, about);
                    Assert.Equal(new Vec2(4_500, 0), server.Own.Position);
                    // It never flies off and is put back.
                    Assert.True(back < 50, about);
                }
        }

        /// <summary>
        /// Ruling R70. The kick's slide is slower than a walk. A foe who slides up to him stops at his body, and he must not be shown
        /// pushed away by someone who walks on.
        /// </summary>
        [Theory]
        [InlineData(30)]
        [InlineData(80)]
        [InlineData(140)]
        public void A_foe_who_slides_up_to_him_does_not_push_him(int roundTripMs)
        {
            foreach (int distance in new[] { 1_300, 2_000, 2_900 })
            {
                var server = new SmallServer(roundTripMs, setUp: w =>
                {
                    w.Heroes[0].Position = new Vec2(0, 0);
                    w.Heroes[3].Position = new Vec2(distance, 0);
                });
                server.RunUntil(() => server.World.Tick >= 30, 5_000);
                server.Order(3, Verb.CastR, 0, new Vec2(-1_000, 0));
                int furthest = 0;
                server.Run(900, () => furthest = Math.Max(furthest, (int)server.Own.Position.Length)); // the slide is over on 12, when the dragon leaves
                Assert.InRange(server.World.Heroes[3].Position.X, 900, Math.Max(1_000, distance - 1_998));
                Assert.True(furthest <= 20, $"{roundTripMs} ms, from {distance}: shown {furthest} mm away from where he stands");
            }
        }

        /// <summary>Ruling R71: the recovery begins with the contact. The snapshot needs no new field for it, because the cast then began earlier.</summary>
        [Fact]
        public void After_a_charge_he_walks_when_the_server_says_so()
        {
            var server = new SmallServer(80, BraumKit.Hero, setUp: w =>
            {
                w.Heroes[0].Position = new Vec2(0, 0);
                w.Heroes[3].Position = new Vec2(1_500, 0);
            });
            server.RunUntil(() => server.World.Tick >= 30, 5_000);
            server.Client.Cast(AbilitySlot.E, new Vec2(1, 0));
            server.Run(35);
            server.Client.Move(new Vec2(0, 9_000));
            server.Run(1_000);
            var contact = server.Events.Single(e => e.Kind == SimEventKind.Damage && e.SourceId == 1);
            var press = server.Events.Single(e => e.Kind == SimEventKind.CastStarted && e.SourceId == 1);
            Assert.Equal(4, contact.Tick - press.Tick);
            // At most one tick of the charge, when it began a tick sooner or later than expected. Eight ticks of walking would be 1.3 m.
            Assert.All(server.Corrections, c => Assert.True(c.SizeMm <= 4_000 / 9, $"{c.SizeMm} mm"));
            Assert.Equal(0, server.Own.Snaps);
        }

        /// <summary>A nervous double press: the server refuses the second one, and the arms stay up in the picture too, all the time.</summary>
        [Theory]
        [InlineData(30)]
        [InlineData(80)]
        [InlineData(140)]
        public void A_double_press_leaves_the_arms_up(int roundTripMs)
        {
            foreach (int gapMs in new[] { 70, 135, 200 })
            {
                var server = new SmallServer(roundTripMs, setUp: w => w.Heroes[0].Position = new Vec2(0, 0));
                server.RunUntil(() => server.World.Tick >= 30, 5_000);
                server.Client.Cast(AbilitySlot.W, new Vec2(1, 0));
                server.Run(gapMs);
                server.Client.Cast(AbilitySlot.W, new Vec2(1, 0));
                server.Run(35);
                server.Run(900, () => Assert.True(server.Own.Cast.HasValue, $"{roundTripMs} ms, second press after {gapMs} ms: his arms came down in the picture"));
                Assert.True(server.Me.IsBlocking);
            }
        }

        /// <summary>A foe behind his arms walks into him, at half his speed. He is shown pushed as far as he is, and not twice as fast.</summary>
        [Theory]
        [InlineData(80)]
        [InlineData(140)]
        public void A_blocking_foe_pushes_slowly(int roundTripMs)
        {
            var server = new SmallServer(roundTripMs, setUp: w =>
            {
                w.Heroes[0].Position = new Vec2(0, 0);
                w.Heroes[3].Position = new Vec2(2_500, 0);
            });
            server.RunUntil(() => server.World.Tick >= 30, 5_000);
            server.Order(3, Verb.CastW, 0, new Vec2(-1_000, 0));
            server.Order(3, Verb.Move, 0, new Vec2(-20_000, 0));
            server.Run(2_000);
            Assert.True(server.Me.Position.X < -200, "He was not pushed.");
            Assert.All(server.Corrections, c => Assert.True(c.SizeMm <= 100, $"{c.SizeMm} mm"));
        }

        /// <summary>
        /// Ruling R101. He walks east and presses W to the north: the picture turns on the next tick, long before the server can say anything, and it
        /// stays turned while he walks on. When he attacks, his arms come down here too.
        /// </summary>
        [Theory]
        [InlineData(30)]
        [InlineData(80)]
        [InlineData(140)]
        public void A_block_faces_the_cursor_at_once(int roundTripMs)
        {
            var server = new SmallServer(roundTripMs, setUp: w =>
            {
                w.Heroes[0].Position = new Vec2(0, 0);
                w.Heroes[3].Position = new Vec2(9_000, 0);
            });
            var north = new Vec2(0, Direction.Scale);
            server.RunUntil(() => server.World.Tick >= 30, 5_000);
            server.Client.Move(new Vec2(20_000, 0));
            server.Run(400);
            Assert.Equal(new Vec2(Direction.Scale, 0), server.Own.Facing);
            server.Client.Cast(AbilitySlot.W, new Vec2(0, 1_000));
            server.Run(35);
            Assert.False(server.Me.IsBlocking && roundTripMs > 70, "The server knew before the picture.");
            Assert.Equal((AbilitySlot.W, north, north), (server.Own.Cast!.Value.Slot, server.Own.Cast.Value.Aim, server.Own.Facing));
            int corrections = server.Corrections.Count, x = server.Own.Position.X;
            server.Run(1_500, () => Assert.Equal(north, server.Own.Facing));
            Assert.InRange(server.Own.Position.X - x, 1_500 * 2_750 / 1_000 - 200, 1_500 * 2_750 / 1_000 + 200);
            Assert.InRange(server.Corrections.Count - corrections, 0, 3);
            Assert.True(server.Client.State.Newest!.Find(1)!.Value.IsBlocking);

            // Someone who only sees the snapshots knows when it is over.
            server.Client.Attack(4);
            server.Run(35);
            Assert.Null(server.Own.Cast);
            server.Run(300);
            Assert.False(server.Client.State.Newest!.Find(1)!.Value.IsBlocking);
            Assert.False(server.Me.IsBlocking);
            Assert.Equal(0, server.Own.Snaps);
        }
    }
}
