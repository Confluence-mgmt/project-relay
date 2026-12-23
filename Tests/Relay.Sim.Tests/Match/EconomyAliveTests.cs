using Relay.Sim;
using Relay.Sim.Tests.World;
using static Relay.Sim.Tests.World.TestField;

namespace Relay.Sim.Tests.Match
{
    public class EconomyAliveTests
    {
        // Seats 0 to 2 are the heroes 1 to 3 of one team, 3 to 5 are 4 to 6 of the other. Which color that is changes: see EconomyMatch.

        [Fact]
        public void Everything_pays_once() => EconomyMatch.BothWays(match =>
        {
            int melee = match.Minion(Team.Red), ranged = match.Minion(Team.Red, UnitKind.RangedMinion), ram = match.Minion(Team.Red, UnitKind.SiegeRam);
            int lost = match.Minion(Team.Red), own = match.Minion(Team.Blue);

            // The last hit has it all, whoever else was there.
            match.Hit(10, 2, melee, 300).Hit(20, 1, melee).Hit(30, 1, ranged).Hit(40, 3, ram).Hit(50, own, lost).Until(100);
            Assert.Equal(new[] { 36, 0, 32, 0, 0, 0 }, match.Golds);

            // From 00:10 on everyone gets one a second. A camp pays whoever kills it, on either side of the map.
            match.Hit(301, 1, EastFang).Hit(302, 4, EastShell).Until(331);
            Assert.Equal(new[] { 36 + 80 + 2, 2, 34, 82, 2, 2 }, match.Golds);

            // A hero: 120, and 60 for the others who hurt or held him. A shield is hurt too. Whoever comes too late gets nothing.
            HeroEffects.GiveShield(match.World, new TickData(), match.Hero(3), 1, 4, 50, 200);
            match.Hit(340, 2, 4, 30).Hit(350, 3, 4, 10, new HitStatus(StatusKind.Slow, 2_500, 30)).Hit(355, 1, 4).Hit(355, 2, 4).Until(356);
            Assert.Equal(new[] { 118 + 120, 2 + 30, 34 + 30, 82, 2, 2 }, match.Golds);

            // A core is worth nothing. Of a gate everyone has 60, and more is for those who are near. Nobody is.
            match.Minion(Team.Blue, UnitKind.MeleeMinion, 46_000, 26_000);
            match.Minion(Team.Blue, UnitKind.MeleeMinion, 62_000, 0);
            match.Hit(357, 1, RedUpperGate).Hit(358, 1, RedCore).Until(359);
            Assert.Equal((0, 0), (match.HpOf(RedUpperGate), match.HpOf(RedCore)));
            Assert.Equal(new[] { 238 + 60, 32 + 60, 64 + 60, 82, 2, 2 }, match.Golds);

            // What was announced is what was paid.
            match.Until(600);
            Assert.Equal(new[] { (20, 1, melee, 16), (30, 1, ranged, 20), (40, 3, ram, 32), (301, 1, EastFang, 80), (302, 4, EastShell, 80), (355, 1, 4, 120), (355, 2, 4, 30), (355, 3, 4, 30),
                (357, 1, RedUpperGate, 60), (357, 2, RedUpperGate, 60), (357, 3, RedUpperGate, 60) },
                match.Paid);
            for (int seat = 0; seat < 6; seat++)
                Assert.Equal(match.Gold(seat), match.Announced(MatchEventKind.GoldEarned).Where(e => e.Unit == seat + 1).Sum(e => e.Amount));
        });

