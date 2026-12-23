using Relay.Sim;

namespace Relay.Sim.Tests.World
{
    public class SimEventTests
    {
        [Fact]
        public void Numbers_increase()
        {
            var world = TestWorlds.New();
            var all = new List<SimEvent>();
            for (var i = 0; i < 3; i++)
            {
                var tick = new TickData();
                tick.AddEvent(world, SimEventKind.AttackStarted, 1, 1, 4);
                tick.AddEvent(world, SimEventKind.Damage, 1, 1, 4, 100);
                all.AddRange(tick.Events);
                world.Tick++;
                world = world.Clone(); // the count is part of the state, so a restored match goes on from it
            }

            Assert.Equal(new[] { 1, 2, 3, 4, 5, 6 }, all.Select(e => e.Number));
            Assert.Equal(new[] { 0, 0, 1, 1, 2, 2 }, all.Select(e => e.Tick));

            // The number belongs to the match, not to the kind of event.
            var last = new TickData();
            foreach (var kind in Enum.GetValues<SimEventKind>()) last.AddEvent(world, kind, 1, 1, 4);
            Assert.Equal(Enumerable.Range(7, 13), last.Events.Select(e => e.Number));
        }

        // The numbers go over the wire, so a kind keeps its number for good.
        [Fact]
        public void Kinds_keep_their_number() => Assert.Equal(new[]
        {
            (SimEventKind.AttackStarted, 1), (SimEventKind.AttackCancelled, 2), (SimEventKind.Damage, 3), (SimEventKind.Miss, 4),
            (SimEventKind.CastStarted, 5), (SimEventKind.CastReleased, 6), (SimEventKind.CastCancelled, 7), (SimEventKind.Blocked, 8),
            (SimEventKind.ShieldGained, 9), (SimEventKind.ShieldDamaged, 10), (SimEventKind.StatusApplied, 11), (SimEventKind.Executed, 12), (SimEventKind.Marked, 13), (SimEventKind.HealthGained, 14),
        }, Enum.GetValues<SimEventKind>().Select(k => (k, (int)k)));

        [Fact]
        public void Values_land_in_their_own_field()
        {
            var world = TestWorlds.New();
            world.Tick = 106;
            var tick = new TickData();
            tick.AddEvent(world, SimEventKind.Damage, 8, 1, 4, 100, SimEventFlags.Lethal);

            var e = Assert.Single(tick.Events);
            Assert.Equal(106, e.Tick);
            Assert.Equal(1, e.Number);
            Assert.Equal(8, e.CastId);
            Assert.Equal(1, e.SourceId);
            Assert.Equal(4, e.TargetId);
            Assert.Equal(SimEventKind.Damage, e.Kind);
            Assert.Equal(100, e.Amount);
            Assert.Equal(SimEventFlags.Lethal, e.Flags);
        }

        [Fact]
        public void Cast_ids_increase_and_are_never_none()
        {
            var world = TestWorlds.New();
            Assert.Equal(new[] { 1, 2, 3 }, new[] { world.TakeCastId(), world.TakeCastId(), world.Clone().TakeCastId() });
        }
    }
}
