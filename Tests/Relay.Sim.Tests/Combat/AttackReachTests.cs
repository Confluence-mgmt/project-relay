using Relay.Sim;
using Relay.Sim.Tests.Heroes.Jinwoo;
using Relay.Sim.Tests.Movement;
using Relay.Sim.Tests.World;
using static Relay.Sim.Tests.World.TestField;

namespace Relay.Sim.Tests.Combat
{
    /// <summary>
    /// Who is caught in reach is hit, even if he walks on. As in League and Dota: only a target that gets much too far away escapes a blow
    /// that has begun. The attacker steps after him, and the blow of a hero on a hero lands up to 440 mm past the reach. Everything else keeps the 250 mm of SPEC section 11,
    /// and stands still.
    /// </summary>
    public class AttackReachTests
    {
        private static readonly HeroDef[] Everyone = { JinwooKit.Practice, BraumKit.Hero, KiteKit.Practice, VexKit.Practice };
        private static readonly Vec2 FarAway = new Vec2(12_000, 0);

        [Fact]
        public void Nobody_walks_out_of_a_fist()
        {
            // From the very end of the reach, walking straight away from the tick of the press on.
            int furthest = 0;
            foreach (var hero in Everyone)
                foreach (var enemy in Everyone)
                {
                    var match = new PracticeMatch(hero, enemy, new Vec2(hero.Basic.RangeMm, 0));
                    match.At(0, Verb.AttackTarget, target: 4).At(0, Verb.Move, FarAway.X, seat: 3).Until(25);
                    Assert.Equal(new[] { 0 }, match.TicksOf(SimEventKind.AttackStarted));
                    Assert.Equal(StatFormulas.Damage(hero.Basic.Damage, HitKind.Physical, hero.Stats!.At(1), enemy.Stats!.At(1)), Assert.Single(match.LossesOf(match.Enemy)).Amount);
                    Assert.True(match.Enemy.Position.X > hero.Basic.RangeMm + 1_000);
                    if (hero.Basic.ProjectileSpeedMmPerSec > 0) continue;

                    // Where the two are on the tick of the blow: near enough that it looks like one.
                    var blow = new PracticeMatch(hero, enemy, new Vec2(hero.Basic.RangeMm, 0));
                    blow.At(0, Verb.AttackTarget, target: 4).At(0, Verb.Move, FarAway.X, seat: 3).Until(hero.Basic.WindupTicks + 1);
                    furthest = Math.Max(furthest, blow.Enemy.Position.X - blow.Hero.Position.X - hero.Basic.RangeMm);
                }
            // Not more than is needed: a new hero who is faster or strikes later shows up here and as WalksOutOfIt in the matrix.
            Assert.Equal(433, furthest); // Vex, who runs from Braum
            Assert.InRange(CombatStage.HeroReleaseGraceMm, furthest, furthest + 49);
        }

        [Fact]
        public void Nobody_walks_out_of_a_fist_from_anywhere_in_reach()
        {
            // The attacker steps only while the other one is out of reach. So how far behind he is at the end depends on where it began, and not only on the very end of the reach.
            foreach (var hero in Everyone.Where(h => h.Basic.ProjectileSpeedMmPerSec == 0))
                foreach (var enemy in Everyone)
                    for (int distance = 1_000; distance <= hero.Basic.RangeMm; distance += 20)
                    {
                        var match = new PracticeMatch(hero, enemy, new Vec2(distance, 0)).At(0, Verb.AttackTarget, target: 4).At(0, Verb.Move, FarAway.X, seat: 3).Until(hero.Basic.WindupTicks + 1);
                        Assert.True(match.LossesOf(match.Enemy).Length == 1, $"{hero.Stats!.Name} on {enemy.Stats!.Name} from {distance}");
                    }
        }

        [Fact]
        public void Just_past_the_reach_and_no_further()
        {
            // He is held by his feet, so there is no step in it.
            foreach (var hero in new[] { JinwooKit.Practice, BraumKit.Hero })
                foreach (var (past, lands) in new[] { (440, true), (441, false) })
                {
                    var match = new PracticeMatch(hero, KiteKit.Practice, new Vec2(1_500, 0)).At(0, Verb.AttackTarget, target: 4).Until(hero.Basic.WindupTicks);
                    match.Hero.Statuses = new[] { new Status(StatusKind.Root, 4, 0, 100) };
                    match.Enemy.Position = new Vec2(hero.Basic.RangeMm + past, 0);
                    match.Until(hero.Basic.WindupTicks + 1);
                    Assert.Equal(new Vec2(0, 0), match.Hero.Position);
                    Assert.Equal(new[] { hero.Basic.WindupTicks }, match.TicksOf(lands ? SimEventKind.Damage : SimEventKind.Miss));
                    Assert.Equal(hero.Basic.PeriodTicks, match.Hero.AttackReadyTick); // spent either way
                }
        }