        [Fact]
        public void Gates_pay_in_pieces() => EconomyMatch.BothWays(match =>
        {
            // One stands exactly 12 m from the middle, one 1 mm further, one is far away. An enemy is there too.
            match.Place(0, 34_000, 26_000).Place(1, 46_000, 13_999).Place(2, 0, 0).Place(3, 46_000, 29_000);
            int wave = match.Minion(Team.Blue, UnitKind.SiegeRam, 40_000, 26_000), other = match.Minion(Team.Blue, UnitKind.SiegeRam, 40_000, -26_000);
            match.Minion(Team.Red, UnitKind.SiegeRam, -40_000, 26_000);
            match.Hit(10, 1, RedUpperGate, 599).Until(11);
            Assert.Equal((1_801, 0), (match.HpOf(RedUpperGate), match.Paid.Length));

            // At 1,800 the first piece. Two hits on one tick are no two pieces, and further down there is nothing until the next mark.
            match.Hit(11, 1, RedUpperGate, 1).Hit(11, 2, RedUpperGate, 1).Hit(12, 1, RedUpperGate, 100).Until(13);
            Assert.Equal(new[] { (11, 1, RedUpperGate, 60) }, match.Paid);

            // Who stands there shares, whoever broke it. Who dies on that very tick has none.
            match.Place(1, 46_000, 14_000).Place(2, 40_000, 20_000).Hit(20, wave, RedUpperGate, 999).Hit(20, 5, 3).Until(21);
            Assert.Equal(new[] { (20, 1, RedUpperGate, 30), (20, 2, RedUpperGate, 30) }, match.Paid.Where(p => p.Other == RedUpperGate).Skip(1));

            // The third piece, and nothing for the last quarter. When it falls everyone has 60, also the one who is dead, and only once.
            match.Hit(30, 1, RedUpperGate, 600).Hit(40, 1, RedUpperGate, 99).Until(41);
            Assert.Equal((1, 0), (match.HpOf(RedUpperGate), match.Hero(2).Hp));
            match.Hit(41, wave, RedUpperGate).Hit(41, 1, RedUpperGate).Hit(42, 1, RedUpperGate).Until(43);
            Assert.Equal(new[] { (30, 1, 30), (30, 2, 30), (41, 1, 60), (41, 2, 60), (41, 3, 60) },
                match.Paid.Where(p => p.Tick >= 30).Select(p => (p.Tick, p.Unit, p.Amount)));

            // One hit through all marks pays them all, and the fall. With two of the marks and three heroes it is the same.
            match.Place(0, 0, 0).Place(1, 46_000, -20_000).Hit(50, other, RedLowerGate).Until(51);
            Assert.Equal(new[] { (1, 60), (2, 60), (2, 60), (2, 60), (2, 60), (3, 60) }, match.Paid.Where(p => p.Tick == 50).Select(p => (p.Unit, p.Amount)));
            match.Place(3, -46_000, 20_000).Place(4, -46_000, 32_000).Place(5, -40_000, 26_000).Hit(60, 4, BlueUpperGate, 1_200).Until(61);
            Assert.Equal(new[] { (4, 20), (4, 20), (5, 20), (5, 20), (6, 20), (6, 20) }, match.Paid.Where(p => p.Tick == 60).Select(p => (p.Unit, p.Amount)));

            // Nobody there, nobody paid. And a core has no pieces.
            foreach (int seat in new[] { 3, 4, 5 }) match.Place(seat, 0, 5_000 * (seat - 2));
            match.Place(1, 60_000, 5_000).Minion(Team.Blue, x: 60_000);
            match.Hit(70, 4, BlueUpperGate, 700).Hit(70, 2, RedCore, 4_000).Until(71);
            Assert.Equal((500, 500), (match.HpOf(BlueUpperGate), match.HpOf(RedCore)));
            Assert.DoesNotContain(match.Paid, p => p.Tick == 70);
        });

        [Fact]
        public void A_missed_last_hit_pays_half() => EconomyMatch.BothWays(match =>
        {
            int own = match.Minion(Team.Blue, x: 60_000);
            // Exactly 10 m is near enough, 1 mm more is not. His own heroes have nothing from it.
            match.Place(0, 0, 10_001).Place(1, 10_000, 0).Place(2, -50_000, 0).Place(3, 1_500, 0).Until(10);
            match.Hit(10, own, match.Minion(Team.Red)).Until(11);
            Assert.Equal(new[] { 0, 8, 0, 0, 0, 0 }, match.Golds);
            match.Place(1, 10_001, 0).Hit(11, own, match.Minion(Team.Red)).Until(12);
            Assert.Equal(new[] { 0, 8, 0, 0, 0, 0 }, match.Golds);

            // The nearest one, whatever killed it. Equally near: the lowest seat.
            match.Until(20);
            match.Place(0, 5_000, 0).Place(2, 0, 4_999).Hit(20, BlueUpperGate, match.Minion(Team.Red, UnitKind.RangedMinion)).Until(21);
            Assert.Equal(new[] { 0, 8, 10, 0, 0, 0 }, match.Golds);
            match.Place(2, 0, -5_000).Hit(21, WestFang, match.Minion(Team.Red, UnitKind.RangedMinion)).Until(22);
            Assert.Equal(new[] { 10, 8, 10, 0, 0, 0 }, match.Golds);

            // Who dies on the same tick is not there any more. The next one is.
            int ram = match.Until(30).Minion(Team.Red, UnitKind.SiegeRam);
            match.Place(0, 2_000, 2_000).Hit(30, own, ram).Hit(30, 5, 1).Until(31);
            Assert.Equal((30, 3, ram, 16), Assert.Single(match.Paid, p => p.Other == ram));

            // Once for each. And whoever hits it last has all of it, from anywhere, with nothing for the others.
            match.Until(40);
            int twice = match.Minion(Team.Red), hit = match.Minion(Team.Red), second = match.Minion(Team.Red);
            match.Hit(40, own, twice).Hit(40, BlueCore, twice).Hit(41, own, twice).Hit(41, 2, hit).Hit(41, own, second).Until(50);
            Assert.Equal(new[] { (40, 3, twice, 8), (41, 2, hit, 16), (41, 3, second, 8) }, match.Paid.Where(p => p.Tick >= 40));
        });

