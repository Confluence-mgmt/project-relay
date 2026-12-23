using System;
using NUnit.Framework;
using Relay.Sim;

namespace Relay.Game.Tests
{
    /// <summary>The shared code must give the same answers here as on the server.</summary>
    public class SharedCodeTests
    {
        /// <summary>Unity ignores overflow unless csc.rsp beside the assembly turns the check on.</summary>
        [Test]
        public void Overflow_throws_in_unity()
        {
            Assert.Throws<OverflowException>(() => Add(new Vec2(int.MaxValue, 0), new Vec2(1, 0)));
        }

        private static Vec2 Add(Vec2 a, Vec2 b) => a + b;

        /// <summary>The numbers are those of Tests/Relay.Sim.Tests, which run under .NET.</summary>
        [Test]
        public void Unity_matches_dotnet()
        {
            // RandomStreamTests.Known_values
            var stream = new RandomStream(12345, "waves");
            foreach (uint expected in new uint[] { 0x8db3585f, 0x839d3007, 0xfa40ca4d, 0xb32de95a })
                Assert.AreEqual(expected, stream.NextUInt32());
            foreach (int expected in new[] { 75, 27, 7, 17, 83, 80 })
                Assert.AreEqual(expected, stream.Next(100));

            // StateHasherTests.Same_result_in_a_new_process
            stream = new RandomStream(12345, "waves");
            for (int i = 0; i < 3; i++) stream.NextUInt32();
            var hasher = new StateHasher();
            hasher.AddLength(3);
            hasher.Add(-1200);
            hasher.Add(-9000000000L);
            hasher.Add(true);
            stream.WriteTo(hasher);
            Assert.AreEqual(0xeb223608e0aa3b4cUL, hasher.Checksum);

            // DirectionTests
            Assert.AreEqual(new Vec2(1, 2), Direction.From(new Vec2(3, 4)).Offset(2));
            Assert.AreEqual(Direction.Scale / 2, Direction.From(new Vec2(571, 989)).X);

            // SweepTests.Touching_counts_as_a_hit, and RangeTests.Corner_to_corner_does_not_overflow
            Assert.IsTrue(Sweep.TryHit(default, new Vec2(3000, 4000), new Vec2(1760, 3180), 500, out ImpactTime time));
            Assert.AreEqual(ImpactTime.Denominator * 18 / 25, time.Numerator);
            Assert.IsFalse(Sweep.TryHit(default, new Vec2(3000, 4000), new Vec2(1760, 3181), 500, out _));
            Assert.IsFalse(Ranges.InRange(new Vec2(-72_000, -40_000), new Vec2(72_000, 40_000), 164_730));
            Assert.IsTrue(Ranges.InRange(new Vec2(-72_000, -40_000), new Vec2(72_000, 40_000), 164_731));

            // AngleTests: 60 degrees is in, 61 is out.
            Direction east = Direction.From(new Vec2(1, 0));
            Assert.IsTrue(Angles.WithinHalfAngle(east, new Vec2(1000, 1732), 60));
            Assert.IsFalse(Angles.WithinHalfAngle(east, new Vec2(970, 1749), 60));
        }
    }
}
