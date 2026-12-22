using Relay.Sim;

namespace Relay.Sim.Tests.Match
{
    public class RankTests
    {
        [Fact]
        public void Ranks_and_bonuses()
        {
            foreach (var (gold, rank) in new[]
            {
                (0, 0), (399, 0), (400, 1), (799, 1), (800, 2), (1199, 2), (1200, 3), (1599, 3), (1600, 4),
                (1999, 4), (2000, 5), (2399, 5), (2400, 6), (2799, 6), (2800, 6), (1_000_000, 6),
            })
                Assert.Equal(rank, RankRules.RankOf(gold));

            int[] maxHp = { 0, 25, 50, 75, 100, 125, 150 };
            int[] attackerBp = { 10_000, 10_200, 10_400, 10_600, 10_800, 11_000, 11_200 };
            for (int rank = 0; rank <= 6; rank++)
            {
                Assert.Equal(maxHp[rank], RankRules.MaxHpBonus(rank));
                foreach (var target in new[] { UnitKind.Hero, UnitKind.MeleeMinion, UnitKind.RangedMinion, UnitKind.SiegeRam })
                    Assert.Equal(attackerBp[rank], RankRules.AttackerBp(rank, 0, target));
                foreach (var target in new[] { UnitKind.Camp, UnitKind.Boss, UnitKind.Gate, UnitKind.Core })
                {
                    Assert.Equal(10_000, RankRules.AttackerBp(rank, 0, target));
                    Assert.Equal(14_000, RankRules.AttackerBp(rank, 4000, target));
                }
            }

            // 40% from a block and 12% from rank six are 152%. Multiplied one by one they would be 156.8%.
            Assert.Equal(15_200, RankRules.AttackerBp(6, 4000, UnitKind.Hero));
            Assert.Equal(152, DamageFormula.Compute(100, RankRules.AttackerBp(6, 4000, UnitKind.Hero), DamageFormula.FullBp));
        }

        [Fact]
        public void Hp_goes_up_with_the_rank_unless_dead()
        {
            Assert.Equal(526, RankRules.HpAfterRankChange(501, 0, 1));
            Assert.Equal(51, RankRules.HpAfterRankChange(1, 3, 5)); // two ranks on one tick
            Assert.Equal(501, RankRules.HpAfterRankChange(501, 6, 6));
            Assert.Equal(0, RankRules.HpAfterRankChange(0, 2, 3)); // a rank never brings a hero back
        }

        [Fact]
        public void Nonsense_is_refused()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => RankRules.RankOf(-1));
            Assert.Throws<ArgumentOutOfRangeException>(() => RankRules.MaxHpBonus(-1));
            Assert.Throws<ArgumentOutOfRangeException>(() => RankRules.MaxHpBonus(7));
            Assert.Throws<ArgumentOutOfRangeException>(() => RankRules.AttackerBp(7, 0, UnitKind.Hero));
            Assert.Throws<ArgumentOutOfRangeException>(() => RankRules.AttackerBp(1, -1, UnitKind.Hero));
            Assert.Throws<ArgumentOutOfRangeException>(() => RankRules.AttackerBp(1, 0, (UnitKind)99));
            Assert.Throws<ArgumentOutOfRangeException>(() => RankRules.HpAfterRankChange(-1, 0, 1));
            Assert.Throws<ArgumentOutOfRangeException>(() => RankRules.HpAfterRankChange(100, 2, 1));
        }
    }
}