        [Fact]
        public void A_death_that_nobody_sees_pays_nothing()
        {
            // The brush at x = -15000 is from y = 17500 to 20500. Whoever stands outside sees into it from 2 m.
            foreach (bool isSwapped in new[] { false, true })
            {
                var match = new EconomyMatch(isSwapped, onMap: true);
                int own = match.Minion(Team.Blue, x: 60_000);
                match.Place(0, -15_000, 23_500).Place(1, -15_000, 25_500).Kill(0, own, Team.Red, -15_000, 19_000, out _).Until(1);
                Assert.Empty(match.Paid);

                // The same distance on the road is in sight.
                match.Kill(1, own, Team.Red, -10_500, 23_500, out int seen).Until(2);
                Assert.Equal(new[] { (1, 1, seen, 8) }, match.Paid);

                // A minion of theirs in the brush sees it for the whole team. The hero is paid, although he does not see it himself.
                match.Minion(Team.Blue, x: -16_500, y: 19_000);
                match.Until(3).Kill(3, own, Team.Red, -15_000, 19_000, out int shared).Until(4);
                Assert.Equal((3, 1, shared, 8), match.Paid.Last());

                // Whoever hits it last is paid, whatever anybody sees.
                match.Until(5).Kill(5, 3, Team.Red, -15_000, 19_000, out int hit).Until(6);
                Assert.Equal((5, 3, hit, 16), match.Paid.Last());
            }
        }

        [Fact]
        public void A_real_attack_is_paid() => EconomyMatch.BothWays(match =>
        {
            int minion = match.Place(0, 0, 0).Minion(Team.Red, x: 1_000);
            match.Send(0, Verb.AttackTarget, minion).Until(200);
            Assert.Equal(new[] { 16, 0, 0, 0, 0, 0 }, match.Golds);
        });

        [Fact]
        public void The_environment_kills() => EconomyMatch.BothWays(match =>
        {
            int minion = match.Minion(Team.Red);

            // Whoever hurt him last within 8 s has the takedown, although a minion, a camp or a tower killed him.
            match.Hit(10, 4, 1, 10).Hit(20, 5, 1, 10).Hit(259, minion, 1);
            match.Hit(30, 6, 2, 10).Hit(270, WestFang, 2); // one tick too late: 240 ticks are over
            match.Hit(40, 4, 3, 10).Hit(279, RedUpperGate, 3).Until(290);
            Assert.Equal(new[] { (259, 5, 1, 120), (279, 4, 3, 120) }, match.Paid); // the 4 no longer helped with the 1: that was 249 ticks ago

            // Two on one tick: the later one in the order of the hits. The other one helped.
            // He gave 120 with his first death, so he is worth 120 / 3.5 = 34.3 less: 85. The helper has half of that.
            match.Until(601);
            int[] before = match.Golds;
            Assert.Equal(new[] { 11, 11, 11, 120 + 11, 120 + 11, 11 }, before);
            match.Hit(610, 5, 1, 10).Hit(610, 6, 1, 10).Hit(611, minion, 1).Until(612);
            Assert.Equal(new[] { before[3], before[4] + 42, before[5] + 85 }, match.Golds.Skip(3));

            // Only one of his own has touched this one lately. That is no enemy, so nobody is paid.
            match.Hit(612, 3, 2, 10).Hit(613, minion, 2).Until(614);
            Assert.Equal(before.Take(3), match.Golds.Take(3));
            Assert.Equal(new[] { before[3], before[4] + 42, before[5] + 85 }, match.Golds.Skip(3));

            // One hit that hurts and slows is still damage, although the slow is noted after it.
            // It is the second time for this one too.
            match.Hit(620, 4, 3, 10, new HitStatus(StatusKind.Slow, 2_500, 30)).Hit(640, minion, 3).Until(641);
            Assert.Equal((640, 4, 3, 85), match.Paid.Last());
        });

