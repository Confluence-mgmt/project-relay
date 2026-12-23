using Relay.Sim;
using static Relay.Sim.Tests.World.TestField;

namespace Relay.Sim.Tests.Match
{
    // All of it is in League's rules, with 2.5 times the gold. A bounty of G gold is 420 G units.
    public class BountyTests
    {
        private const int Three = 5_400, One = 420;

        [Fact]
        public void It_builds_from_kills_assists_and_farm()
        {
            // 1 for each 3 gold of a kill or an assist, 1 for each 5 below zero. 1 for each 20 from farm, 1 for each 7 below zero.
            Assert.Equal((40 * One, 40 * One, 24 * One), (BountyRules.GainFromTakedown(0, 120), BountyRules.GainFromTakedown(5, 120), BountyRules.GainFromTakedown(-1, 120)));
            Assert.Equal((One, One, One / 20), (BountyRules.GainFromFarm(0, 20), BountyRules.GainFromFarm(-1, 7), BountyRules.GainFromFarm(0, 1)));
            // The shutdown of another counts only for who is below zero.
            Assert.Equal((40 * One, 80 * One), (BountyRules.GainFromTakedown(0, 400, 280), BountyRules.GainFromTakedown(-1, 400, 280)));

            EconomyMatch.BothWays(match =>
            {
                // Without a fight it counts at once. Seat 1 is below zero, and by the rate from before the payment.
                int lost = match.Minion(Team.Red), own = match.Minion(Team.Blue, x: 60_000);
                match.Place(2, 0, 2_000).SetBounty(1, 0, -1);
                match.Hit(5, 1, match.Minion(Team.Red)).Hit(5, 2, match.Minion(Team.Red, UnitKind.RangedMinion)).Hit(5, own, lost).Until(6);
                Assert.Equal((50 * 21, 35 * 60 - 1, 25 * 21), (match.Bounty(0).Units, match.Bounty(1).Units, match.Bounty(2).Units));

                // A camp, alone and shared.
                match.Hit(301, 1, WestFang).Hit(302, 2, EastFang).Hit(302, 5, EastFang).Until(303);
                Assert.Equal((275 * 21, 35 * 60 - 1 + 112 * 21, 112 * 21), (match.Bounty(0).Units, match.Bounty(1).Units, match.Bounty(4).Units));

                // Not the pieces of a gate, not its fall, and not what everyone has each second.
                match.Place(0, 40_000, 26_000).Minion(Team.Blue, UnitKind.SiegeRam, 42_000, 26_000);
                match.Hit(310, 1, RedUpperGate).Until(400);
                Assert.Equal(Pay.Melee + Pay.Camp + 21 + 3 * Pay.Piece + Pay.Fall, match.Gold(0));
                Assert.Equal((275 * 21, 0), (match.Bounty(0).Units, match.Bounty(3).Units));
            });
        }

        [Fact]
        public void What_a_kill_pays()
        {
            // The first 250 pay nothing, then every whole gold does, up to 1,750 more.
            foreach (var (bounty, gold) in new[]
            {
                (0, 750), (250 * One, 750), (251 * One - 1, 750), (251 * One, 751), (875 * One, 1_375), (2_000 * One, 2_500), (2_001 * One, 2_500), (50_000 * One, 2_500),
                // Below zero less, and never less than 125.
                (-1, 749), (-One, 749), (-One - 1, 748), (-300 * One, 450), (-624 * One - 1, 125), (-625 * One, 125), (-626 * One, 125),
            })
                Assert.Equal(gold, BountyRules.KillGold(bounty, 100));

            // What is left of a shutdown when the team is not far enough ahead. That is rounded once, at the end.
            Assert.Equal(new[] { 750, 812, 1_000, 1_187, 1_375 }, new[] { 0, 10, 40, 70, 100 }.Select(percent => BountyRules.KillGold(875 * One, percent)));
            Assert.Equal((752, 2), (BountyRules.KillGold(253 * One + 210, 70), BountyRules.ShutdownGold(253 * One + 210, 70))); // 70% of 3.5 is 2.45
            Assert.Equal((450, 0), (BountyRules.KillGold(-300 * One, 0), BountyRules.ShutdownGold(-300 * One, 100))); // the discount stays

            // All helpers: half of it, at most 375.
            Assert.Equal(new[] { 62, 265, 374, 375, 375, 375 }, new[] { 125, 531, 749, 750, 751, 2_500 }.Select(BountyRules.AssistGold));
        }

