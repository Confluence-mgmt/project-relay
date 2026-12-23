using Relay.Sim;
using Relay.Sim.Tests.World;
using static Relay.Sim.Tests.World.TestField;

namespace Relay.Sim.Tests.Match
{
    /// <summary>Levels in a running match (docs/design/STATS.md, "Levels"). What each death is worth alone is in ExperienceTests.</summary>
    public class LevelTests
    {
        /// <summary>With real heroes, for blue and for red.</summary>
        private static void BothWays(Action<EconomyMatch> play)
        {
            foreach (bool isSwapped in new[] { false, true }) play(new EconomyMatch(isSwapped, hero: JinwooKit.Hero));
        }

        private static int[] Experience(EconomyMatch match) => Enumerable.Range(0, 6).Select(seat => match.Hero(seat).Experience.Hundredths).ToArray();

        [Fact]
        public void Gold_makes_nobody_stronger() => BothWays(match =>
        {
            match.Give(0, 5_000).Until(40);
            Assert.Equal((5_000, 1, 0, 880), (match.Gold(1), match.Hero(1).Level, match.Hero(1).Experience.Hundredths, match.Hero(1).MaxHp));
            Assert.Empty(match.Announced(MatchEventKind.LevelReached));
        });

        [Fact]
        public void Who_stands_near_a_dying_minion_learns() => BothWays(match =>
        {
            // Seat 0 is 12 m away, seat 1 is 1 mm further, seat 2 is dead beside it. It falls to a minion, so nobody has the last hit.
            int own = match.Minion(Team.Blue, x: 20_000), minion = match.Minion(Team.Red);
            match.Place(0, 12_000, 0).Place(1, 12_001, 0).Place(2, 0, 500).Place(3, 0, 1_000).Hit(2, 4, 3).Hit(5, own, minion).Until(6);
            Assert.Equal(new[] { 1_200, 0, 0, 0, 0, 0 }, Experience(match).Select((e, seat) => seat == 3 ? 0 : e)); // seat 3 has that of the hero

            // Two share it, 65% each. Whoever lands the last hit has his part from anywhere (ruling R119).
            match.Place(0, 60_000, 0).Hit(8, 1, match.Minion(Team.Red)).Until(9);
            Assert.Equal((1_200 + 1_200, 0), (Experience(match)[0], Experience(match)[1]));
            match.Place(1, 3_000, 0).Hit(10, 1, match.Minion(Team.Red)).Until(11);
            Assert.Equal((2_400 + 780, 780), (Experience(match)[0], Experience(match)[1]));
        });

        [Fact]
        public void A_hero_a_camp_and_nothing_for_a_gate() => BothWays(match =>
        {
            // 40 for level 1. The killer and the helper share it, however far away. The third is near and gets his part too: 43% each.
            match.Place(0, 40_000, 0).Place(1, -40_000, 9_000).Place(2, 3_000, 0).Place(3, 0, 0);
            match.Hit(2, 2, 4, 10).Hit(5, 1, 4).Until(6);
            Assert.Equal(new[] { 1_720, 1_720, 1_720, 0, 0, 0 }, Experience(match));
            match.Until(301).Hit(302, 1, WestFang).Hit(303, 2, RedUpperGate).Until(304);
            Assert.Equal(new[] { 1_720 + 4_800, 1_720, 1_720 }, Experience(match).Take(3));
        });

        /// <summary>
        /// 30 and 10 for each level of the dead one. Four levels between the two are three more than one, so 60% more for the smaller and 60% less for the
        /// larger. What counts is the level of now, of both of them.
        /// </summary>
        [Fact]
        public void The_levels_of_both_decide_what_a_hero_is_worth() => BothWays(match =>
        {
            match.Place(0, 0, 0).Place(1, 60_000, 0).Place(2, 60_000, 0).Place(3, 0, 1_000).Place(4, -60_000, 0).Place(5, -60_000, 0);
            match.Hero(3).RaiseTo(5);
            match.Hit(2, 1, 4).Until(3);
            Assert.Equal((12_800, 2), (match.Hero(0).Experience.Hundredths, match.Hero(0).Level)); // 80 + 60%

            int before = match.Hero(3).Experience.Hundredths, back = match.ReturnTick(3) + 200;
            match.Until(back).Place(3, -60_000, 1_000).Hit(back + 1, 4, 2).Until(back + 2);
            Assert.Equal(1_600, match.Hero(3).Experience.Hundredths - before); // 40 - 60%. His two friends are 120 m from it
        });