        [Fact]
        public void An_old_fight_does_not_count_for_the_next_death() => EconomyMatch.BothWays(match =>
        {
            // Back and dead again before the 8 s are over. No wait is that short any more, so this one is cut by hand.
            int minion = match.Minion(Team.Red);
            match.Hit(10, 4, 1, 10).Hit(11, 5, 1).Hit(230, minion, 1).Until(150).ReturnEarly(0, 161).Until(162);
            Assert.Equal(1_200, match.Hero(0).Hp);
            match.Until(240);
            Assert.Equal(0, match.Hero(0).Hp);
            Assert.Equal(new[] { (11, 4, 1, 60), (11, 5, 1, 120) }, match.Paid);
        });

        [Fact]
        public void A_block_is_no_contact() => EconomyMatch.BothWays(match =>
        {
            int minion = match.Minion(Team.Red);
            match.Until(100).Hit(102, 4, 1, 10).Hit(120, minion, 1).Send(0, Verb.CastW, x: 1_000).Until(130);
            Assert.Contains(match.Ticks.SelectMany(t => t.Events), e => e.Kind == SimEventKind.Blocked);
            Assert.Empty(match.Paid);
        });

        [Fact]
        public void Ranks_count() => EconomyMatch.BothWays(match =>
        {
            // Five camps on one tick are 400 gold. The attack that lands on it is still one of rank 0.
            match.Place(0, 0, 0).Place(3, 1_000, 0);
            match.Until(301).Send(0, Verb.AttackTarget, 4);
            for (int camp = 0; camp < 5; camp++) match.Hit(307, 1, WestFang + camp);
            for (int camp = 0; camp < 5; camp++) match.Minion(Team.Blue, UnitKind.SiegeRam);
            match.Hero(0).Hp = 500;
            match.Until(307);
            Assert.Equal((0, 500, 1_200), (match.Hero(0).Rank, match.Hero(0).Hp, match.Hero(3).Hp));
            match.Until(308);
            Assert.Equal((1, 540, 1_240, 1_100), (match.Hero(0).Rank, match.Hero(0).Hp, match.Hero(0).MaxHp, match.Hero(3).Hp));
            match.Until(338);
            Assert.Equal(1_100 - 103, match.Hero(3).Hp);

            // A dead one rises too, stays dead, and comes back with all of it. After six it only earns.
            for (int i = 0; i < 88; i++) match.Hit(341, 1, match.Minion(Team.Red, UnitKind.SiegeRam));
            match.Hit(340, 4, 1).Until(342);
            Assert.Equal((6, 0, 1_440), (match.Hero(0).Rank, match.Hero(0).Hp, match.Hero(0).MaxHp));
            Assert.Equal(400 + 88 * 32 + 2, match.Gold(0));
            match.Until(match.ReturnTick(0) + 1);
            Assert.Equal((6, 1_440), (match.Hero(0).Rank, match.Hero(0).Hp));
            Assert.Equal(new[] { (307, 1, 0, 1), (341, 1, 0, 6) }, match.Announced(MatchEventKind.RankReached));
        });

        [Fact]
        public void Death_and_return() => EconomyMatch.BothWays(match =>
        {
            var hero = match.Place(0, 0, 0).Hero(0);
            match.Until(2_600).Send(0, Verb.CastR, x: 1_000).Until(2_699).Send(0, Verb.CastE, x: 1_000).Hit(2_699, 4, 1, 10, new HitStatus(StatusKind.Slow, 2_500, 900)).Step();
            hero.DamageBuff = new DamageBuff(1_000, 5_000);
            hero.SpeedBuff = new SpeedBuff(2_500, 5_000);
            hero.NextBasic = new NextBasicBuff(1_000, 5_000);
            HeroEffects.GiveShield(match.World, new TickData(), hero, 1, 1, 100, 900);
            int dragonBack = hero.Abilities[(int)AbilitySlot.R].NextChargeTick, dashBack = hero.Abilities[(int)AbilitySlot.E].NextChargeTick;
            Assert.True(dragonBack > 3_100 && dashBack > 2_800 && dashBack < 3_000);

            // 1:30, so two seconds more than at the start. It lies there until then and obeys nobody.
            match.Hit(2_700, 4, 1).Until(2_701);
            Assert.Equal((0, 3_000), (hero.Hp, match.ReturnTick(0)));
            Assert.Equal(new[] { (2_700, 1, 0, 3_000) }, match.Announced(MatchEventKind.HeroFell));
            Vec2 fell = match.PlaceOf(0);
            match.Send(0, Verb.Move, x: 5_000).Until(3_000);
            Assert.Equal((0, fell), (hero.Hp, match.PlaceOf(0)));

            // On its tick it is back at its own place, full, with nothing left on it but what it earned, and walks at once.
            match.Send(0, Verb.Move, x: 0, y: 2_000).Step();
            Assert.Equal((1_200, 0, new Vec2(-68_000 + 183, 2_000)), (hero.Hp, match.ReturnTick(0), match.PlaceOf(0)));
            Assert.Equal((0, 0, null, null, null), (hero.Shields.Length, hero.Statuses.Length, hero.DamageBuff, hero.SpeedBuff, hero.NextBasic));
            // The clocks of the abilities went on as if nothing had happened: the dash is back, the dragon is not.
            Assert.Equal((2, 0), (hero.Abilities[(int)AbilitySlot.E].Charges, hero.Abilities[(int)AbilitySlot.E].NextChargeTick));
            Assert.Equal((0, dragonBack), (hero.Abilities[(int)AbilitySlot.R].Charges, hero.Abilities[(int)AbilitySlot.R].NextChargeTick));
            Assert.Contains((3_000, 1, 0, 0), match.Announced(MatchEventKind.Spawned));

            // It is one death and one return.
            match.Until(3_300);
            Assert.Single(match.Announced(MatchEventKind.HeroFell));
            Assert.Single(match.Announced(MatchEventKind.Spawned), e => e.Unit == 1);

            // It looks to the middle again, wherever it looked before.
            hero.Facing = Direction.From(new Vec2(0, 1));
            match.Hit(3_300, 4, 1).Until(3_301).Until(match.ReturnTick(0) + 1);
            Assert.Equal((1_200, Direction.From(new Vec2(match.IsSwapped ? -1 : 1, 0))), (hero.Hp, hero.Facing));
        });

