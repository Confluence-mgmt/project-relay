using Relay.Sim;
using Relay.Sim.Tests.Movement;
using Relay.Sim.Tests.Projectiles;
using Relay.Sim.Tests.World;
using static Relay.Sim.Tests.World.TestField;

namespace Relay.Sim.Tests.Combat
{
    public class UnitCombatTests
    {
        private static readonly DamageBuff OldBonus = new DamageBuff(3_000, 1_000);

        [Fact]
        public void Heroes_hit_units()
        {
            Basics_on_minions();
            Strikes_hit_everyone_but_structures();
            The_dragon_is_for_heroes();
            Structures_take_only_basics();
            Camps_have_their_own_rules();
        }

        private static void Basics_on_minions()
        {
            // 360 HP: four blows of 100, on ticks 6, 36, 66 and 96. The last takes only what is left.
            var battle = new UnitBattle().Place(0, 0, 0);
            int minion = battle.Minion(Team.Red, 2_000, 0), bystander = battle.Minion(Team.Red, 1_000, 0);
            battle.Send(0, Verb.AttackTarget, minion).Until(97);
            Assert.Equal(new[] { 100, 100, 100, 60 }.Select((amount, i) => (SimEventKind.Damage, minion, 6 + 30 * i, amount)), battle.Hits);
            Assert.Equal(new[] { 4 }, battle.Events.Where(e => e.Flags == SimEventFlags.Lethal).Select(e => e.CastId));
            var death = Assert.Single(battle.Deaths);
            Assert.Equal((minion, UnitKind.MeleeMinion, (Team?)Team.Red, new Vec2(2_000, 0), 4, 1, 0),
                (death.VictimId, death.Kind, death.Team, death.Place, death.CastId, death.KillerId, death.RivalId));
            Assert.Equal(new[] { bystander }, battle.World.Minions.Select(m => m.Id));
            // He is done with it, and nobody can be told to hit it any more.
            Assert.Equal(OrderKind.None, battle.Until(98).World.Heroes[0].Order);
            Assert.Equal(OrderKind.None, battle.Send(0, Verb.AttackTarget, minion).Until(100).World.Heroes[0].Order);

            // Not an ally, and not from out of reach: then he walks.
            battle = new UnitBattle().Place(0, 0, 0);
            int friend = battle.Minion(Team.Blue, 1_000, 0), far = battle.Minion(Team.Red, 2_001, 0);
            Assert.Equal(OrderKind.None, battle.Send(0, Verb.AttackTarget, friend).Until(1).World.Heroes[0].Order);
            Assert.Null(battle.Send(0, Verb.AttackTarget, far).Until(2).World.Heroes[0].Windup);
            Assert.True(battle.World.Heroes[0].Position.X > 0);

            // The rank counts against minions, added to the bonus from a block: 100% + 40% + 6 x 3%.
            battle = new UnitBattle().Place(0, 0, 0);
            minion = battle.Minion(Team.Red, 1_000, 0);
            battle.World.Heroes[0].Rank = 6;
            battle.World.Heroes[0].DamageBuff = new DamageBuff(4_000, 300);
            battle.Send(0, Verb.AttackTarget, minion).Until(7);
            Assert.Equal((SimEventKind.Damage, minion, 6, 158), Assert.Single(battle.Hits));

            // An arrow follows it: 5500 to its edge minus 350, at 600 a tick.
            battle = new UnitBattle(hero: Hunt.Archer(18_000)).Place(0, 0, 0);
            minion = battle.Minion(Team.Red, 5_500, 0);
            battle.Send(0, Verb.AttackTarget, minion).Until(7).Send(0, Verb.Stop).Until(40);
            Assert.Equal((SimEventKind.Damage, minion, 14, 76), Assert.Single(battle.Hits));

            // One that is gone before it arrives is a miss.
            battle = new UnitBattle(hero: Hunt.Archer(18_000)).Place(0, 0, 0);
            minion = battle.Minion(Team.Red, 5_500, 0);
            battle.Units.At(9, tick => tick.Hits.Add(new PendingHit(99, 2, minion, 360)));
            battle.Send(0, Verb.AttackTarget, minion).Until(40);
            Assert.Equal(new[] { (SimEventKind.Damage, minion, 9, 360), (SimEventKind.Miss, minion, 10, 0) }, battle.Hits);
        }

