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
    }
}
