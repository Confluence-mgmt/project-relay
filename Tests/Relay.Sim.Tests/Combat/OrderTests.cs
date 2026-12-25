using Relay.Sim;
using Relay.Sim.Tests.Loop;
using Relay.Sim.Tests.Movement;
using Relay.Sim.Tests.World;
using static Relay.Sim.Tests.World.TestField;

namespace Relay.Sim.Tests.Combat
{
    /// <summary>
    /// T-104, SPEC section 04: attack-move, hold, and an idle hero who defends himself. The fighters have a reach of 2 m, 100 damage and 1200 HP,
    /// so twelve blows kill, and minions fall earlier.
    /// </summary>
    public class OrderTests
    {
        private static readonly Vec2 End = new Vec2(20_000, 0);

        /// <summary>On open ground, everybody but the ones a test puts somewhere far away. No unit is near the middle.</summary>
        private static UnitBattle Battle(HeroDef? hero = null)
        {
            var battle = new UnitBattle(hero: hero);
            for (int seat = 0; seat < 6; seat++) battle.Place(seat, (seat < 3 ? -1 : 1) * (55_000 + 1_500 * (seat % 3)), -10_000);
            return battle.Place(0, 0, 0);
        }

        /// <summary>Open ground around the brush that reaches from 17.5 to 20.5 m to the north, and from 18 to 12 m to the west.</summary>
        private static MapMatch AtTheBrush()
        {
            var grid = new NavGrid(new Vec2(-30_000, 0), 160, 120, Enumerable.Repeat(true, 160 * 120).ToArray(), Grids.HeroRadius);
            var world = TestWorlds.New();
            foreach (var hero in world.Heroes) hero.Position = new Vec2(-29_000 + 1_100 * hero.Seat, 1_000);
            return new MapMatch(new MatchMap(RealMap.Sight, new[] { grid }), grid, world);
        }

        private static UnitBattle March(UnitBattle battle, Vec2 to) => battle.Send(0, Verb.AttackMove, x: to.X, y: to.Y);

        private static int[] Struck(UnitBattle battle, int by = 1) => battle.Events.Where(e => e.Kind == SimEventKind.AttackStarted && e.SourceId == by).Select(e => e.TargetId).ToArray();

        [Fact]
        public void Attack_move()
        {
            // A minion on the way, a red hero behind it, and one of his own beside him. He kills the first two and arrives.
            var battle = Battle().Place(1, 1_500, 900).Place(3, 13_000, 1_000);
            int minion = battle.Minion(Team.Red, 6_000, 500);
            battle.World.Heroes[3].Hp = 250;
            March(battle, End).Until(1);
            HeroState hero = battle.World.Heroes[0];
            Assert.Equal((OrderKind.AttackMove, EntityIds.None, (Vec2?)End, (Vec2?)End), (hero.Order, hero.OrderTargetId, hero.MoveGoal, hero.March?.Goal));
            battle.Until(600);
            int[] struck = Struck(battle);
            Assert.Equal(new[] { minion, 4 }, struck.Distinct());
            Assert.Equal(3, struck.Count(id => id == 4));
            Assert.Equal((0, 0, End, OrderKind.None, false), (battle.HpOf(minion), battle.World.Heroes[3].Hp, hero.Position, hero.Order, hero.March.HasValue));

            // Without anybody it is the walk of a click, to the tick.
            var alone = March(Battle(), new Vec2(9_000, 4_000));
            var walk = Battle().Send(0, Verb.Move, x: 9_000, y: 4_000);
            for (int tick = 1; tick < 120; tick++) Assert.Equal(walk.Until(tick).World.Heroes[0].Position, alone.Until(tick).World.Heroes[0].Position);

            // Any other order ends it.
            foreach (var verb in new[] { Verb.Move, Verb.Stop, Verb.Hold })
            {
                battle = March(Battle(), End);
                battle.Minion(Team.Red, 6_000, 0);
                Assert.Null(battle.Until(20).Send(0, verb, x: 500).Until(21).World.Heroes[0].March);
                Assert.Empty(Struck(battle.Until(200)));
            }
        }