        private static void Strikes_hit_everyone_but_structures()
        {
            // Q from the middle of three: the first jab is on tick 5 of the cast. The camp is there from tick 300.
            var battle = new UnitBattle().Place(0, -29_000, 13_000).Place(3, -27_500, 13_800).Until(301);
            int near = battle.Minion(Team.Red, -27_000, 12_500), behind = battle.Minion(Team.Red, -30_000, 13_000), friend = battle.Minion(Team.Blue, -28_000, 13_000);
            battle.Send(0, Verb.CastQ, x: 1_000).Until(307);
            // The camp takes all of it (ruling R82).
            Assert.Equal(new[] { (4, 55), (WestFang, 55), (near, 55) }.Select(h => (SimEventKind.Damage, h.Item1, 306, h.Item2)), battle.Hits);
            Assert.Equal((360, 360), (battle.HpOf(behind), battle.HpOf(friend)));

            // A camp is no lane unit, so the rank does not count against it.
            battle.World.Heroes[0].Rank = 5;
            battle.Until(316);
            Assert.Equal(new[] { (4, 63), (WestFang, 55), (near, 63) }, battle.Hits.Skip(3).Select(h => (h.Target, h.Amount)));

            battle = new UnitBattle().Place(0, 43_900, 26_000).Send(0, Verb.CastQ, x: 1_000).Until(60);
            Assert.Empty(battle.Hits);
            Assert.Equal(2_400, battle.HpOf(RedUpperGate));
        }

        private static void The_dragon_is_for_heroes()
        {
            // Through a minion and a camp to the hero behind them (SPEC sections 12 and 38).
            var battle = new UnitBattle().Place(0, -31_000, 13_000).Place(3, -22_000, 13_000).Until(301);
            int minion = battle.Minion(Team.Red, -28_500, 13_000);
            battle.Send(0, Verb.CastR, x: 1_000).Until(360);
            Assert.Equal(new[] { (4, 300) }, battle.Hits.Select(h => (h.Target, h.Amount)));
            Assert.Equal((360, 2_400), (battle.HpOf(minion), battle.HpOf(WestFang)));
        }

        private static void Structures_take_only_basics()
        {
            // The blow reaches 2 m from the surface, so 4 m from the center. Alone 15%, and neither rank nor execute counts.
            var battle = new UnitBattle().Place(0, 42_000, 26_000);
            battle.World.Heroes[0].Rank = 6;
            battle.Send(0, Verb.AttackTarget, RedUpperGate).Until(7);
            Assert.Equal((SimEventKind.Damage, RedUpperGate, 6, 15), Assert.Single(battle.Hits));
            // With a wave, everything. The bonus of a block counts.
            battle.Minion(Team.Blue, 37_000, 26_000);
            battle.World.Heroes[0].DamageBuff = new DamageBuff(4_000, 66);
            battle.Until(67);
            Assert.Equal(new[] { 15, 140, 100 }, battle.Hits.Select(h => h.Amount));

            battle = new UnitBattle().Place(0, 41_999, 26_000).Send(0, Verb.AttackTarget, RedUpperGate).Until(1);
            Assert.Null(battle.World.Heroes[0].Windup);

            // The core is safe behind both gates, and open from the tick after one falls.
            battle = new UnitBattle().Place(0, 58_000, 0).Send(0, Verb.AttackTarget, RedCore).Until(37);
            Assert.Empty(battle.Hits);
            battle.Minion(Team.Blue, 40_000, -26_000);
            battle.Units.At(40, tick => tick.Hits.Add(new PendingHit(99, 2, RedLowerGate, 2_400)));
            battle.Until(41);
            Assert.Equal(RedLowerGate, Assert.Single(battle.Deaths).VictimId);
            Assert.Equal((8, 6), (battle.World.FallenGates, battle.World.Structures.Length));
            Assert.Equal((SimEventKind.Damage, RedCore, 66, 15), battle.Until(67).Hits[^1]);

            // On the real map a gate is made of forest. An arrow meant for it arrives at its surface: 6400 at 600 a tick.
            battle = new UnitBattle(RealMap.Map, Hunt.Archer(18_000)).Place(0, 37_600, 26_000);
            battle.Send(0, Verb.AttackTarget, RedUpperGate).Until(7).Send(0, Verb.Stop).Until(40);
            Assert.Equal((SimEventKind.Damage, RedUpperGate, 16, 11), Assert.Single(battle.Hits));
            // The same at the core, at a slant. It is safe, so there is nothing to see but that nothing missed.
            battle = new UnitBattle(RealMap.Map, Hunt.Archer(18_000)).Place(0, 56_000, 6_000);
            battle.Send(0, Verb.AttackTarget, RedCore).Until(7).Send(0, Verb.Stop);
            Assert.Single(battle.World.FollowingShots);
            Assert.Empty(battle.Until(40).World.FollowingShots);
            Assert.Empty(battle.Hits);
        }

