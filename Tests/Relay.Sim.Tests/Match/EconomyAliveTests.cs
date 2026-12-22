using Relay.Sim;
using Relay.Sim.Tests.World;
using static Relay.Sim.Tests.World.TestField;

namespace Relay.Sim.Tests.Match
{
    public class EconomyAliveTests
    {
        // Seats 0 to 2 are the heroes 1 to 3 of one team, 3 to 5 are 4 to 6 of the other. Which color that is changes: see EconomyMatch.
        private static readonly int[] Nothing = new int[6];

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

            // A hero: 120, and 40 for the others who hurt or held him. A shield is hurt too. Whoever comes too late gets nothing.
            HeroEffects.GiveShield(match.World, new TickData(), match.Hero(3), 1, 4, 50, 200);
            match.Hit(340, 2, 4, 30).Hit(350, 3, 4, 10, new HitStatus(StatusKind.Slow, 2_500, 30)).Hit(355, 1, 4).Hit(355, 2, 4).Until(356);
            Assert.Equal(new[] { 118 + 120, 2 + 20, 34 + 20, 82, 2, 2 }, match.Golds);

            // Gates and cores are worth nothing.
            match.Minion(Team.Blue, UnitKind.MeleeMinion, 46_000, 26_000);
            match.Minion(Team.Blue, UnitKind.MeleeMinion, 62_000, 0);
            match.Hit(357, 1, RedUpperGate).Hit(358, 1, RedCore).Until(359);
            Assert.Equal((0, 0), (match.HpOf(RedUpperGate), match.HpOf(RedCore)));
            Assert.Equal(238, match.Gold(0));