        /// <summary>The click picks whoever is within 2 m of it, also a camp that sleeps, and past others. Then it goes on from there.</summary>
        [Fact]
        public void The_click_picks()
        {
            var battle = Battle();
            int near = battle.Minion(Team.Red, 3_000, 1_500), far = battle.Minion(Team.Red, 9_000, 1_900), farther = battle.Minion(Team.Red, 9_000, -1_950);
            March(battle, new Vec2(9_000, 0)).Until(1);
            Assert.Equal((OrderKind.Attack, far), (battle.World.Heroes[0].Order, battle.World.Heroes[0].OrderTargetId));
            Assert.Equal(new[] { far, farther }, Struck(battle.Until(900)).Distinct().Take(2));
            Assert.True(battle.HpOf(near) > 0 || Struck(battle).Last() == near);

            // Just too far from the click: the one on the way counts.
            battle = Battle();
            near = battle.Minion(Team.Red, 3_500, 0);
            battle.Minion(Team.Red, 9_000, 2_001);
            March(battle, new Vec2(9_000, 0)).Until(1);
            Assert.Equal((OrderKind.AttackMove, near), (battle.World.Heroes[0].Order, battle.World.Heroes[0].OrderTargetId));

            // West's Fang sleeps at -27 m, 13 m. Whoever walks past does not wake it.
            battle = Battle().Until(301).Place(0, -27_000, 8_000);
            Assert.Empty(Struck(March(battle, new Vec2(-22_000, 13_000)).Until(500)));
            Assert.Equal(new Vec2(-22_000, 13_000), battle.World.Heroes[0].Position);
            Assert.Equal(WestFang, Struck(March(battle, new Vec2(-26_000, 13_000)).Until(700)).First());

            // On equal ways the hero comes before the minion.
            battle = Battle().Place(3, 3_000, 1_000);
            battle.Minion(Team.Red, 3_000, -1_000);
            Assert.Equal(4, March(battle, End).Until(1).World.Heroes[0].OrderTargetId);
        }

        /// <summary>Whoever gets away is let go: he runs after nobody, neither far nor to where he was last seen. And he never knows more than his team sees.</summary>
        [Fact]
        public void He_does_not_run_after_him()
        {
            var battle = Battle().Place(3, 2_500, 0).Send(3, Verb.Move, x: 2_500, y: -25_000);
            HeroState hero = March(battle, End).World.Heroes[0];
            int lowest = 0;
            for (int tick = 1; tick < 400; tick++) lowest = Math.Min(lowest, battle.Until(tick).World.Heroes[0].Position.Y);
            Assert.InRange(lowest, -5_000, 0);
            Assert.Equal((End, OrderKind.None), (hero.Position, hero.Order));

            // Out of sight in the middle of the blow: the blow goes on, and then the walk does, wherever he is by now and whether he lives.
            string[] Trace(Vec2 hidesAt, bool dies)
            {
                var match = new MapMatch().Place(0, 0, 0).Place(3, 1_800, 0).Order(0, Verb.AttackMove, 8_000).Steps(3);
                Assert.Equal(4, match[0].Windup!.Value.TargetId);
                match[3].Position = hidesAt;
                var trace = new List<string>();
                for (int i = 0; i < 120; i++)
                {
                    if (dies && i == 1) match[3].Hp = 0;
                    match.Step();
                    trace.Add($"{match[0].Position} {match[0].Order} {match[0].Windup.HasValue} {match[0].MoveGoal} {match[0].Facing.X}");
                }
                Assert.Contains(match.Events, e => e.Kind == SimEventKind.Miss && e.SourceId == 1);
                Assert.DoesNotContain(match.Events, e => e.Kind == SimEventKind.AttackCancelled);
                Assert.Equal(new Vec2(8_000, 0), match[0].Position);
                return trace.ToArray();
            }
            var quiet = Trace(new Vec2(60_000, 5_000), false);
            Assert.Equal(quiet, Trace(new Vec2(0, -26_000), false));
            Assert.Equal(quiet, Trace(new Vec2(0, -26_000), true));

            // Someone in brush is nobody. It reaches from 17.5 to 20.5 m to the north, and from 18 to 12 m to the west.
            var hidden = AtTheBrush().Place(0, -15_000, 13_500).Place(3, -15_000, 19_000).Order(0, Verb.AttackMove, -15_000, 16_500);
            Assert.DoesNotContain(hidden.Steps(30).Events, e => e.Kind == SimEventKind.AttackStarted);
        }