        private static void Camps_have_their_own_rules()
        {
            // Not there before 00:10.
            var battle = new UnitBattle().Place(0, -28_000, 13_000).Send(0, Verb.AttackTarget, WestFang).Until(1);
            Assert.Equal(OrderKind.None, battle.World.Heroes[0].Order);
            battle.Until(301).Send(0, Verb.AttackTarget, WestFang).Until(308);
            Assert.Equal((SimEventKind.Damage, WestFang, 307, 100), Assert.Single(battle.Hits));
            Assert.Equal((2_300, CampMode.Fighting), (battle.HpOf(WestFang), battle.World.Camps[0].State.Mode));
            // A minion's hit is not its business.
            battle.Units.At(310, tick => tick.Hits.Add(new PendingHit(99, EntityIds.FirstMinion, WestFang, 50)));
            battle.Until(311);
            Assert.Equal(2_300, battle.HpOf(WestFang));

            // On its way home it is no target any more, and what still lands does nothing.
            battle.Place(0, -10_000, 13_000).Send(0, Verb.Stop);
            battle.World.Camps[0].Place = new Vec2(-26_000, 13_000);
            battle.Until(400);
            Assert.Equal(CampMode.Returning, battle.World.Camps[0].State.Mode);
            battle.Units.At(401, tick => tick.Hits.Add(new PendingHit(99, 1, WestFang, 50)));
            battle.Send(0, Verb.AttackTarget, WestFang).Until(402);
            Assert.Equal((OrderKind.None, 2_300), (battle.World.Heroes[0].Order, battle.HpOf(WestFang)));

            // Both teams hit it on every blow: 12 times 200. They share, whoever has which seat.
            foreach (var (blue, red) in new[] { (0, 3), (2, 4) })
            {
                var both = new UnitBattle().Place(blue, -28_000, 13_000).Place(red, -26_000, 13_000).Until(301);
                both.Send(red, Verb.AttackTarget, WestFang).Send(blue, Verb.AttackTarget, WestFang).Until(301 + 6 + 330 + 1);
                var shared = Assert.Single(both.Deaths);
                Assert.Equal((WestFang, UnitKind.Camp, (Team?)null, blue + 1, red + 1), (shared.VictimId, shared.Kind, shared.Team, shared.KillerId, shared.RivalId));
                Assert.Equal(2_400, both.Hits.Where(h => h.Target == WestFang).Sum(h => h.Amount));
            }

            // A tick later is not the same moment.
            battle = new UnitBattle().Place(0, -28_000, 13_000).Place(3, -26_000, 13_000).Until(301);
            battle.Send(0, Verb.AttackTarget, WestFang).Until(302).Send(3, Verb.AttackTarget, WestFang).Until(660);
            Assert.Equal((4, EntityIds.None), (battle.Deaths[0].KillerId, battle.Deaths[0].RivalId));
        }