        [Fact]
        public void What_a_death_leaves()
        {
            // A shutdown is gone, and the first 250 with it. Above 2,000 the rest stays, whatever was given for it.
            Assert.Equal((0, 0, 1, 500 * One), (BountyRules.AfterDeath(250 * One + 1, 1_100), BountyRules.AfterDeath(2_000 * One, 2_900), BountyRules.AfterDeath(2_000 * One + 1, 2_900), BountyRules.AfterDeath(2_500 * One, 750)));
            // Otherwise 1 less for each 3.5 gold that the others got.
            Assert.Equal((-10 * One, 5 * One, -40 * One), (BountyRules.AfterDeath(40 * One, 175), BountyRules.AfterDeath(40 * One, 122 + 1) + 60, BountyRules.AfterDeath(0, 140)));
            // Not below minus 625.
            Assert.Equal((-624 * One, -625 * One, -625 * One), (BountyRules.AfterDeath(-615 * One, 31) - 60, BountyRules.AfterDeath(-615 * One, 35), BountyRules.AfterDeath(-615 * One, 36)));
        }

        [Fact]
        public void The_shutdown_is_cut_unless_the_team_is_ahead()
        {
            // Off, 10, 40, 70 and 100% of it, from a lead of 2, 4, 6 and 8% of the gold of the others.
            foreach (var (gold, percent) in new[]
            {
                (0, 0), (9_000, 0), (10_000, 0), (10_199, 0), (10_200, 10), (10_399, 10), (10_400, 40), (10_599, 40), (10_600, 70), (10_799, 70), (10_800, 100), (50_000, 100),
            })
            {
                Assert.Equal(percent, BountyRules.ShutdownPercent(Three, gold, 10_000));
                Assert.Equal(percent, BountyRules.ShutdownPercent(27_000, gold, 10_000));
                Assert.Equal(100, BountyRules.ShutdownPercent(Three - 1, gold, 10_000)); // not before 3:00
            }
            Assert.Equal((0, 100), (BountyRules.ShutdownPercent(Three, 0, 0), BountyRules.ShutdownPercent(Three, 1, 0)));

            // In a match. Everyone has 867 from the clock, 17 times 51. The gold from before the tick counts: the camp and the coin of 3:00 would make it 7%.
            foreach (var (tick, lead, paid) in new[] { (Three - 1, 0, 1_375), (Three, 550, 1_000), (Three, 800, 1_375), (Three, 100, 750), (Three, -550, 750) })
                EconomyMatch.BothWays(match =>
                {
                    match.Until(tick).Give(7_399 + lead, 0, 0, 0, 0, 7_399).SetBounty(0, 875).SetBounty(4, -300);
                    Assert.Equal((10_000 + lead, 10_000), (match.Golds.Take(3).Sum(), match.Golds.Skip(3).Sum()));
                    match.Hit(tick, 2, WestFang).Hit(tick, 4, 1).Hit(tick, 3, 5).Until(tick + 1);
                    Assert.Equal(new[] { (tick, 2, WestFang, Pay.Camp), (tick, 3, 5, 450), (tick, 4, 1, paid) }, match.Paid);
                    Assert.Equal(0, match.Bounty(0).Units); // it is used up, also when it paid nothing
                });
        }