        /// <summary>The one that the click picked leads him away no further than anyone on the way: 4 m from the line, and one more. A right click would follow.</summary>
        [Theory]
        [InlineData(0)]
        [InlineData(-1_900)]
        public void Nor_after_the_one_he_picked(int clickY)
        {
            var battle = Battle().Place(3, 6_000, 0).Send(3, Verb.Move, x: 6_000, y: 28_000);
            HeroState hero = March(battle, new Vec2(6_000, clickY)).Until(1).World.Heroes[0];
            Assert.Equal((OrderKind.Attack, 4), (hero.Order, hero.OrderTargetId));
            int highest = 0;
            for (int tick = 2; tick < 600; tick++) highest = Math.Max(highest, battle.Until(tick).World.Heroes[0].Position.Y);
            Assert.InRange(highest, 1, 5_000);
            Assert.Equal((new Vec2(6_000, clickY), OrderKind.None, false), (hero.Position, hero.Order, hero.March.HasValue));

            // From far away he goes for him all the same, and past others.
            battle = Battle().Place(3, 25_000, 1_500).Place(1, 25_000, 8_000); // his friend sees him
            battle.Minion(Team.Red, 3_000, 0);
            Assert.Equal(4, Struck(March(battle, new Vec2(25_000, 0)).Until(400)).First());

            // Not behind the gate either to which he runs.
            battle = Battle().Place(0, 34_000, 20_000).Place(3, 38_000, 22_000);
            March(battle, new Vec2(38_000, 21_000)).Until(5).Send(3, Verb.Move, x: 47_000, y: 26_000);
            March way = battle.World.Heroes[0].March!.Value;
            for (int tick = 6; tick < 300; tick++) Assert.True(way.IsNear(battle.Until(tick).World.Heroes[0].Position, 5_000));
            Assert.Equal(new Vec2(38_000, 21_000), battle.World.Heroes[0].Position);
        }

        /// <summary>A click while he cannot act picks as soon as he can. Until then it knows nobody, and another order takes it back.</summary>
        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public void The_click_waits_until_he_is_free(bool isStunned)
        {
            UnitBattle Held()
            {
                // Hero 5 is nearer and on the way. The click is on hero 4.
                var held = Battle().Place(3, 9_000, 0).Place(4, 3_500, 500);
                if (isStunned) held.World.Heroes[0].Statuses = new[] { new Status(StatusKind.Stun, 5, 0, 10) };
                else held.Send(0, Verb.CastR, x: -1_000).Until(3);
                return March(held, new Vec2(9_000, 0));
            }
            var battle = Held();
            battle.Until(battle.World.Tick + 1);
            HeroState hero = battle.World.Heroes[0];
            Assert.Equal((OrderKind.AttackMove, EntityIds.None, true), (hero.Order, hero.OrderTargetId, hero.March!.Value.MayPick));
            Assert.Equal(4, Struck(battle.Until(300)).First());

            // The one he clicked on has gone meanwhile: then he takes the one on the way, and never looks at the click again.
            battle = Held();
            battle.Until(battle.World.Tick + 1).Place(3, 55_000, -10_000);
            for (hero = battle.World.Heroes[0]; hero.OrderTargetId == EntityIds.None; battle.Until(battle.World.Tick + 1)) Assert.InRange(battle.World.Tick, 0, 200);
            Assert.Equal((OrderKind.AttackMove, 5, false), (hero.Order, hero.OrderTargetId, hero.March!.Value.MayPick));

            battle = Held();
            Assert.Empty(Struck(battle.Until(battle.World.Tick + 1).Send(0, Verb.Move, x: 100).Until(200)));
        }