        [Fact]
        public void Each_team_learns_of_a_death_what_it_saw_itself()
        {
            // The camp dies on tick 310. The hero of the other team is near or far, and lives or dies on the same tick, before it does.
            // Whoever hurts it is near enough to see it, unless he fell there while his shot was in the air.
            foreach (var (killer, other) in new[] { (0, 3), (3, 0) })
            foreach (var (killerSees, otherSees, otherDies) in new[] { (true, true, false), (true, true, true), (true, false, false), (false, true, true), (false, false, false) })
            {
                var battle = new UnitBattle().Place(killer, -28_000, 13_000).Place(other, otherSees ? -20_000 : 0, 10_000);
                if (!killerSees) battle.Units.At(305, _ => battle.World.Heroes[killer].Hp = 0);
                battle.Units.At(310, tick =>
                {
                    if (otherDies) tick.Hits.Add(new PendingHit(900, killer + 1, other + 1, 5_000));
                    tick.Hits.Add(new PendingHit(901, killer + 1, WestFang, 5_000));
                });
                battle.Until(311);
                Assert.Equal(otherDies ? 2 : 1, battle.Deaths.Count);
                Assert.Equal((killerSees, otherSees), (Knows(killer), Knows(other)));

                bool Knows(int seat)
                {
                    var timer = battle.World.Camps[0].State.TimerFor(battle.World.Heroes[seat].Team);
                    if (timer.Kind == CampTimerKind.Returns) Assert.Equal(310 + CampNumbers.RespawnTicks, timer.ReturnTick);
                    return timer.Kind == CampTimerKind.Returns;
                }
            }
        }

        [Fact]
        public void A_camp_is_shared_only_by_hits_of_one_moment() // ruling R41
        {
            ImpactTime early = Duel.TimeOf(100, 600), late = Duel.TimeOf(500, 600);
            foreach (var (first, second) in new[] { (0, 3), (3, 0) })
            foreach (var (firstTime, secondTime, firstDamage, shared, killer) in new[]
            {
                (early, early, 2_400, true, 0), (early, early, 2_300, true, 0), (early, late, 2_300, false, 1), (early, late, 2_400, false, 0),
            })
            {
                var battle = new UnitBattle().Place(first, -28_000, 13_000).Place(second, -26_000, 13_000);
                battle.Units.At(310, tick =>
                {
                    tick.Hits.Add(new PendingHit(901, second + 1, WestFang, 300, time: secondTime));
                    tick.Hits.Add(new PendingHit(900, first + 1, WestFang, firstDamage, time: firstTime));
                });
                battle.Until(311);
                var death = Assert.Single(battle.Deaths);
                if (shared) Assert.Equal(new[] { 1, 4 }, new[] { death.KillerId, death.RivalId }.Order());
                else Assert.Equal(((killer == 0 ? first : second) + 1, EntityIds.None), (death.KillerId, death.RivalId));
                // The blow that ends it says so, and is the last.
                Assert.Equal(SimEventFlags.Lethal, battle.Events[^1].Flags);
                Assert.Equal(1, battle.Events.Count(e => e.Flags == SimEventFlags.Lethal));
            }
        }

        [Fact]
        public void Equal_hits_stay_in_the_order_they_came()
        {
            // No hero can do this today: many hits of one cast on one target at one moment. Mixed in are those of an earlier cast.
            var world = TestWorlds.New();
            var tick = new TickData();
            for (int i = 1; i <= 60; i++) tick.Hits.Add(new PendingHit(i % 3 == 0 ? 7 : 8, 1, 4, i));
            world.Heroes[3].Hp = 1_000_000;
            new CombatStage().ResolveHits(world, tick);
            Assert.Equal(Enumerable.Range(1, 60).OrderBy(i => i % 3 != 0), tick.Events.Select(e => e.Amount));
        }