        [Fact]
        public void He_steps_only_when_he_has_to()
        {
            // In reach he stands, and so does an archer whose target walks away.
            var near = new PracticeMatch(BraumKit.Hero, KiteKit.Practice, new Vec2(1_500, 0)).At(0, Verb.AttackTarget, target: 4).Until(10);
            Assert.Equal(new Vec2(0, 0), near.Hero.Position);
            var archer = new PracticeMatch(KiteKit.Practice, BraumKit.Hero, new Vec2(7_000, 0)).At(0, Verb.AttackTarget, target: 4).At(0, Verb.Move, FarAway.X, seat: 3).Until(6);
            Assert.Equal(new Vec2(0, 0), archer.Hero.Position);

            // Stop, Hold and a walk elsewhere end the blow and the step with it, on the tick on which they arrive.
            foreach (var verb in new[] { Verb.Stop, Verb.Hold, Verb.Move })
            {
                var match = new PracticeMatch(BraumKit.Hero, KiteKit.Practice, new Vec2(2_200, 0)).At(0, Verb.AttackTarget, target: 4).At(0, Verb.Move, FarAway.X, seat: 3).Until(4);
                Vec2 there = match.Hero.Position;
                Assert.InRange(there.X, 300, 600);
                match.At(4, verb, there.X, 9_000).Until(12);
                Assert.Equal(there.X, match.Hero.Position.X, 40.0);
                Assert.Equal(verb == Verb.Move, match.Hero.Position != there);
                Assert.Equal(new[] { 4 }, match.TicksOf(SimEventKind.AttackCancelled));
                Assert.Empty(match.LossesOf(match.Enemy));
            }

            // After a minion or a camp he does not step.
            var lane = new UnitBattle().Place(0, 0, 0);
            int minion = lane.Minion(Team.Red, 2_000, 0);
            lane.Send(0, Verb.AttackTarget, minion).Until(3).World.Minions[0].Place = new Vec2(4_000, 0);
            Assert.Equal(new Vec2(0, 0), lane.Until(7).World.Heroes[0].Position);
        }

        [Fact]
        public void A_step_pushes_nobody()
        {
            // Someone stands in his way, a friend or a foe, and he can come no nearer. He stops in front of him, and nobody is moved.
            foreach (int other in new[] { 1, 4 })
                foreach (var place in new[] { new Vec2(1_000, 0), new Vec2(1_100, 0), new Vec2(1_200, 0), new Vec2(1_150, 400) })
                {
                    var match = new PracticeMatch(BraumKit.Hero, KiteKit.Practice, new Vec2(2_200, 0));
                    match.World.Heroes[other].Position = place;
                    match.At(0, Verb.AttackTarget, target: 4).At(0, Verb.Move, FarAway.X, seat: 3).Until(10);
                    Assert.Equal(new[] { 0 }, match.TicksOf(SimEventKind.AttackStarted));
                    Assert.Equal(place, match.World.Heroes[other].Position);
                    Assert.True((match.Hero.Position - place).LengthSquared >= 1_000 * 1_000);
                }
        }

        [Fact]
        public void Away_from_someone_he_touches()
        {
            // A friend is pressed against his back. That holds nobody.
            var match = new PracticeMatch(BraumKit.Hero, KiteKit.Practice, new Vec2(2_200, 0)).At(0, Verb.AttackTarget, target: 4).At(0, Verb.Move, FarAway.X, seat: 3).Until(4);
            Vec2 before = match.Hero.Position;
            match.World.Heroes[1].Position = before - new Vec2(800, 0);
            Assert.True(match.Until(5).Hero.Position.X - before.X >= 166, $"from {before} to {match.Hero.Position}");
        }