        /// <summary>Whoever clicks again and again does not take his own blow away, and the pace of his blows stays.</summary>
        [Fact]
        public void Clicking_again_keeps_the_blow()
        {
            var battle = Battle().Place(3, 1_500, 0);
            for (int tick = 0; tick < 91; tick++) March(battle, End).Until(tick + 1);
            Assert.DoesNotContain(battle.Events, e => e.Kind == SimEventKind.AttackCancelled);
            Assert.Equal(new[] { 6, 36, 66 }, battle.Hits.Where(h => h.Target == 4).Select(h => h.Tick));

            // Also when somebody else has come nearer meanwhile.
            battle = Battle().Place(3, 1_500, 0);
            March(battle, End).Until(3).Place(4, -1_100, 0);
            Assert.Equal(4, March(battle, End).Until(4).World.Heroes[0].OrderTargetId);
            Assert.DoesNotContain(battle.Events, e => e.Kind == SimEventKind.AttackCancelled);

            // Hold ends it as every other order does, and begins anew.
            battle = Battle().Place(3, 1_500, 0);
            Assert.Null(March(battle, End).Until(3).Send(0, Verb.Hold).Until(4).World.Heroes[0].Windup);
            Assert.Equal(4, battle.Until(5).World.Heroes[0].Windup!.Value.TargetId);

            // Whoever is on hold already is told nothing new, however often. The pace is that of holding once.
            int[] Holding(int every)
            {
                battle = Battle().Place(3, 1_500, 0);
                for (int tick = 0; tick < 91; tick++) (tick % every == 0 ? battle.Send(0, Verb.Hold) : battle).Until(tick + 1);
                Assert.DoesNotContain(battle.Events, e => e.Kind == SimEventKind.AttackCancelled);
                return battle.Hits.Where(h => h.Target == 4).Select(h => h.Tick).ToArray();
            }
            Assert.Equal(new[] { 6, 36, 66 }, Holding(1_000));
            foreach (int every in new[] { 1, 2, 5, 7 }) Assert.Equal(new[] { 6, 36, 66 }, Holding(every));

            // A click on somebody else does.
            battle = Battle().Place(3, 1_500, 0).Place(4, 0, 6_000);
            March(battle, End).Until(3);
            Assert.Equal(5, March(battle, new Vec2(0, 6_500)).Until(4).World.Heroes[0].OrderTargetId);
            Assert.Contains(battle.Events, e => e.Kind == SimEventKind.AttackCancelled);
        }

        /// <summary>A gate is on the way like anyone else, but not a core that nothing hurts yet.</summary>
        [Fact]
        public void Gates_and_cores()
        {
            Assert.Equal(RedUpperGate, Struck(March(Battle().Place(0, 38_000, 26_000), new Vec2(44_000, 26_000)).Until(200)).First());
            var battle = March(Battle().Until(2).Place(0, 55_000, 0), new Vec2(60_000, 0)).Until(300);
            Assert.Empty(Struck(battle));
            Assert.Equal(OrderKind.None, battle.World.Heroes[0].Order);
        }