            // What was announced is what was paid.
            match.Until(600);
            Assert.Equal(new[] { (20, 1, melee, 16), (30, 1, ranged, 20), (40, 3, ram, 32), (301, 1, EastFang, 80), (302, 4, EastShell, 80), (355, 1, 4, 120), (355, 2, 4, 20), (355, 3, 4, 20) },
                match.Paid);
            for (int seat = 0; seat < 6; seat++)
                Assert.Equal(match.Gold(seat), match.Announced(MatchEventKind.GoldEarned).Where(e => e.Unit == seat + 1).Sum(e => e.Amount));
        });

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
            match.Until(601);
            int[] before = match.Golds;
            match.Hit(610, 5, 1, 10).Hit(610, 6, 1, 10).Hit(611, minion, 1).Until(612);
            Assert.Equal(new[] { before[3], before[4] + 40, before[5] + 120 }, match.Golds.Skip(3));

            // Only one of his own has touched this one lately. That is no enemy, so nobody is paid.
            match.Hit(612, 3, 2, 10).Hit(613, minion, 2).Until(614);
            Assert.Equal(before.Take(3), match.Golds.Take(3));
            Assert.Equal(new[] { before[3], before[4] + 40, before[5] + 120 }, match.Golds.Skip(3));

            // One hit that hurts and slows is still damage, although the slow is noted after it.
            match.Hit(620, 4, 3, 10, new HitStatus(StatusKind.Slow, 2_500, 30)).Hit(640, minion, 3).Until(641);
            Assert.Equal((640, 4, 3, 120), match.Paid.Last());
        });

        [Fact]
        public void An_old_fight_does_not_count_for_the_next_death() => EconomyMatch.BothWays(match =>
        {
            // Back after 5 s, and dead again before the 8 s are over.
            int minion = match.Minion(Team.Red);
            match.Hit(10, 4, 1, 10).Hit(11, 5, 1).Hit(230, minion, 1).Until(240);
            Assert.Equal(0, match.Hero(0).Hp);
            Assert.Equal(new[] { (11, 4, 1, 40), (11, 5, 1, 120) }, match.Paid);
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
            Assert.Equal((1, 525, 1_225, 1_100), (match.Hero(0).Rank, match.Hero(0).Hp, match.Hero(0).MaxHp, match.Hero(3).Hp));
            match.Until(338);
            Assert.Equal(1_100 - 102, match.Hero(3).Hp);

            // A dead one rises too, stays dead, and comes back with all of it. After six it only earns.
            for (int i = 0; i < 88; i++) match.Hit(341, 1, match.Minion(Team.Red, UnitKind.SiegeRam));
            match.Hit(340, 4, 1).Until(342);
            Assert.Equal((6, 0, 1_350), (match.Hero(0).Rank, match.Hero(0).Hp, match.Hero(0).MaxHp));
            Assert.Equal(400 + 88 * 32 + 2, match.Gold(0));
            match.Until(match.ReturnTick(0) + 1);
            Assert.Equal((6, 1_350), (match.Hero(0).Rank, match.Hero(0).Hp));
            Assert.Equal(new[] { (307, 1, 0, 1), (341, 1, 0, 6) }, match.Announced(MatchEventKind.RankReached));
        });

        [Fact]
        public void Death_and_return() => EconomyMatch.BothWays(match =>
        {
            var hero = match.Place(0, 0, 0).Hero(0);
            match.Until(2_699).Send(0, Verb.CastE, x: 1_000).Hit(2_699, 4, 1, 10, new HitStatus(StatusKind.Slow, 2_500, 900)).Step();
            hero.DamageBuff = new DamageBuff(1_000, 5_000);
            hero.SpeedBuff = new SpeedBuff(2_500, 5_000);
            hero.NextBasic = new NextBasicBuff(1_000, 5_000);
            HeroEffects.GiveShield(match.World, new TickData(), hero, 1, 1, 100, 900);
            var dashes = hero.Abilities[(int)AbilitySlot.E];

            // 1:30, so one second more than at the start. It lies there until then and obeys nobody.
            match.Hit(2_700, 4, 1).Until(2_701);
            Assert.Equal((0, 2_880), (hero.Hp, match.ReturnTick(0)));
            Assert.Equal(new[] { (2_700, 1, 0, 2_880) }, match.Announced(MatchEventKind.HeroFell));
            Vec2 fell = match.PlaceOf(0);
            match.Send(0, Verb.Move, x: 5_000).Until(2_880);
            Assert.Equal((0, fell), (hero.Hp, match.PlaceOf(0)));

            // On its tick it is back at its own place, full, with nothing left on it but what it earned, and walks at once.
            match.Send(0, Verb.Move, x: 0, y: 2_000).Step();
            Assert.Equal((1_200, 0, new Vec2(-68_000 + 183, 2_000)), (hero.Hp, match.ReturnTick(0), match.PlaceOf(0)));
            Assert.Equal((0, 0, null, null, null), (hero.Shields.Length, hero.Statuses.Length, hero.DamageBuff, hero.SpeedBuff, hero.NextBasic));
            Assert.Equal((dashes.Charges, dashes.NextChargeTick), (hero.Abilities[(int)AbilitySlot.E].Charges, hero.Abilities[(int)AbilitySlot.E].NextChargeTick));
            Assert.Contains((2_880, 1, 0, 0), match.Announced(MatchEventKind.Spawned));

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
            match.Place(0, -68_000, 3_900).Place(1, 0, 0).Place(2, 0, 5_000).Hit(1, 4, 1).Until(151);
            Assert.Equal((0, 151), (match.Hero(0).Hp, match.ReturnTick(0)));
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
            // Back on tick 151, safe through 210. Hit by 100 every tick. The number is the first tick on which it hurts.
            Assert.Equal(211, FirstHurt(_ => { }));
            Assert.Equal(211, FirstHurt(m => m.Send(0, Verb.CastW, x: 1_000)));
            Assert.Equal(211, FirstHurt(m => m.Send(0, Verb.CastE, y: 1_000), new Vec2(-68_000, -1_000))); // a dash inside the fountain
            Assert.Equal(161, FirstHurt(m => m.Send(0, Verb.CastQ, x: 1_000)));
            Assert.Equal(161, FirstHurt(m => m.Send(0, Verb.CastR, x: 1_000)));
            Assert.Equal(161, FirstHurt(m => m.Send(0, Verb.AttackTarget, 4), enemy: new Vec2(-67_000, 2_000)));

            // The disc has 4 m. 3 m outside it he is no longer safe, whoever brought him there.
            Assert.Equal(161, FirstHurt(_ => { }, new Vec2(-68_000, 7_000)));
            Assert.Equal(211, FirstHurt(_ => { }, new Vec2(-68_000, 6_999)));
            // From x -68 at 183 mm a tick: past 6,708 mm, where that line is at this height, on the 37th step.
            Assert.Equal(160 + 37, FirstHurt(m => m.Send(0, Verb.Move, x: 0, y: 2_000)));

            // An enemy who walks into him from behind shoves him over the edge. That alone costs him nothing.
            Vec2 edge = new Vec2(-68_000, 3_900), behind = new Vec2(-68_000, 2_950);
            Assert.Equal(211, FirstHurt(m => m.Send(3, Verb.Move, x: -68_000, y: 4_500), edge, behind, isOutside: true));

            // Side by side with a friend, a short new order each tick: 3,900 and 17 times 183 is past 7,000, and no further.
            Assert.Equal(160 + 17, FirstHurt(m => m.Place(1, -67_000, 3_900), edge, isOutside: true, eachTick: m =>
            {
                for (int seat = 0; seat < 2; seat++) m.Send(seat, Verb.Move, x: m.PlaceOf(seat).X, y: m.PlaceOf(seat).Y + 183);
            }));

            static int FirstHurt(Action<EconomyMatch> onTick160, Vec2? place = null, Vec2? enemy = null, bool isOutside = false,
                Action<EconomyMatch>? eachTick = null)
            {
                var firsts = new List<int>();
                EconomyMatch.BothWays(match =>
                {
                    match.Place(1, 0, 0).Place(2, 0, 5_000).Hit(1, 4, 1).Until(152);
                    for (int tick = 152; tick < 240; tick++) match.Hit(tick, 5, 1, 100);
                    match.Until(160);
                    if (place is Vec2 there) match.Place(0, there.X, there.Y);
                    if (enemy is Vec2 next) match.Place(3, next.X, next.Y);
                    onTick160(match);
                    while (match.Hero(0).Hp == match.Hero(0).MaxHp && match.World.Tick < 240)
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
            Assert.Equal(Nothing, match.Golds); // nobody hurt him but the fountain
            Assert.Equal(60 + 150, match.ReturnTick(3));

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
            Assert.Equal(2_900, match.HpOf(RedUpperGate));

            // Gold, death, return and the fountains go on.
            match.Hit(27_010, 1, 4).Until(27_011);
            Assert.Equal(27_010 + 450, match.ReturnTick(3));
            int before = match.Gold(1);
            match.Until(27_461);
            Assert.Equal((1_350, before + 15), (match.Hero(3).Hp + 150 - match.Hero(3).Rank * 25, match.Gold(1)));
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
            int shared = 0, both = 0, returns = 0, ranks = 0;
            for (int round = 0; round < 12; round++)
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
                    one.Step();
                    two.Step();
                    AssertSame(one, two);
                    both += one.Last.Deaths.Select(d => d.Team).Where(t => t != null).Distinct().Count() == 2 ? 1 : 0;
                    shared += one.Last.Deaths.Count(d => d.RivalId != EntityIds.None);
                }
                returns += one.Announced(MatchEventKind.Spawned).Length;
                ranks += one.Announced(MatchEventKind.RankReached).Length;
            }
            Assert.True(shared > 5 && both > 5 && returns > 50 && ranks > 5, $"Too little happened: {shared} shared, {both} ticks on which both lost someone, {returns} returns, {ranks} ranks.");

            static void AssertSame(EconomyMatch one, EconomyMatch two)
            {
                for (int seat = 0; seat < 6; seat++)
                {
                    HeroState a = one.Hero(seat), b = two.Hero(seat);
                    Assert.Equal((a.Hp, a.Rank, one.PlaceOf(seat), a.ImmuneEndTick, one.Gold(seat), one.ReturnTick(seat)),
                        (b.Hp, b.Rank, two.PlaceOf(seat), b.ImmuneEndTick, two.Gold(seat), two.ReturnTick(seat)));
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
            foreach (string field in new[] { "_gold[5]", "_returnTicks[3]", "_contacts[0][0].HeroId", "_contacts[0][0].Tick", "_contacts[0][0].IsDamage" })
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