        [Fact]
        public void The_other_team_is_paid_while_dead() => EconomyMatch.BothWays(match =>
        {
            // Both kill each other. Both are paid, and the dead still get their coin each second.
            match.Hit(299, 1, 4).Hit(299, 4, 1).Until(331);
            Assert.Equal(new[] { 122, 2, 2, 122, 2, 2 }, match.Golds);
            Assert.Equal((0, 0), (match.Hero(0).Hp, match.Hero(3).Hp));
        });

        [Fact]
        public void Nothing_is_hit_on_the_way_back() => EconomyMatch.BothWays(match =>
        {
            // He fell 1.9 m from his place, so the distance alone does not give a teleport away. On the tick of his return a shot flies
            // through between the two.
            match.Place(0, -68_000, 3_900).Place(1, 0, 0).Place(2, 0, 5_000).Hit(1, 4, 1).Until(241);
            Assert.Equal((0, 241), (match.Hero(0).Hp, match.ReturnTick(0)));
            var shot = new ShotDef(0, 100, 100, 15_000, 18_000, false, 0);
            int side = match.IsSwapped ? 1 : -1;
            match.World.FireShot(match.Hero(3).EntityId, 900, match.Hero(0).Team, shot, new Vec2(side * 68_300, 3_050), Direction.From(new Vec2(-side, 0)));
            match.Step();
            Assert.Equal((1_200, new Vec2(-68_000, 2_000)), (match.Hero(0).Hp, match.PlaceOf(0)));
            Assert.Single(match.World.Projectiles);
            Assert.DoesNotContain(match.Last.Hits, h => h.CastId == 900);
        });