        [Fact]
        public void A_camp_that_wakes_is_announced_once()
        {
            var battle = new UnitBattle().Place(0, -28_000, 13_000);
            foreach (int tick in new[] { 310, 311 }) battle.Units.At(tick, t => t.Hits.Add(new PendingHit(tick, 1, WestFang, 10)));
            var woke = Assert.Single(battle.Until(312).Announcements);
            Assert.Equal((MatchEventKind.CampWoke, 310, WestFang, 1), (woke.Kind, woke.Tick, woke.UnitId, woke.OtherId));
        }

        [Fact]
        public void A_shot_is_swept_against_the_unit_s_own_walk()
        {
            // It comes 300 nearer in the tick: 850 to its edge, closing at 600 + 300. Standing where it ends up it would be 550 at 600.
            var world = TestWorlds.New();
            int minion = world.SpawnMinion(UnitKind.MeleeMinion, Team.Red, SmithLane.Upper, new Vec2(1_200, 0), Direction.From(new Vec2(1, 0)));
            var tick = new TickData(world, OpenTerrain.Instance);
            world.Minions[0].Place = new Vec2(900, 0);
            world.Heroes[0].Position = new Vec2(0, 5_000); // he sees it
            world.FireFollowingShot(1, Team.Blue, 1, minion, 76, 18_000, default);
            new ProjectileStage().FlyShots(world, tick);
            Assert.InRange(Assert.Single(tick.Hits).Time.Numerator, 65_536 * 850 / 900 - 2, 65_536 * 850 / 900 + 2);

            // Someone put there was there all along.
            Assert.True(world.TryFind(minion, out var unit));
            Assert.Equal(new Vec2(1_200, 0), tick.SweptFrom(unit));
            world.Minions[0].Place = new Vec2(9_000, 0);
            Assert.True(world.TryFind(minion, out unit));
            Assert.Equal(new Vec2(9_000, 0), tick.SweptFrom(unit));
        }

        [Fact]
        public void Shots_reach_a_gate_from_every_side()
        {
            // The squares of its ground stick out past its radius, most of all between the main directions.
            ITerrain terrain = new Simulation(TestWorlds.New(), RealMap.Map).Step(Array.Empty<StampedCommand>()).Terrain;
            foreach (int id in new[] { BlueUpperGate, BlueCore })
            for (int degrees = -180; degrees < 180; degrees += 5)
            {
                var world = new Simulation(TestWorlds.New(), new StageSet(), field: TestField.Crossroads).World;
                var gate = world.Structures[id - EntityIds.FirstStructure];
                Vec2 from = gate.Place + Duel.AtAngle(degrees, id == BlueCore ? 4_800 : 3_800);
                world.FireFollowingShot(4, Team.Red, 1, id, 76, 3_000, from);
                var hits = new List<PendingHit>();
                while (world.FollowingShots.Length > 0)
                {
                    var tick = new TickData(world, terrain, RealMap.Sight);
                    new ProjectileStage().FlyShots(world, tick);
                    hits.AddRange(tick.Hits);
                    world.Tick++;
                }
                Assert.True(hits.Count == 1, $"From {degrees} degrees the shot at {id} is lost.");
            }
        }

        [Fact]
        public void What_a_shot_takes_along()
        {
            // Rank 6 is 18% more. It counts as it was at the release, also when it is gone by then.
            foreach (bool follows in new[] { false, true })
            {
                var battle = new UnitBattle().Place(0, 0, 0).Place(3, 3_000, 0);
                var hero = battle.World.Heroes[0];
                hero.Rank = 6;
                battle.Units.At(1, _ =>
                {
                    if (follows) battle.World.FireFollowingShot(1, Team.Blue, 1, 4, 100, 18_000, default, hero.AttackerBp, hero.Rank);
                    else battle.World.FireShot(hero, 1, new ShotDef(0, 100, 1_000, 9_000, 18_000, false, 0));
                    hero.Rank = 0;
                });
                battle.Until(20);
                Assert.Equal((SimEventKind.Damage, 4, 118), battle.Hits.Select(h => (h.Kind, h.Target, h.Amount)).Single());
            }
            // The one of a hero's own basic too.
            var archer = new UnitBattle(hero: Hunt.Archer(18_000)).Place(0, 0, 0).Place(3, 6_000, 0);
            archer.World.Heroes[0].Rank = 6;
            archer.Send(0, Verb.AttackTarget, 4).Until(8);
            archer.World.Heroes[0].Rank = 0;
            Assert.Equal(89, archer.Send(0, Verb.Stop).Until(30).Hits.Single().Amount); // 76 x 118%, rounded down

            // A straight shot that no guard stops.
            foreach (bool canBeBlocked in new[] { false, true })
            {
                var battle = new UnitBattle().Place(0, 0, 0).Send(0, Verb.CastW, x: 1_000);
                battle.Units.At(1, _ => battle.World.FireShot(WestEmber, 1, null, new ShotDef(0, 20, 1_000, 6_000, 12_000, false, 0), new Vec2(1_200, 0),
                    Direction.From(new Vec2(-1, 0)), canBeBlocked: canBeBlocked));
                Assert.Equal(canBeBlocked ? SimEventKind.Blocked : SimEventKind.Damage, Assert.Single(battle.Until(3).Hits).Kind);
            }
        }