        [Fact]
        public void Kills_in_a_match() => EconomyMatch.BothWays(match =>
        {
            // On one tick two leaders kill each other, and one below zero falls to a hero who has a bounty himself. The 6 helped with the 1.
            match.SetBounty(0, 875).SetBounty(1, -440).SetBounty(3, 2_500).SetBounty(4, 560);
            match.Hit(95, 6, 1, 10).Hit(100, 4, 1).Hit(100, 1, 4).Hit(100, 5, 2).Until(101);
            Assert.Equal(new[] { (100, 1, 4, 2_500), (100, 4, 1, 1_375), (100, 5, 2, 310), (100, 6, 1, 375) }, match.Paid);
            Assert.Equal((0, -440 * One - 310 * 120, 500 * One, 560 * One), (match.Bounty(0).Units, match.Bounty(1).Units, match.Bounty(3).Units, match.Bounty(4).Units));

            // The 3 is below zero, so all of his 1,060 count, and only a fifth.
            match.SetBounty(2, -60).Hit(101, 3, 5).Until(102);
            Assert.Equal((101, 3, 5, 1_060), match.Paid.Last());
            Assert.Equal((-60 * One, 1_060 * 84), (match.Bounty(2).Units, match.Bounty(2).WaitingUnits));

            // 5 s later all is counted, for the dead too. Of the shutdowns nothing, because they were not below zero.
            match.Until(400);
            Assert.Equal(new[] { 750 * 140, -440 * One - 310 * 120, -60 * One + 1_060 * 84, 500 * One + 750 * 140, 310 * 140, 375 * 140 }, Enumerable.Range(0, 6).Select(s => match.Bounty(s).Units));
            Assert.All(Enumerable.Range(0, 6), s => Assert.Equal(0, match.Bounty(s).WaitingUnits));
        });

        [Fact]
        public void Two_helpers_share_the_half() => EconomyMatch.BothWays(match =>
        {
            // 747 for the kill, 373 for the two: the odd one goes to the lowest seat. 1,120 are 320 less for the dead.
            match.SetBounty(0, -3).Hit(10, 6, 1, 10).Hit(10, 5, 1, 10).Hit(20, 4, 1).Until(21);
            Assert.Equal(new[] { (20, 4, 1, 747), (20, 5, 1, 187), (20, 6, 1, 186) }, match.Paid);
            Assert.Equal(-323 * One, match.Bounty(0).Units);
        });

        [Fact]
        public void Gains_wait_until_the_fight_is_over() => EconomyMatch.BothWays(match =>
        {
            // He hurts a hero on tick 10 and hits a minion last on 11. 150 ticks after the fight it counts. For the one who was hurt it is the same.
            int hit = match.Minion(Team.Red), other = match.Minion(Team.Blue), third = match.Minion(Team.Red);
            match.Hit(10, 1, 4, 10).Hit(11, 1, hit).Hit(11, 4, other).Hit(11, 2, third).Until(160);
            Assert.Equal((0, 1_050, 0, 1_050), (match.Bounty(0).Units, match.Bounty(0).WaitingUnits, match.Bounty(3).Units, match.Bounty(3).WaitingUnits));
            Assert.Equal((1_050, 0), (match.Bounty(1).Units, match.Bounty(1).WaitingUnits)); // he was in no fight
            match.Until(161);
            Assert.Equal((1_050, 0, 1_050, 0), (match.Bounty(0).Units, match.Bounty(0).WaitingUnits, match.Bounty(3).Units, match.Bounty(3).WaitingUnits));

            // A minion that hurts him is no fight. An enemy who only hurts his shield is one, and starts the 5 s again.
            int minion = match.Minion(Team.Red);
            match.Hit(200, 4, 1, 10).Hit(201, 1, match.Minion(Team.Red)).Hit(300, minion, 1, 10).Until(351);
            Assert.Equal(2_100, match.Bounty(0).Units);
            HeroEffects.GiveShield(match.World, new TickData(), match.Hero(0), 1, 1, 100, 600);
            match.Hit(400, 4, 1, 10).Hit(401, 1, match.Minion(Team.Red)).Hit(500, 4, 1, 10).Until(650);
            Assert.Equal((2_100, 1_050), (match.Bounty(0).Units, match.Bounty(0).WaitingUnits));
            match.Until(651);
            Assert.Equal((3_150, 0), (match.Bounty(0).Units, match.Bounty(0).WaitingUnits));

            // So is one who only slows or stuns him, for both of them.
            match.Control(700, 4, 1).Hit(701, 1, match.Minion(Team.Red)).Hit(701, 4, match.Minion(Team.Blue)).Until(850);
            Assert.Equal((1_050, 1_050), (match.Bounty(0).WaitingUnits, match.Bounty(3).WaitingUnits));
            match.Until(851);
            Assert.Equal((0, 0), (match.Bounty(0).WaitingUnits, match.Bounty(3).WaitingUnits));
        });