        [Fact]
        public void Safe_until_it_attacks_or_leaves()
        {
            // Back on tick 241, safe through 300. Hit by 100 every tick. The number is the first tick on which it hurts.
            Assert.Equal(301, FirstHurt(_ => { }));
            Assert.Equal(301, FirstHurt(m => m.Send(0, Verb.CastW, x: 1_000)));
            Assert.Equal(301, FirstHurt(m => m.Send(0, Verb.CastE, y: 1_000), new Vec2(-68_000, -1_000))); // a dash inside the fountain
            Assert.Equal(251, FirstHurt(m => m.Send(0, Verb.CastQ, x: 1_000)));
            Assert.Equal(251, FirstHurt(m => m.Send(0, Verb.CastR, x: 1_000)));
            Assert.Equal(251, FirstHurt(m => m.Send(0, Verb.AttackTarget, 4), enemy: new Vec2(-67_000, 2_000)));

            // The disc has 4 m. 3 m outside it he is no longer safe, whoever brought him there.
            Assert.Equal(251, FirstHurt(_ => { }, new Vec2(-68_000, 7_000)));
            Assert.Equal(301, FirstHurt(_ => { }, new Vec2(-68_000, 6_999)));
            // From x -68 at 183 mm a tick: past 6,708 mm, where that line is at this height, on the 37th step.
            Assert.Equal(250 + 37, FirstHurt(m => m.Send(0, Verb.Move, x: 0, y: 2_000)));

            // An enemy who walks into him from behind shoves him over the edge. That alone costs him nothing.
            Vec2 edge = new Vec2(-68_000, 3_900), behind = new Vec2(-68_000, 2_950);
            Assert.Equal(301, FirstHurt(m => m.Send(3, Verb.Move, x: -68_000, y: 4_500), edge, behind, isOutside: true));

            // Side by side with a friend, a short new order each tick: 3,900 and 17 times 183 is past 7,000, and no further.
            Assert.Equal(250 + 17, FirstHurt(m => m.Place(1, -67_000, 3_900), edge, isOutside: true, eachTick: m =>
            {
                for (int seat = 0; seat < 2; seat++) m.Send(seat, Verb.Move, x: m.PlaceOf(seat).X, y: m.PlaceOf(seat).Y + 183);
            }));

            static int FirstHurt(Action<EconomyMatch> onTick250, Vec2? place = null, Vec2? enemy = null, bool isOutside = false,
                Action<EconomyMatch>? eachTick = null)
            {
                var firsts = new List<int>();
                EconomyMatch.BothWays(match =>
                {
                    match.Place(1, 0, 0).Place(2, 0, 5_000).Hit(1, 4, 1).Until(242);
                    for (int tick = 242; tick < 330; tick++) match.Hit(tick, 5, 1, 100);
                    match.Until(250);
                    if (place is Vec2 there) match.Place(0, there.X, there.Y);
                    if (enemy is Vec2 next) match.Place(3, next.X, next.Y);
                    onTick250(match);
                    while (match.Hero(0).Hp == match.Hero(0).MaxHp && match.World.Tick < 330)
                    {
                        eachTick?.Invoke(match);
                        match.Step();
                    }
                    firsts.Add(match.World.Tick - 1);
                    if (isOutside) Assert.False(Ranges.InRange(new Vec2(-68_000, 0), match.PlaceOf(0), FountainRules.RadiusMm), $"He is still inside at {match.PlaceOf(0)}.");
                });
                Assert.Equal(firsts[0], firsts[1]);
                return firsts[0];
            }
        }

        [Fact]
        public void Fountains_heal_and_hurt() => EconomyMatch.BothWays(match =>
        {
            // One is at home, one is 1 mm outside, and an enemy stands in there with a minion.
            match.Hero(0).Hp = match.Hero(1).Hp = 500;
            match.Place(0, -68_000, 4_000).Place(1, -68_000, -4_001).Place(2, 0, 0).Place(3, -66_000, 0);
            int raider = match.Minion(Team.Red, UnitKind.MeleeMinion, -70_000, 0), own = match.Minion(Team.Blue, UnitKind.MeleeMinion, -69_000, 1_000);
            match.Step();
            Assert.Equal((620, 500, 950), (match.Hero(0).Hp, match.Hero(1).Hp, match.Hero(3).Hp));
            Assert.Equal((110, 360), (match.HpOf(raider), match.HpOf(own)));
            Assert.Equal(new[] { (0, 1, BlueCore, 120) }, match.Announced(MatchEventKind.Healed));

            // Twice a second, and never past the top. The core of that team did it, and no guard helps.
            match.Until(15).Send(3, Verb.CastW, x: -70_000).Step();
            Assert.Equal((740, 700), (match.Hero(0).Hp, match.Hero(3).Hp));
            Assert.Equal(0, match.HpOf(raider));
            Assert.Equal(match.World.Structures[match.IsSwapped ? 3 : 0].Id, Assert.Single(match.Last.Deaths).KillerId);
            match.Until(61);
            Assert.Equal((1_100, 0), (match.Hero(0).Hp, match.Hero(3).Hp)); // 250 for the fifth time
            match.Until(76);
            Assert.Equal(1_200, match.Hero(0).Hp);
            Assert.Equal(new[] { 8, 0, 0, 0, 0, 0 }, match.Golds); // half a minion for the nearer one, and nobody hurt the hero but the fountain
            Assert.Equal(60 + 240, match.ReturnTick(3));

            // Whoever healed is hit after it, on the same tick.
            match.Until(89);
            match.Hero(0).Hp = 1;
            match.Hit(90, 4, 1, 100).Until(91);
            Assert.Equal(21, match.Hero(0).Hp);
        });