        [Fact]
        public void The_rank_raises_the_limit_of_shields()
        {
            var world = TestWorlds.New();
            world.Heroes[0].Rank = 6;
            HeroEffects.GiveShield(world, new TickData(), world.Heroes[0], 1, 1, 10_000, 10);
            Assert.Equal(432, Assert.Single(world.Heroes[0].Shields).Amount); // 30% of 1440
        }

        [Fact]
        public void Which_units_may_be_attacked()
        {
            // He sees the western camp, which is there from tick 300. The minion in the middle sees nothing of the eastern one.
            var battle = new UnitBattle().Place(0, -27_000, 5_000).Until(301);
            int own = battle.Minion(Team.Blue, 0, 0), enemy = battle.Minion(Team.Red, 0, 0);
            foreach (var (target, reason) in new (int, RejectReason?)[]
            {
                (own, RejectReason.TargetIsAlly), (BlueUpperGate, RejectReason.TargetIsAlly), (enemy, null), (RedUpperGate, null), (WestFang, null), (EastFang, RejectReason.MissingTarget),
                (enemy + 1, RejectReason.MissingTarget), (EntityIds.Smith, RejectReason.MissingTarget),
            })
            {
                var tick = new TickData();
                new CommandIntake().Accept(battle.World.Clone(), new[] { new StampedCommand(301, new Command(0, 1, 0, Verb.AttackTarget, target, 0, 0)) }, tick);
                Assert.Equal(reason, tick.Rejections.Count == 0 ? null : tick.Rejections.Single().Reason);
            }

            // Before it comes, a camp is nobody, although he sees its home.
            var early = new TickData();
            new CommandIntake().Accept(new UnitBattle().Place(0, -27_000, 5_000).World, new[] { new StampedCommand(0, new Command(0, 1, 0, Verb.AttackTarget, WestFang, 0, 0)) }, early);
            Assert.Equal(RejectReason.MissingTarget, early.Rejections.Single().Reason);
        }

        [Fact]
        public void Attacking_a_unit_keeps_the_waiting_cast() // ruling R38
        {
            // Q on tick 301 gives control back on 358. E waits from 355 on, and the click comes after it.
            foreach (var kind in new[] { UnitKind.MeleeMinion, UnitKind.Camp, UnitKind.Gate })
            {
                var battle = new UnitBattle().Place(0, -28_000, 13_000).Until(301);
                int target = kind == UnitKind.Camp ? WestFang : kind == UnitKind.Gate ? RedUpperGate : battle.Minion(Team.Red, -28_000, 17_000);
                battle.Send(0, Verb.CastQ, y: -1_000).Until(355).Send(0, Verb.CastE, y: 1_000).Until(356).Send(0, Verb.AttackTarget, target).Until(359);
                Assert.Equal(new[] { (301, (int)AbilitySlot.Q), (358, (int)AbilitySlot.E) },
                    battle.Events.Where(e => e.Kind == SimEventKind.CastStarted).Select(e => (e.Tick, e.Amount)));
                Assert.Equal((OrderKind.Attack, target), (battle.World.Heroes[0].Order, battle.World.Heroes[0].OrderTargetId));
            }
        }

