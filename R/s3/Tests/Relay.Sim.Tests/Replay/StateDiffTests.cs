using Relay.Sim.Tests.World;

namespace Relay.Sim.Tests.Replay
{
    public class StateDiffTests
    {
        [Fact]
        public void Names_every_field_that_differs()
        {
            var a = TestWorlds.Busy();
            var b = a.Clone();
            Assert.Empty(StateDiff.Fields(a, b));

            b.Tick++;
            b.TakeCastId();
            b.Seats[2].CommandLoad = 50;
            b.Heroes[0].Position = new Vec2(a.Heroes[0].Position.X, 12_345);
            b.Heroes[0].Windup = null;
            b.Heroes[5].Order = OrderKind.Hold;
            a.Heroes[5].Order = OrderKind.Move;

            var found = StateDiff.Fields(a, b);
            Assert.Equal(new[] { "Heroes[0].Position.Y", "Heroes[0].Windup", "Heroes[5].Order", "Seats[2].CommandLoad", "Tick", "nextCastId" },
                found.Select(f => f.Path).OrderBy(p => p, StringComparer.Ordinal));
            Assert.Contains(found, f => f.Path == "Heroes[5].Order" && f.Expected == "Move" && f.Actual == "Hold");
            Assert.Contains(found, f => f.Path == "Heroes[0].Windup" && f.Actual == "none");
        }

        private sealed class Later
        {
            public int[] Cooldowns = { 1, 2, 3 };
            public List<Vec2> Shields { get; } = new List<Vec2>();
            public Vec2? Aim { get; set; }
            public Later? Nested { get; set; }
        }

        /// <summary>The shapes that abilities will add to the state need no change here.</summary>
        [Fact]
        public void New_kinds_of_fields_are_found()
        {
            var a = new Later { Nested = new Later() };
            var b = new Later { Nested = new Later { Aim = new Vec2(1, 2) }, Cooldowns = new[] { 1, 5 } };
            a.Shields.Add(new Vec2(1, 1));
            a.Shields.Add(new Vec2(2, 2));
            b.Shields.Add(new Vec2(1, 9));

            Assert.Equal(new[]
            {
                "Cooldowns.Length 3 2", "Cooldowns[1] 2 5", "Nested.Aim none (1, 2)", "Shields.Length 2 1", "Shields[0].Y 1 9",
            }, StateDiff.Fields(a, b).Select(f => $"{f.Path} {f.Expected} {f.Actual}").OrderBy(p => p, StringComparer.Ordinal));
        }
    }
}