        [Fact]
        public void The_clock_at_fifteen_minutes() => EconomyMatch.BothWays(match =>
        {
            // The wave stands at the gate until the end. A shot that left before 15:00 and lands after it does nothing.
            match.Until(26_990);
            match.Minion(Team.Blue, UnitKind.MeleeMinion, 46_000, 30_000);
            match.Hit(26_999, 1, RedUpperGate, 100).Hit(27_000, 1, RedUpperGate, 100).Hit(27_001, 1, RedUpperGate, 100).Until(27_002);
            Assert.Equal(2_300, match.HpOf(RedUpperGate));

            // Gold, death, return and the fountains go on.
            match.Hit(27_010, 1, 4).Until(27_011);
            Assert.Equal(27_010 + 750, match.ReturnTick(3));
            int before = match.Gold(1);
            match.Until(27_761);
            Assert.Equal((1_200, before + 25), (match.Hero(3).Hp - match.Hero(3).Rank * 40, match.Gold(1)));
        });

        private sealed class EndsOn : IEndingStage
        {
            private readonly int _tick;
            public EndsOn(int tick) => _tick = tick;
            public void Judge(WorldState world, TickData tick)
            {
                if (world.Tick == _tick) world.Status = MatchStatus.Draw;
            }
        }

        [Fact]
        public void No_gold_after_the_end()
        {
            var match = new EconomyMatch(ending: new EndsOn(330));
            match.Hit(320, 4, 1).Hit(330, 1, WestFang).Hit(331, 1, EastFang).Until(1_000);
            Assert.Equal(new[] { 2 + 80, 2, 2, 2 + 120, 2, 2 }, match.Golds); // what happened on the last tick still counts
            Assert.Equal(0, match.Hero(0).Hp);
        }

        [Fact]
        public void No_side_has_an_edge()
        {
            // Both teams hit a camp at the very same moment, and it is too much for it. Neither may have it alone.
            foreach (int camp in new[] { WestFang, EastFang })
                EconomyMatch.BothWays(match =>
                {
                    match.Hit(301, 1, camp).Hit(301, 4, camp).Until(302);
                    Assert.Equal(new[] { (301, 1, camp, 40), (301, 4, camp, 40) }, match.Paid);
                });

            // Whole fights with random hits by everyone on everyone, played both ways.
            var random = new Random(53);
            var more = new Random(67);
            int shared = 0, both = 0, returns = 0, ranks = 0, missed = 0, pieces = 0, prices = 0;
            for (int round = 0; round < 16; round++)
            {
                var one = new EconomyMatch();
                var two = new EconomyMatch(isSwapped: true);
                var minions = new List<int>();
                for (int seat = 0; seat < 6; seat++)
                {
                    int x = random.Next(-72_000, 72_001), y = random.Next(-39_000, 39_001);
                    one.Place(seat, x, y);
                    two.Place(seat, x, y);
                }
                for (int tick = 0; tick < 900; tick++)
                {
                    if (tick % 100 == 0)
                    {
                        minions.Clear();
                        for (int i = 0; i < 12; i++)
                        {
                            var kind = (UnitKind)random.Next(2, 5);
                            int x = random.Next(-72_000, 72_001);
                            minions.Add(one.Minion((Team)(i % 2), kind, x, 0));
                            Assert.Equal(minions[^1], two.Minion((Team)(i % 2), kind, x, 0));
                        }
                    }
                    int hits = random.Next(4);
                    for (int i = 0; i < hits; i++)
                    {
                        int hero = random.Next(6), enemy = (hero < 3 ? 4 : 1) + random.Next(3), damage = random.Next(100, 900);
                        int minion = random.Next(12);
                        var (source, target) = random.Next(6) switch
                        {
                            0 => (minions[minion], (minion % 2 == 0 ? 4 : 1) + random.Next(3)),
                            1 => (WestFang + random.Next(6), enemy),
                            2 => (hero + 1, minions[minion / 2 * 2 + (hero < 3 ? 1 : 0)]),
                            3 => (hero + 1, WestFang + random.Next(2)),
                            _ => (hero + 1, enemy),
                        };
                        HitStatus? status = random.Next(3) == 0 ? new HitStatus(StatusKind.Slow, 2_500, 30) : null;
                        one.Hit(tick, source, target, damage, status);
                        two.Hit(tick, source, target, damage, status);
                        if (target != WestFang || hero >= 3) continue;
                        one.Hit(tick, 4, target, damage); // and one of the others at the same moment
                        two.Hit(tick, 4, target, damage);
                    }
                    if (tick % 10 == 5)
                    {
                        // A minion kills a minion, and one of either side breaks a piece out of a gate.
                        int killed = more.Next(12), side = more.Next(2), damage = more.Next(300, 6_000);
                        if (one.HpOf(minions[killed]) > 0)
                        {
                            one.Hit(tick, minions[killed ^ 1], minions[killed]);
                            two.Hit(tick, minions[killed ^ 1], minions[killed]);
                        }
                        int gate = (side == 0 ? BlueUpperGate : RedUpperGate) + more.Next(2), enemy = more.Next(3) + (side == 0 ? 3 : 0);
                        foreach (var match in new[] { one, two })
                        {
                            if (tick % 50 == 5 && match.Hero(enemy).IsAlive) match.Place(enemy, side == 0 ? -46_000 : 46_000, gate % 3 == 0 ? 20_000 : -20_000);
                            match.Hit(tick, enemy + 1, gate, damage);
                        }
                    }
                    one.Step();
                    two.Step();
                    AssertSame(one, two);
                    missed += one.Announced(MatchEventKind.GoldEarned, lastOnly: true).Count(e => EntityIds.IsMinion(e.Other) && e.Amount is 8 or 10);
                    pieces += one.Announced(MatchEventKind.GoldEarned, lastOnly: true).Count(e => EntityIds.IsStructure(e.Other) && one.HpOf(e.Other) > 0);
                    prices += one.Announced(MatchEventKind.GoldEarned, lastOnly: true).Count(e => EntityIds.IsHero(e.Other) && e.Amount > 60 && e.Amount != 120);
                    both += one.Last.Deaths.Select(d => d.Team).Where(t => t != null).Distinct().Count() == 2 ? 1 : 0;
                    shared += one.Last.Deaths.Count(d => d.RivalId != EntityIds.None);
                }
                returns += one.Announced(MatchEventKind.Spawned).Length;
                ranks += one.Announced(MatchEventKind.RankReached).Length;
            }
            Assert.True(shared > 5 && both > 5 && returns > 50 && ranks > 5 && missed > 5 && pieces > 5 && prices > 50, $"Too little happened: {shared} shared, {both} ticks on which both lost someone, {returns} returns, {ranks} ranks, {missed} half payments, {pieces} shares of a gate, {prices} other prices than 120.");

            static void AssertSame(EconomyMatch one, EconomyMatch two)
            {
                for (int seat = 0; seat < 6; seat++)
                {
                    HeroState a = one.Hero(seat), b = two.Hero(seat);
                    Assert.Equal((a.Hp, a.Rank, one.PlaceOf(seat), a.ImmuneEndTick, one.Gold(seat), one.ReturnTick(seat), one.Bounty(seat)),
                        (b.Hp, b.Rank, two.PlaceOf(seat), b.ImmuneEndTick, two.Gold(seat), two.ReturnTick(seat), two.Bounty(seat)));
                }
                Assert.Equal(Said(one), Said(two));

                static object[] Said(EconomyMatch match) => new[] { MatchEventKind.GoldEarned, MatchEventKind.HeroFell, MatchEventKind.Spawned, MatchEventKind.RankReached, MatchEventKind.Healed }
                    .SelectMany(kind => match.Announced(kind, lastOnly: true).Select(e => (object)(kind, e))).ToArray();
            }
        }