        [Fact]
        public void A_death_first_uses_the_old_bounty() => EconomyMatch.BothWays(match =>
        {
            // With the 250 from his kill he would be a shutdown of 249. They still wait when he dies, and come after it.
            match.SetBounty(0, 249).Hit(100, 1, 4).Hit(200, 5, 1).Until(201);
            Assert.Equal((200, 5, 1, 750), match.Paid.Last());
            Assert.Equal((249 * One - 750 * 120, 250 * One), (match.Bounty(0).Units, match.Bounty(0).WaitingUnits));
            match.Until(351);
            Assert.Equal((499 * One - 750 * 120, 0), (match.Bounty(0).Units, match.Bounty(0).WaitingUnits));
        });

        [Fact]
        public void A_death_without_an_enemy_hero_changes_nothing() => EconomyMatch.BothWays(match =>
        {
            // No enemy hero ever touched one of them, and the other was hurt 8 s ago.
            int minion = match.Minion(Team.Red);
            match.SetBounty(0, 875).SetBounty(1, -190);
            match.Hit(10, 4, 2, 10).Hit(250, minion, 1).Hit(250, minion, 2).Until(251);
            Assert.Equal(2, match.Last.Deaths.Count);
            Assert.Empty(match.Paid);
            Assert.Equal((875 * One, -190 * One), (match.Bounty(0).Units, match.Bounty(1).Units));

            // A tower kills one who was hurt in time: that is a kill.
            match.Until(600).Hit(600, 4, 1, 10).Hit(610, RedUpperGate, 1).Until(611);
            Assert.Equal(new[] { (610, 4, 1, 1_375) }, match.Paid);
        });

        [Fact]
        public void What_everybody_sees()
        {
            // To the nearest 125 of what is above 250, and nothing below 62.5.
            Assert.Equal(new[] { 0, 0, 0, 125, 125, 250, 1_750, 1_750, 0 },
                new[] { 0, 250 * One, 312 * One + 209, 312 * One + 210, 437 * One + 209, 437 * One + 210, 2_000 * One, 5_000 * One, -500 * One }.Select(b => BountyRules.ShownGold(b, 100)));
            Assert.Equal(new[] { 0, 125, 250, 500, 625 }, new[] { 0, 10, 40, 70, 100 }.Select(percent => BountyRules.ShownGold(875 * One, percent))); // 0, 62.5, 250, 437.5

            EconomyMatch.BothWays(match =>
            {
                // At each full half minute, and not when a camp is killed.
                match.Until(10).SetBounty(0, 875).Until(900);
                Assert.Equal(0, match.Bounty(0).ShownGold);
                match.Until(901);
                Assert.Equal(625, match.Bounty(0).ShownGold);
                match.SetBounty(0, 1_500, -225 * 21).Hit(950, 1, WestFang).Until(960);
                Assert.Equal((1_500 * One, 625), (match.Bounty(0).Units, match.Bounty(0).ShownGold));

                // Whenever a hero dies all are new. The kill pays the true number, not the one that is shown.
                match.SetBounty(3, 560).Hit(960, 2, 6).Until(961);
                Assert.Equal((1_250, 250), (match.Bounty(0).ShownGold, match.Bounty(3).ShownGold));
                match.SetBounty(0, 1_875).Hit(970, 4, 1).Until(971);
                Assert.Equal((970, 4, 1, 2_375), match.Paid.Last());
                Assert.Equal((0, 250), (match.Bounty(0).ShownGold, match.Bounty(3).ShownGold));

                // From 3:00 on it is what is left, so even teams show none.
                match.Until(Three - 1).SetBounty(0, 875).Hit(Three - 1, 2, 5).Until(Three);
                Assert.Equal(625, match.Bounty(0).ShownGold);
                match.Until(Three + 1);
                int ahead = match.Golds.Take(3).Sum() * 100 / match.Golds.Skip(3).Sum() - 100;
                Assert.InRange(ahead, -99, 1);
                Assert.Equal(0, match.Bounty(0).ShownGold);
                match.Give(20_000).Until(6_301);
                Assert.Equal(625, match.Bounty(0).ShownGold);
            });
        }