        /// <summary>
        /// Idle beside an enemy he hits him, on hold too, and never takes a step for it. Stop ends it until the next order. Only for whoever wants it.
        /// </summary>
        [Fact]
        public void Idle_hits_back()
        {
            UnitBattle Beside(bool wantsIt = true, int x = 1_500)
            {
                var beside = Battle().Place(3, x, 0);
                return wantsIt ? beside.Send(0, Verb.HitBack, 1) : beside;
            }

            Assert.Empty(Struck(Beside(wantsIt: false).Until(90)));
            var battle = Beside().Until(91);
            Assert.Equal(new[] { 6, 36, 66 }, battle.Hits.Where(h => h.Target == 4).Select(h => h.Tick));
            Assert.Equal((OrderKind.None, 4, new Vec2(0, 0)), (battle.World.Heroes[0].Order, battle.World.Heroes[0].OrderTargetId, battle.World.Heroes[0].Position));

            // He may turn it off again, and what is no yes or no does not count as an order either.
            Assert.Single(Struck(Beside().Until(20).Place(3, 5_000, 0).Send(0, Verb.HitBack, 0).Until(40).Place(3, 1_500, 0).Until(90)));

            // Stop, and what comes after it. A skill is no order.
            battle = Beside().Until(3).Send(0, Verb.Stop).Until(90);
            Assert.Equal((SimEventKind.AttackCancelled, 1), (battle.Events.Last(e => e.SourceId == 1).Kind, Struck(battle).Length));
            Assert.Single(Struck(battle.Send(0, Verb.CastW, x: 1_000).Until(200)));
            Assert.True(Struck(battle.Send(0, Verb.Move, x: 300).Until(300)).Length > 1);

            // Hold: with or without the setting. On a minion as well. He stays where he is when they go.
            foreach (bool wantsIt in new[] { false, true })
            {
                battle = Beside(wantsIt).Send(0, Verb.Hold).Until(60);
                Assert.Equal((2, OrderKind.Hold), (Struck(battle).Length, battle.World.Heroes[0].Order));
                battle.Send(3, Verb.Move, x: 9_000).Until(200);
                Assert.Equal((new Vec2(0, 0), OrderKind.Hold, EntityIds.None), (battle.World.Heroes[0].Position, battle.World.Heroes[0].Order, battle.World.Heroes[0].OrderTargetId));
                int minion = battle.Minion(Team.Red, 1_000, 0);
                Assert.Equal(minion, Struck(battle.Until(260)).Last());
            }

            // The same without an order. And whoever is out of reach is nobody.
            battle = Beside().Until(20).Send(3, Verb.Move, x: 9_000).Until(200);
            Assert.Equal((new Vec2(0, 0), EntityIds.None), (battle.World.Heroes[0].Position, battle.World.Heroes[0].OrderTargetId));
            Assert.Empty(Struck(Beside(x: 2_001).Until(90)));

            // Not even one step when he walks out of the blow.
            foreach (bool holds in new[] { false, true })
            {
                battle = Beside(x: 1_900);
                if (holds) battle.Send(0, Verb.Hold);
                battle.Until(2).Send(3, Verb.Move, x: 9_000);
                Assert.True(battle.World.Heroes[0].Windup.HasValue);
                for (int tick = 3; tick < 40; tick++) Assert.Equal(new Vec2(0, 0), battle.Until(tick).World.Heroes[0].Position);
                Assert.Contains(battle.Events, e => e.Kind == SimEventKind.Miss && e.SourceId == 1);
            }

            // When his target is dead he takes the next one, and also when he has arrived.
            battle = Beside().Place(4, 0, 1_800);
            battle.World.Heroes[3].Hp = 100;
            Assert.Equal(new[] { 4, 5 }, Struck(battle.Send(0, Verb.AttackTarget, 4).Until(100)).Distinct());
            battle = Beside(x: 5_000).Send(0, Verb.Move, x: 4_000);
            Assert.Equal(4, Struck(battle.Until(200)).First());
            Assert.Equal(new Vec2(4_000, 0), battle.World.Heroes[0].Position);
        }