        [Fact]
        public void Everything_it_remembers_is_saved()
        {
            var match = new EconomyMatch();
            for (int seat = 0; seat < 6; seat++)
                match.Hit(300, 6 - seat, seat + 1, 10).Hit(301, seat < 3 ? 5 : 2, seat + 1, 10, new HitStatus(StatusKind.Slow, 2_500, 30));
            match.Hit(302, 1, 4).Until(310);
            var world = match.World;

            List<string> tried = new List<string>(), empty = new List<string>();
            Assert.Empty(StateFields.NotInChecksum(world.EconomyMemory, () => TestWorlds.Checksum(world), tried, empty));
            Assert.Equal(new[] { "EconomyState._contacts[3]" }, empty); // he is dead, and what led to it is paid
            foreach (string field in new[] { "_gold[5]", "_returnTicks[3]", "_bounties[5].Units", "_bounties[0].WaitingUnits", "_bounties[3].OutOfCombatTick", "_bounties[2].ShownGold", "_contacts[0][0].HeroId", "_contacts[0][0].Tick", "_contacts[0][0].IsDamage" })
                Assert.Contains("EconomyState." + field, tried);

            // A copy shares nothing with it, and goes on the same, with contacts, gold and someone dead.
            var copy = world.Clone();
            Assert.Empty(StateFields.References(world.EconomyMemory).Intersect(StateFields.References(copy.EconomyMemory), ReferenceEqualityComparer.Instance));
            var again = new EconomyMatch(world: copy);
            foreach (var m in new[] { match, again }) m.Hit(320, 5, 1).Hit(330, 2, 5).Until(700);
            Assert.Equal(TestWorlds.Checksum(match.World), TestWorlds.Checksum(again.World));
            Assert.NotEmpty(again.Paid);
        }
    }
}