        [Fact]
        public void No_side_has_an_edge()
        {
            // Every hero against every enemy, with every other one as a helper: always the same, whatever the seats and the colour.
            foreach (var (bounty, enemyBounty, kill, helps) in new[] { (875, 375, 1_375, 375), (-300, -120, 450, 225), (2_500, 0, 2_500, 375) })
                for (int victim = 0; victim < 6; victim++)
                    for (int k = 0; k < 3; k++)
                        for (int h = 1; h < 3; h++)
                        {
                            int first = victim < 3 ? 3 : 0, killer = first + k, helper = first + (k + h) % 3;
                            EconomyMatch.BothWays(match =>
                            {
                                match.SetBounty(victim, bounty).SetBounty(killer, enemyBounty).Hit(5, helper + 1, victim + 1, 10).Hit(10, killer + 1, victim + 1).Until(200);
                                Assert.Equal((kill, helps, 0), (match.Gold(killer), match.Gold(helper), match.Gold(victim)));
                                Assert.Equal(bounty == 2_500 ? 500 * One : bounty == 875 ? 0 : -300 * One - 675 * 120, match.Bounty(victim).Units);
                                Assert.Equal(enemyBounty * One + (enemyBounty < 0 ? kill * 84 : 750 * 140), match.Bounty(killer).Units);
                                Assert.Equal(helps * 140, match.Bounty(helper).Units);
                            });
                        }

            // Wild fights across 3:00 with several deaths on a tick, both ways round.
            var random = new Random(76);
            int several = 0, shutdowns = 0, cheap = 0, shown = 0;
            for (int round = 0; round < 12; round++)
            {
                EconomyMatch one = new EconomyMatch(), two = new EconomyMatch(isSwapped: true);
                foreach (var match in new[] { one, two }) match.Until(round % 2 == 0 ? 0 : 4_800);
                int[] bounties = Enumerable.Range(0, 6).Select(_ => random.Next(-560, 3_100)).ToArray(), gold = Enumerable.Range(0, 6).Select(_ => random.Next(12_000, 13_500)).ToArray();
                for (int seat = 0; seat < 6; seat++)
                    foreach (var match in new[] { one, two }) match.SetBounty(seat, bounties[seat]);
                foreach (var match in new[] { one, two }) match.Give(gold);
                for (int step = 0; step < 1_200; step++)
                {
                    int tick = one.World.Tick;
                    for (int hits = random.Next(8) == 0 ? random.Next(1, 6) : 0; hits > 0; hits--)
                    {
                        int source = random.Next(6), target = (source < 3 ? 3 : 0) + random.Next(3), damage = random.Next(50, 1_500);
                        bool isFarm = random.Next(4) == 0;
                        foreach (var match in new[] { one, two })
                            match.Hit(tick, source + 1, isFarm ? match.Minion(source < 3 ? Team.Red : Team.Blue, UnitKind.SiegeRam) : target + 1, damage);
                    }
                    one.Step();
                    two.Step();
                    Assert.Equal(one.Golds, two.Golds);
                    for (int seat = 0; seat < 6; seat++) Assert.Equal(one.Bounty(seat), two.Bounty(seat));
                    if (one.Last.Deaths.Count(d => d.Kind == UnitKind.Hero) > 1) several++;
                    shutdowns += one.Last.Announcements.Count(a => a.Kind == MatchEventKind.GoldEarned && a.Amount > 750);
                    cheap += one.Last.Announcements.Count(a => a.Kind == MatchEventKind.GoldEarned && EntityIds.IsHero(a.OtherId) && a.Amount > 375 && a.Amount < 750);
                    shown += Enumerable.Range(0, 6).Any(seat => one.Bounty(seat).ShownGold > 0) ? 1 : 0;
                }
            }
            Assert.True(several > 5 && shutdowns > 10 && cheap > 10 && shown > 500, $"Too little happened: {several} ticks with several deaths, {shutdowns} shutdowns, {cheap} cheap kills, {shown} ticks with a number.");
        }
    }
}