        /// <summary>Nothing is pulled by accident: no unit that has not hit him, no gate, no minions around their hero, and nobody learns that he stands in brush.</summary>
        [Fact]
        public void Idle_pulls_nothing()
        {
            UnitBattle Wanting() => Battle().Send(0, Verb.HitBack, 1);

            // A minion beside him, until it hits him. Two seconds later that is forgotten.
            var battle = Wanting();
            int minion = battle.Minion(Team.Red, 1_200, 0, UnitKind.MeleeMinion);
            Assert.Empty(Struck(battle.Until(60)));
            battle.Units.At(60, tick => tick.Hits.Add(new PendingHit(99, minion, 1, 5)));
            Assert.Equal(new[] { minion }, Struck(battle.Until(64)));
            battle = Wanting();
            minion = battle.Minion(Team.Red, 5_000, 0, UnitKind.MeleeMinion);
            battle.Units.At(60, tick => tick.Hits.Add(new PendingHit(99, minion, 1, 5)));
            battle.Until(60 + Targets.RememberTicks + 1).World.Minions[0].Place = new Vec2(1_200, 0);
            Assert.Empty(Struck(battle.Until(200)));

            // A hero among his minions, until he hits him.
            battle = Wanting().Place(3, 1_500, 0);
            battle.Minion(Team.Red, 5_000, 0);
            Assert.Empty(Struck(battle.Until(60)));
            battle.Units.At(60, tick => tick.Hits.Add(new PendingHit(99, 4, 1, 5)));
            Assert.Equal(new[] { 4 }, Struck(battle.Until(64)));

            // Minions that his team does not see count for nothing, or his standing still would tell of them. The brush reaches from 17.5 to 20.5 m to the north.
            string[] NearTheBrush(int? minionX, int minionY)
            {
                var near = new UnitBattle(RealMap.Map).Send(0, Verb.HitBack, 1).Place(0, -15_000, 14_200).Place(3, -15_000, 15_700);
                if (minionX is int x)
                {
                    near.Minion(Team.Red, x, minionY);
                    near.World.TryFind(near.World.Minions[0].Id, out UnitInfo it);
                    Assert.Equal(minionY < 17_000, TeamSight.Sees(near.World, RealMap.Map.Sight, Team.Blue, it));
                }
                return near.Until(90).Events.Where(e => e.SourceId == 1 || e.TargetId == 1).Select(e => $"{e.Tick} {e.Kind} {e.TargetId}").ToArray();
            }
            var nobody = NearTheBrush(null, 0);
            Assert.NotEmpty(nobody);
            Assert.Equal(nobody, NearTheBrush(-15_000, 19_000));
            Assert.Empty(NearTheBrush(-12_000, 15_700));

            // Where the gate reaches, not even then. Nor does he hit the gate.
            battle = Wanting().Place(0, 42_000, 26_000).Place(3, 42_000, 24_500);
            battle.Units.At(60, tick => tick.Hits.Add(new PendingHit(99, 4, 1, 5)));
            battle.Units.At(61, tick => tick.Hits.Add(new PendingHit(99, RedUpperGate, 1, 5)));
            Assert.Empty(Struck(battle.Until(120)));

            // In brush he keeps still, until he is hit.
            var match = AtTheBrush().Place(0, -15_000, 18_000).Place(3, -15_000, 16_600).Order(0, Verb.HitBack, target: 1).Steps(60);
            Assert.Empty(match.Events);
            match.Order(3, Verb.AttackTarget, target: 1).Steps(20);
            Assert.Contains(match.Events, e => e.Kind == SimEventKind.AttackStarted && e.SourceId == 1);

            // On his way home he only stands.
            battle = Wanting().Until(1).Send(0, Verb.Recall).Until(10).Place(3, 1_500, 0).Until(100);
            Assert.Empty(Struck(battle));
            Assert.NotNull(battle.World.Heroes[0].RecallStartTick);
        }

        /// <summary>Whoever claims the Smith does nothing else, on whichever tick of it.</summary>
        [Fact]
        public void Idle_does_not_break_the_claim()
        {
            var match = new Smith.SmithMatch(4_499);
            foreach (int id in new[] { 2, 3, 4, 5, 6 }) match.Put(id, id < 4 ? -30_000 : 30_000, 1_500 * id);
            match.Put(1, 0, 5_000).Until(4_640).Send(1, Verb.CastW, y: 1).Until(5_120).Put(1, 0, 5_000).Send(1, Verb.CastW, y: 1).Until(5_250);
            Assert.True(match.Smith.IsKneeling);
            match.Send(1, Verb.HitBack, target: 1).Put(1, 0, 2_000).Send(1, SmithOrderKind.Claim).Put(4, 1_400, 2_000).Until(5_290);
            Assert.NotEmpty(match.Smith.Claims);
            Assert.DoesNotContain(match.Events, e => e.Kind == SimEventKind.AttackStarted && e.SourceId == 1);
            Assert.Contains(match.Send(1, SmithOrderKind.LetGo).Until(5_300).Events, e => e.Kind == SimEventKind.AttackStarted && e.SourceId == 1);
        }