        /// <summary>250 on each pulse for a Jinwoo with 25 armor.</summary>
        [Fact]
        public void A_fountain_asks_for_no_armor() => BothWays(match =>
        {
            match.Until(1).Place(0, 68_000, 0).Until(16);
            Assert.Equal(880 - 250, match.Hero(0).Hp);
        });

        /// <summary>As with its gold (ruling R41): 24 of the 48 for the first of each team who landed one.</summary>
        [Fact]
        public void A_camp_that_falls_to_both_pays_each_half() => BothWays(match =>
        {
            match.Until(301).Hit(302, 1, WestFang).Hit(302, 4, WestFang).Until(303);
            Assert.Equal(new[] { 2_400, 0, 0, 2_400, 0, 0 }, Experience(match));
        });

        [Fact]
        public void A_level_counts_from_the_next_tick() => BothWays(match =>
        {
            // Five camps on one tick are 240: level 4. The blow that lands on it is still one of level 1, 100 against 25 armor.
            match.Place(0, 0, 0).Place(3, 1_000, 0);
            match.Until(301).Send(0, Verb.AttackTarget, 4);
            for (int camp = 0; camp < 5; camp++) match.Hit(307, 1, WestFang + camp);
            match.Hero(0).Hp = 500;
            match.Until(308);
            // 38 health for each of three levels.
            Assert.Equal((4, 614, 994, 800), (match.Hero(0).Level, match.Hero(0).Hp, match.Hero(0).MaxHp, match.Hero(3).Hp));
            Assert.Equal(new[] { (307, 1, 0, 4) }, match.Announced(MatchEventKind.LevelReached));
            // The next one is on 337: 109 against 25. On 330 everybody got his point of the second.
            match.Until(338);
            Assert.Equal(800 + 1 - 87, match.Hero(3).Hp);
        });

        [Fact]
        public void The_dead_go_up_and_stay_dead() => BothWays(match =>
        {
            match.Until(301).Hit(302, 4, 1);
            for (int camp = 0; camp < 3; camp++) match.Hit(303, 1, WestFang + camp);
            match.Until(304);
            Assert.Equal((3, 0, 956), (match.Hero(0).Level, match.Hero(0).Hp, match.Hero(0).MaxHp));
            match.Until(match.ReturnTick(0) + 1);
            Assert.Equal((3, 956, 956), (match.Hero(0).Level, match.Hero(0).Hp, match.Hero(0).HighestMaxHp));
        });

        [Fact]
        public void The_ultimate_comes_with_the_third_level() => BothWays(match =>
        {
            match.Until(302).Send(0, Verb.CastR, x: 1_000).Until(303);
            Assert.Equal(CastRefusalReason.NotReady, Assert.Single(match.Last.CastRefusals).Reason);
            for (int camp = 0; camp < 3; camp++) match.Hit(305, 1, WestFang + camp);
            match.Until(306).Send(0, Verb.CastR, x: 1_000).Until(307);
            Assert.Empty(match.Last.CastRefusals);
            Assert.Equal(AbilitySlot.R, match.Hero(0).Cast!.Value.Slot);
        });

        [Fact]
        public void The_last_level_is_the_last() => BothWays(match =>
        {
            for (int i = 0; i < 120; i++) match.Hit(3, 1, match.Minion(Team.Red));
            match.Until(4);
            Assert.Equal((10, 126_000, 1_222), (match.Hero(0).Level, match.Hero(0).Experience.Hundredths, match.Hero(0).MaxHp));
            match.Hit(5, 1, match.Minion(Team.Red)).Until(6);
            Assert.Equal(126_000, match.Hero(0).Experience.Hundredths);
            Assert.Single(match.Announced(MatchEventKind.LevelReached));
        });

        /// <summary>One point a second for whoever lives, never past the top.</summary>
        [Fact]
        public void A_little_health_comes_back() => BothWays(match =>
        {
            match.Place(0, 0, 0).Place(1, 0, 3_000).Place(2, 0, -3_000).Hit(2, 4, 3).Until(3);
            (match.Hero(0).Hp, match.Hero(1).Hp) = (500, 879);
            match.Until(30);
            Assert.Equal(500, match.Hero(0).Hp);
            match.Until(91);
            Assert.Equal((503, 880, 0), (match.Hero(0).Hp, match.Hero(1).Hp, match.Hero(2).Hp));
        });
    }
}