        [Fact]
        public void Units_see_who_strikes_from_brush() // rulings R14 and R39
        {
            // He punches in the brush at the upper road. He stays in it, so from then on he is seen. A minion stands 4.6 m away.
            Vec2 near = new Vec2(-12_000, 22_500);
            foreach (var (shoots, punches, isHit) in new[] { (40, false, false), (40, true, true), (84, true, true), (93, true, true), (400, true, true) })
            {
                var battle = new UnitBattle(RealMap.Map).Place(0, -15_000, 19_000);
                int minion = battle.Minion(Team.Red, near.X, near.Y, UnitKind.RangedMinion);
                battle.Units.At(shoots, tick => battle.World.FireFollowingShot(minion, Team.Red, battle.World.TakeCastId(), 1, 32, 15_000, near));
                if (punches) battle.Send(0, Verb.CastQ, x: -1_000);
                battle.Until(shoots + 1);
                if (isHit) battle.Until(shoots + 12);
                Assert.Equal(isHit ? SimEventKind.Damage : SimEventKind.Miss, Assert.Single(battle.Hits).Kind);

                // The same for a gate that would stand there.
                battle = new UnitBattle(RealMap.Map).Place(0, -15_000, 19_000);
                if (punches) battle.Send(0, Verb.CastQ, x: -1_000);
                battle.Until(shoots);
                battle.World.AddStructure(new StructurePlace(Team.Red, UnitKind.Gate, near, SmithLane.Upper, 1));
                Assert.True(battle.World.TryFind(1, out var hero));
                Assert.Equal(isHit, TeamSight.Sees(battle.World, RealMap.Sight, Team.Red, hero));
            }
        }

        [Fact]
        public void Units_hit_heroes()
        {
            // Each: who hits, and whether the guard stops it, gives a bonus, or is still open afterwards.
            foreach (var (who, blocks, bonus) in new[] { ("minion", true, false), ("camp", true, false), ("bolt", true, false), ("gate", false, false), ("hero", true, true) })
            foreach (bool guards in new[] { false, true })
            {
                var battle = new UnitBattle().Place(0, 0, 0).Until(20);
                var hero = battle.World.Heroes[0];
                hero.DamageBuff = OldBonus;
                int minion = battle.Minion(Team.Red, 1_000, 0);
                battle.Units.At(21, tick =>
                {
                    var world = battle.World;
                    int cast = world.TakeCastId();
                    switch (who)
                    {
                        case "minion": tick.Hits.Add(new PendingHit(cast, minion, 1, 80, toSource: new Vec2(1_000, 0))); break;
                        case "camp": tick.Hits.Add(new PendingHit(cast, WestFang, 1, 80, toSource: new Vec2(1_000, 0))); break;
                        case "hero": tick.Hits.Add(new PendingHit(cast, 4, 1, 80, toSource: new Vec2(1_000, 0))); break;
                        case "bolt":
                            world.FireShot(WestEmber, cast, null, new ShotDef(0, 80, 1_000, 6_000, 12_000, false, 0), new Vec2(1_200, 0), Direction.From(new Vec2(-1, 0)));
                            break;
                        case "gate": world.FireFollowingShot(RedUpperGate, Team.Red, cast, 1, 80, 20_000, new Vec2(1_000, 0), canBeBlocked: false); break;
                    }
                });
                if (guards) battle.Send(0, Verb.CastW, x: 1_000);
                battle.Until(22);
                bool stopped = guards && blocks;
                Assert.Equal((stopped ? SimEventKind.Blocked : SimEventKind.Damage, 1, 21, 80), Assert.Single(battle.Hits));
                Assert.Equal(stopped ? 1_200 : 1_120, hero.Hp);
                Assert.Equal(guards && !blocks, hero.Guard.HasValue);
                Assert.Equal(stopped && bonus ? new DamageBuff(1_000, 21 + 210) : OldBonus, hero.DamageBuff);
            }

            A_gate_shoots_out_of_its_own_walls();
            Shields_and_immunity();
            A_bolt_hits_whoever_is_there();
        }