        /// <summary>Nor the F that he pressed a moment before the Smith knelt. It waits, and so does he.</summary>
        [Fact]
        public void Idle_does_not_break_an_F_that_waits()
        {
            var match = new Smith.SmithMatch(4_499).Put(1, 0, 5_000).Until(4_640).Send(1, Verb.CastW, y: 1).Until(4_700).Put(1, 0, 2_000);
            match[1].Abilities[1] = new AbilityState(1, 0, 0);
            match.Until(4_880).Send(1, Verb.CastW, y: 1).Send(4, Verb.HitBack, target: 1).Until(4_887).Put(4, 2_500, 0).Put(2, 3_000, 1_000);
            match.Send(4, SmithOrderKind.Claim).Step();
            Assert.NotNull(match[4].WaitingClaim);
            match.Until(4_893);
            Assert.DoesNotContain(match.Events, e => e.Kind == SimEventKind.AttackStarted && e.SourceId == 4);
            Assert.Contains(match.Smith.Claims, c => c.HeroId == 4);
        }

        /// <summary>The setting and the attack-move are in the recording, or a replay would go its own way.</summary>
        [Fact]
        public void The_replay_knows_them()
        {
            var recorder = new ReplayRecorder(new Simulation(3, Enumerable.Range(0, 6).Select(_ => TestWorlds.Fighter()).ToArray()), "rules");
            for (int tick = 0; tick < 900; tick++)
                recorder.Step(tick == 3 ? Enumerable.Range(0, 6).Select(seat => new StampedCommand(3, new Command(seat, 1, 0, Verb.HitBack, 1, 0, 0))).ToArray()
                    : tick == 5 ? Enumerable.Range(0, 6).Select(seat => new StampedCommand(5, new Command(seat, 2, 0, Verb.AttackMove, 0, 200 * seat, 0))).ToArray()
                    : Array.Empty<StampedCommand>());
            var replay = recorder.ToReplay();
            Assert.Equal(12, replay.Commands.Count);
            var verdict = ReplayVerifier.Verify(replay, "rules");
            Assert.True(verdict.Outcome == ReplayOutcome.Match, verdict.Message);
        }

        /// <summary>
        /// Random play in which one attack in three is an attack-move and everybody hits back: east and west swapped it is the same match, and played again too.
        /// </summary>
        [Fact]
        public void Random_play_stays_mirrored()
        {
            int marches = 0, own = 0;
            for (ulong seed = 1; seed <= 6; seed++)
            {
                const int ticks = 2_000;
                var script = CommandScript.RandomWithCasts(seed, ticks, 0, 1, 2, 3, 4, 5).Select(arrived => (IReadOnlyList<StampedCommand>)arrived.Select(Changed).ToList()).ToList();
                var swapped = CommandScript.Mirrored(script);
                Simulation match = new(seed, Fighters()), mirror = new(seed, Fighters()), again = new(seed, Fighters());
                for (int i = 0; i < ticks; i++)
                {
                    var tick = match.Step(script[i]);
                    Assert.Equal(SimulationTests.Outcomes(tick, id => id), SimulationTests.Outcomes(mirror.Step(swapped[i]), CommandScript.MirroredId));
                    SimulationTests.AssertMirrored(match.World, mirror.World);
                    again.Step(script[i]);
                    marches += match.World.Heroes.Count(h => h.Order == OrderKind.AttackMove && h.Windup.HasValue);
                    own += match.World.Heroes.Count(h => h.Order == OrderKind.None && h.Windup.HasValue);
                }
                Assert.Equal(TestWorlds.Checksum(match.World), TestWorlds.Checksum(again.World));
            }
            Assert.True(marches > 100 && own > 100, $"{marches} {own}");

            static HeroDef[] Fighters() => Enumerable.Range(0, 6).Select(_ => TestWorlds.Fighter()).ToArray();

            static StampedCommand Changed(StampedCommand stamped)
            {
                Command c = stamped.Command;
                if (c.Sequence == 1) return With(Verb.HitBack, 1, 0, 0);
                if (c.Verb != Verb.AttackTarget || c.Sequence % 3 != 0) return stamped;
                return With(Verb.AttackMove, EntityIds.None, c.Sequence * 577 % 6_000 - 3_000, c.Sequence * 811 % 6_000 - 3_000);

                StampedCommand With(Verb verb, int target, int x, int y) => new StampedCommand(stamped.AcceptedTick, new Command(c.Seat, c.Sequence, c.ClientTick, verb, target, x, y));
            }
        }
    }
}