        /// <summary>
        /// He steps after a foe while a friend charges into that foe or comes down from a dash right beside him, on every tick of the windup and from all sides. Whoever
        /// comes down has his place first (ruling R69), then the step is a walk like any other. Nobody jumps, nobody stays in anyone, and the blow lands.
        /// </summary>
        [Fact]
        public void A_step_and_a_landing_at_the_same_foe()
        {
            int together = 0, blows = 0;
            foreach (var friend in new[] { BraumKit.Hero, JinwooKit.Practice })
                foreach (int beside in new[] { -1_500, -1_100, -600, 0, 600, 1_100, 1_500 })
                    foreach (int behind in new[] { -1_000, 0, 1_200, 2_400 })
                        foreach (int presses in Enumerable.Range(0, 14))
                        {
                            var match = new MapMatch(world: new WorldState(1, new[] { BraumKit.Hero, friend, friend, KiteKit.Practice, KiteKit.Practice, KiteKit.Practice }));
                            match.Place(0, 0, 0).Place(1, behind - 1_500, beside).Place(3, 2_200, 0).Steps(1);
                            match.Place(0, 0, 0).Place(3, 2_200, 0);
                            string what = $"{friend.MaxHp} HP, {behind} behind and {beside} beside, dashes on {presses}";
                            long nearest = long.MaxValue;
                            bool IsDashing() => match[1].Cast is ActiveCast cast && !cast.DashStopped && friend.E!.Dash!.Value.MovesOn(match.World.Tick - cast.StartTick);
                            for (int tick = 0; tick < 22; tick++)
                            {
                                if (tick == presses) match.Order(1, Verb.CastE, match[3].Position.X - match[1].Position.X, match[3].Position.Y - match[1].Position.Y);
                                if (tick == 8) match.Order(0, Verb.AttackTarget, target: 4).Move(3, FarAway);
                                var before = new[] { 0, 1, 3 }.Select(seat => match[seat].Position).ToArray();
                                bool flew = IsDashing();
                                match.Step();
                                bool lands = flew && !IsDashing();
                                int[] seats = { 0, 1, 3 };
                                for (int i = 0; i < 3; i++)
                                {
                                    int moved = (int)(match[seats[i]].Position - before[i]).Length;
                                    Assert.True(seats[i] == 1 || moved <= 200, $"{what}: seat {seats[i]} moved {moved} mm on {tick}"); // no more than a walk and a touch
                                    for (int j = 0; lands && j < i; j++)
                                        Assert.True((match[seats[i]].Position - match[seats[j]].Position).Length >= 999, $"{what}: {seats[i]} is in {seats[j]} on {tick}");
                                }
                                if (match[0].Windup.HasValue) nearest = Math.Min(nearest, (match[1].Position - match[0].Position).Length);
                                if (lands && match[0].Windup.HasValue && match[0].MoveGoal.HasValue && match[0].Position != before[0]) together++;
                            }
                            // Only a friend right in front of him keeps him from it: he does not push that one. A few were pushed out of reach before they began.
                            if (match.Events.Any(e => e.Kind == SimEventKind.Damage && e.SourceId == 1 && e.TargetId == 4)) blows++;
                            else Assert.True(nearest < 1_200 || nearest == long.MaxValue, $"{what}: no blow, and the friend was never nearer than {nearest} mm");
                        }
            Assert.True(together > 200 && blows > 400, $"{together} steps on the tick of a landing, {blows} blows");
        }

        [Fact]
        public void Around_a_corner_and_never_away_from_him()
        {
            // The wall begins at zero and goes south. Running around its corner is no way out: he comes along, and every step brings him nearer.
            static bool Wall(Vec2 v) => v.X > 0 && v.X < 1_000 && v.Y < 0;
            var match = MapMatch.InRoom(Wall).Place(0, -700, -1_200).Place(3, -700, 790);
            match.Order(0, Verb.AttackTarget, target: 4).Move(3, new Vec2(2_500, 700));
            int steps = 0;
            for (int i = 0; i < 7; i++)
            {
                Vec2 before = match[0].Position, prey = match[3].Position;
                match.Step();
                if (match[0].Position == before) continue;
                steps++;
                Assert.True((match[0].Position - prey).Length < (before - prey).Length);
            }
            Assert.InRange(steps, 1, 6);
            Assert.Contains(match.Events, e => e.Kind == SimEventKind.Damage && e.TargetId == 4);

            // Suddenly right behind the wall: the way around it would be away from him, so he stays against it.
            var behind = MapMatch.InRoom(Wall).Place(0, -700, -3_000).Place(3, -700, -1_100).Order(0, Verb.AttackTarget, target: 4).Steps(1);
            behind.Place(3, 2_500, -3_000).Steps(5);
            Assert.InRange(behind[0].Position.X, -700, -400);
            Assert.Equal(-3_000, behind[0].Position.Y, 60.0);
        }

        [Fact]
        public void Not_into_the_reach_of_a_hostile_gate()
        {
            foreach (var (gate, enters) in new[] { (RedUpperGate, false), (BlueUpperGate, true) })
            {
                // He stands 100 mm outside of the 9 m, and the other one runs in under the gate.
                var battle = new UnitBattle(hero: BraumKit.Hero);
                battle.Until(1);
                Assert.True(battle.World.TryFind(gate, out var tower));
                battle.Place(0, tower.Place.X, tower.Place.Y - 9_100).Place(3, tower.Place.X, tower.Place.Y - 6_950);
                battle.Send(0, Verb.AttackTarget, 4).Send(3, Verb.Move, x: tower.Place.X, y: tower.Place.Y - 3_500).Until(11);
                Assert.Equal(enters, Ranges.InRange(battle.World.Heroes[0].Position, tower.Place, 9_000));
            }
        }

