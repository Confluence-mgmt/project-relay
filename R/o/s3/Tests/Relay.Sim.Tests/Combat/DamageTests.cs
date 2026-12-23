using Relay.Sim;

namespace Relay.Sim.Tests.Combat
{
    public class DamageTests
    {
        [Theory]
        [InlineData(100, 10_000, 10_000, 100)]
        [InlineData(100, 14_000, 10_000, 140)]
        [InlineData(99, 10_000, 5_000, 49)]      // 49.5 goes down
        [InlineData(3, 15_000, 15_000, 6)]       // 6.75. Flooring after each multiplier: 3 -> 4 -> 6
        [InlineData(5, 15_000, 13_400, 10)]      // 10.05. Flooring after each multiplier: 5 -> 7 -> 9
        [InlineData(7, 5_000, 20_000, 7)]        // exact. Flooring after each multiplier: 7 -> 3 -> 6
        [InlineData(1, 10_000, 1, 1)]            // 0.0001 becomes the minimum
        [InlineData(100, 10_000, 0, 1)]
        [InlineData(int.MaxValue, 10_000, 10_000, int.MaxValue)]
        public void Floor_once_minimum_one(int baseDamage, int attackerBp, int targetBp, int expected) =>
            Assert.Equal(expected, DamageFormula.Compute(baseDamage, attackerBp, targetBp));

        [Fact]
        public void Nonsense_is_refused()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => DamageFormula.Compute(0, 10_000, 10_000));
            Assert.Throws<ArgumentOutOfRangeException>(() => DamageFormula.Compute(1, -1, 10_000));
            Assert.Throws<ArgumentOutOfRangeException>(() => DamageFormula.Compute(1, 10_000, -1));
            Assert.Throws<OverflowException>(() => DamageFormula.Compute(int.MaxValue, 10_001, 10_000));
        }
    }
}