        private static void A_gate_shoots_out_of_its_own_walls()
        {
            // It leaves the middle on tick 1. 8500 to his edge at 666.67 a tick are 13 ticks.
            foreach (var (id, x) in new[] { (RedUpperGate, 37_000), (RedCore, 53_000) })
            {
                int y = id == RedCore ? 0 : 26_000;
                var battle = new UnitBattle(RealMap.Map).Place(0, x, y);
                battle.Units.At(1, tick => battle.World.FireFollowingShot(id, Team.Red, battle.World.TakeCastId(), 1, 145, 20_000,
                    battle.World.Structures[id - EntityIds.FirstStructure].Place, canBeBlocked: false));
                battle.Until(30);
                Assert.Equal((SimEventKind.Damage, 1, 13, 145), Assert.Single(battle.Hits));
            }
        }

        private static void Shields_and_immunity()
        {
            var battle = new UnitBattle().Place(0, 0, 0);
            var hero = battle.World.Heroes[0];
            hero.Shields = new[] { new Shield(30, 100) };
            hero.ImmuneEndTick = 5;
            foreach (int tick in new[] { 4, 5, 6 })
                battle.Units.At(tick, t => t.Hits.Add(new PendingHit(tick, RedCore, 1, 50, canBeBlocked: false, status: new HitStatus(StatusKind.Slow, 1_000, 30))));
            battle.Until(5);
            Assert.Empty(battle.Hits);
            Assert.Empty(hero.Statuses);
            battle.Until(7);
            Assert.Equal(new[] { (SimEventKind.ShieldDamaged, 30), (SimEventKind.Damage, 20), (SimEventKind.Damage, 50) }, battle.Hits.Select(h => (h.Kind, h.Amount)));

            // Who died is in the list once, with who did it. The rank adds HP, also to what an execute compares with.
            hero.Hp = 60;
            battle.Units.At(8, t =>
            {
                t.Hits.Add(new PendingHit(8, RedCore, 1, 60, canBeBlocked: false));
                t.Hits.Add(new PendingHit(9, 4, 1, 60));
            });
            battle.Until(9);
            var death = Assert.Single(battle.Deaths);
            Assert.Equal((1, UnitKind.Hero, (Team?)Team.Blue, RedCore), (death.VictimId, death.Kind, death.Team, death.KillerId));
            Assert.Equal((1_440, 1_200), (Ranked(6).MaxHp, Ranked(0).MaxHp));
            foreach (var (left, dies) in new[] { (215, true), (216, false) }) // 15% of 1440 is 216
            {
                var one = new UnitBattle().Place(0, 0, 0);
                (one.World.Heroes[0].Rank, one.World.Heroes[0].Hp) = (6, left + 10);
                one.Units.At(1, t => t.Hits.Add(new PendingHit(8, 4, 1, 10, executeBelowBp: 1_500)));
                one.Until(2);
                Assert.Equal(dies ? 1 : 0, one.Deaths.Count);
            }

            static HeroState Ranked(int rank)
            {
                var ranked = TestWorlds.New().Heroes[0];
                ranked.Rank = rank;
                return ranked;
            }
        }

        private static void A_bolt_hits_whoever_is_there()
        {
            foreach (int seat in new[] { 0, 3 })
            {
                var battle = new UnitBattle().Place(seat, 3_000, 0);
                int minion = battle.Minion(Team.Red, 1_500, 0);
                battle.Units.At(1, tick => battle.World.FireShot(WestEmber, 1, null, new ShotDef(0, 20, 1_000, 6_000, 12_000, false, 0), default, Direction.From(new Vec2(1, 0))));
                battle.Until(30);
                Assert.Equal((SimEventKind.Damage, seat + 1, 20), battle.Hits.Select(h => (h.Kind, h.Target, h.Amount)).Single());
                Assert.Equal(360, battle.HpOf(minion));
            }
        }
    }
}