        [Fact]
        public void Under_a_gate_already_or_after_its_fall_he_steps()
        {
            // Inside of the 9 m it is too late to be careful, and a gate that has fallen shoots nobody.
            foreach (var (outside, falls, steps) in new[] { (100, false, false), (100, true, true), (-50, false, true) })
            {
                var battle = new UnitBattle(hero: BraumKit.Hero);
                battle.Until(1);
                Assert.True(battle.World.TryFind(RedUpperGate, out var tower));
                if (falls)
                {
                    ref Structure gate = ref battle.World.Structures[RedUpperGate - EntityIds.FirstStructure];
                    gate.State = gate.State.Hit(gate.State.NextTick - 1, 1_000_000, 10_000).Next;
                    Assert.False(gate.IsAlive);
                }
                battle.Place(0, tower.Place.X, tower.Place.Y - 9_000 - outside).Place(3, tower.Place.X, tower.Place.Y - 6_850 - outside);
                battle.Send(0, Verb.AttackTarget, 4).Send(3, Verb.Move, x: tower.Place.X, y: tower.Place.Y - 3_500).Until(9);
                Assert.Equal(steps, battle.World.Heroes[0].Position.Y > tower.Place.Y - 9_000 - outside + 500);
            }
        }

        [Fact]
        public void A_step_ends_nothing_when_the_target_is_lost()
        {
            // The foe is suddenly behind a wall and then in brush. The step ends at the wall, but not the way to where he was last seen.
            var ground = Enumerable.Range(0, 160 * 120).Select(cell => new Vec2(cell % 160 * 250 - 29_875, cell / 160 * 250 + 125))
                .Select(v => !(v.X > -15_000 && v.X < -14_000 && v.Y < 14_000)).ToArray();
            var grid = new NavGrid(new Vec2(-30_000, 0), 160, 120, ground, Grids.HeroRadius);
            var world = TestWorlds.New();
            foreach (var hero in world.Heroes) hero.Position = new Vec2(-29_000 + 1_100 * hero.Seat, 1_000);
            var match = new MapMatch(new MatchMap(RealMap.Sight, new[] { grid }), grid, world).Place(0, -15_700, 11_000).Place(3, -15_700, 12_900);
            var lastSeen = new Vec2(-12_500, 11_000);
            match.Order(0, Verb.AttackTarget, target: 4).Steps(1).Place(3, lastSeen.X, lastSeen.Y).Steps(1).Place(3, -15_000, 19_000).Steps(4);
            Assert.NotNull(match[0].Windup);
            Assert.InRange(match[0].Position.X, -15_600, -15_400);
            Assert.Equal((lastSeen, OrderKind.None), (match.Steps(100)[0].Position, match[0].Order));
        }

        [Fact]
        public void A_dash_gets_away()
        {
            // From the end of the reach and from 1.5 m, pressed on the tick after the windup has begun.
            foreach (var hero in new[] { JinwooKit.Practice, BraumKit.Hero })
                foreach (var enemy in new[] { JinwooKit.Practice, KiteKit.Practice })
                    foreach (int distance in new[] { 1_500, hero.Basic.RangeMm })
                    {
                        var match = new PracticeMatch(hero, enemy, new Vec2(distance, 0));
                        match.At(0, Verb.AttackTarget, target: 4).At(1, Verb.CastE, FarAway.X, seat: 3).Until(hero.Basic.WindupTicks + 1);
                        Assert.Equal(new[] { hero.Basic.WindupTicks }, match.TicksOf(SimEventKind.Miss));
                        Assert.Empty(match.LossesOf(match.Enemy));
                    }
        }

        /// <summary>So lanes, last hits and camps play as before. The blows of minions are in LaneTests.</summary>
        [Fact]
        public void Against_minions_and_camps_it_stays_250()
        {
            foreach (var (past, kind) in new[] { (250, SimEventKind.Damage), (251, SimEventKind.Miss) })
            {
                // A hero hits a minion.
                var lane = new UnitBattle().Place(0, 0, 0);
                int minion = lane.Minion(Team.Red, 2_000, 0);
                lane.Send(0, Verb.AttackTarget, minion).Until(6).World.Minions[0].Place = new Vec2(2_000 + past, 0);
                Assert.Equal((kind, minion, 6), Assert.Single(lane.Until(7).Hits.Select(h => (h.Kind, h.Target, h.Tick))));

                // A hero hits a camp.
                var camp = new UnitBattle().Until(301);
                Vec2 home = camp.World.Camps[0].Place;
                int blow = camp.Place(0, home.X, home.Y - 2_000).Send(0, Verb.AttackTarget, WestFang).World.Tick + 6;
                camp.Until(blow).World.Camps[0].Place = home + new Vec2(0, past);
                Assert.Equal((kind, WestFang, blow), Assert.Single(camp.Until(blow + 1).Hits.Select(h => (h.Kind, h.Target, h.Tick))));
            }
        }
    }
}
