using Relay.Sim;

namespace Relay.Sim.Tests.Match
{
    public class RankTests
    {
        [Fact]
        public void New_ranks()
        {
            foreach (var (gold, rank) in new[]
            {
                (0, 0), (249, 0), (250, 1), (599, 1), (600, 2), (1049, 2), (1050, 3), (1599, 3), (1600, 4),
                (2249, 4), (2250, 5), (2999, 5), (3000, 6), (3850, 6), (1_000_000, 6),
            })
                Assert.Equal(rank, RankRules.RankOf(gold));

            int[] maxHp = { 0, 40, 80, 120, 160, 200, 240 };
            int[] attackerBp = { 10_000, 10_300, 10_600, 10_900, 11_200, 11_500, 11_800 };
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

            // 40% from a block and 18% from rank six are 158%. Multiplied one by one they would be 165.2%.
            Assert.Equal(15_800, RankRules.AttackerBp(6, 4000, UnitKind.Hero));
            Assert.Equal(158, DamageFormula.Compute(100, RankRules.AttackerBp(6, 4000, UnitKind.Hero), DamageFormula.FullBp));
        }

        [Fact]
        public void Hp_goes_up_with_the_rank_unless_dead()
        {
            Assert.Equal(541, RankRules.HpAfterRankChange(501, 0, 1));
            Assert.Equal(81, RankRules.HpAfterRankChange(1, 3, 5)); // two ranks on one tick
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
