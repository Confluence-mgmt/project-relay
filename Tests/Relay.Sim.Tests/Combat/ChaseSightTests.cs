using Relay.Sim;
using Relay.Sim.Tests.Movement;
using Relay.Sim.Tests.World;
using static Relay.Sim.Tests.World.TestField;

namespace Relay.Sim.Tests.Combat
{
    /// <summary>
    /// SPEC section 04: a chase stops where the target was last seen. The brush here reaches from 17.5 to 20.5 m to the north, and
    /// from 18 to 12 m to the west.
    /// </summary>
    public class ChaseSightTests
    {
        private static readonly Vec2 FarEast = new Vec2(60_000, 5_000), FarSouth = new Vec2(0, -26_000);

        private static readonly Lazy<NavGrid> Clearing = new Lazy<NavGrid>(() =>
            new NavGrid(new Vec2(-30_000, 0), 160, 120, Enumerable.Repeat(true, 160 * 120).ToArray(), Grids.HeroRadius));

        /// <summary>40 by 30 m of open ground around that brush. Nobody else is near enough to see into it.</summary>
        private static MapMatch AtTheBrush(WorldState? world = null)
        {
            world ??= TestWorlds.New();
            foreach (var hero in world.Heroes) hero.Position = new Vec2(-29_000 + 1_100 * hero.Seat, 1_000);
            return new MapMatch(new MatchMap(RealMap.Sight, new[] { Clearing.Value }), Clearing.Value, world);
        }

        private static (OrderKind, int) OrderOf(HeroState hero) => (hero.Order, hero.OrderTargetId);

        [Fact]
        public void Walks_to_the_last_seen_place()
        {
            // He runs into the brush and goes on to its far corner. The chaser comes from 8 m behind.
            var match = AtTheBrush().Place(0, -15_000, 8_500).Place(3, -15_000, 16_500);
            match.Order(0, Verb.AttackTarget, target: 4).Move(3, new Vec2(-17_600, 20_000));
            Vec2 lastSeen = default;
            for (int tick = 0; tick < 100 && (tick == 0 || match[0].Order != OrderKind.None); tick++)
            {
                if (match[3].Position.Y < 17_500) lastSeen = match[3].Position;
                match.Step();
                bool isSeen = match[3].Position.Y < 17_500;
                Assert.Equal((tick, isSeen ? 4 : EntityIds.None), (tick, match[0].OrderTargetId));
                if (!isSeen && match[0].Order != OrderKind.None) Assert.Equal((OrderKind.Move, (Vec2?)lastSeen), (match[0].Order, match[0].MoveGoal));
            }
            Assert.NotEqual(default, lastSeen);
            Assert.Equal((OrderKind.None, lastSeen), (match[0].Order, match[0].Position));
            Assert.Equal((OrderKind.None, lastSeen, 0), (match.Steps(60)[0].Order, match[0].Position, match[0].LostTargetId));

            // Whatever he does out there, the chaser does the same on every tick: he can go anywhere, die, and come back to life.
            string[] Trace(Vec2 hidingPlace, bool dies, Verb? pressed)
            {
                var chase = new MapMatch().Place(0, 0, 0).Place(3, 8_000, 0).Order(0, Verb.AttackTarget, target: 4).Steps(5);
                if (pressed is Verb verb) chase.Order(0, verb, x: 1_000).Steps(2);
                Vec2 last = chase[3].Position;
                chase[3].Position = hidingPlace;
                var trace = new List<string>();
                for (int i = 0; i < 150; i++)
                {
                    if (dies && i == 10) chase[3].Hp = 0;
                    if (dies && i == 40) chase[3].Hp = 1_000;
                    chase.Step();
                    trace.Add($"{chase[0].Position} {chase[0].Facing.X} {chase[0].Order} {chase[0].OrderTargetId} {chase[0].MoveGoal} {chase[0].Windup.HasValue}");
                }
                Assert.Equal((OrderKind.None, last), (chase[0].Order, chase[0].Position));
                return trace.ToArray();
            }
            foreach (var pressed in new Verb?[] { null, Verb.CastQ, Verb.CastE })
            {
                var quiet = Trace(FarEast, false, pressed);
                Assert.Equal(quiet, Trace(FarSouth, false, pressed));
                Assert.Equal(quiet, Trace(FarSouth, true, pressed));
            }
        }

        [Fact]
        public void Units_are_lost_in_the_same_way()
        {
            // A minion that leaves the list tells nothing either, even if it dies on the very tick on which it gets out of sight.
            foreach (int diesOn in new[] { 0, 20, 21, 40 })
            {
                var battle = new UnitBattle().Place(0, 0, 0).Place(1, -5_000, 0);
                int minion = battle.Minion(Team.Red, 11_000, 0);
                battle.Send(0, Verb.AttackTarget, minion);
                battle.Units.At(20, tick => battle.World.Minions[0].Place = new Vec2(40_000, 0));
                if (diesOn > 0) battle.Units.At(diesOn, tick => tick.Hits.Add(new PendingHit(99, 2, minion, 5_000)));
                Assert.Equal((OrderKind.Attack, minion), OrderOf(battle.Until(20).World.Heroes[0]));
                for (int tick = 21; tick < 58; tick++)
                    Assert.Equal((OrderKind.Move, EntityIds.None, new Vec2(11_000, 0)), (battle.Until(tick).World.Heroes[0].Order, battle.World.Heroes[0].OrderTargetId, battle.World.Heroes[0].MoveGoal));
                Assert.Equal((OrderKind.None, new Vec2(11_000, 0)), (battle.Until(100).World.Heroes[0].Order, battle.World.Heroes[0].Position));
            }

            // One that dies in sight ends the chase at once.
            var seen = new UnitBattle().Place(0, 0, 0);
            int victim = seen.Minion(Team.Red, 11_000, 0);
            seen.Units.At(20, tick => tick.Hits.Add(new PendingHit(99, 2, victim, 5_000)));
            Assert.Equal(OrderKind.None, seen.Send(0, Verb.AttackTarget, victim).Until(22).World.Heroes[0].Order);
            Assert.True(seen.World.Heroes[0].Position.X < 5_000);

            // A camp around the corner, too. A gate is never lost.
            var camp = new UnitBattle().Place(0, -27_000, 3_000).Until(301).Send(0, Verb.AttackTarget, WestFang).Until(303);
            camp.World.Camps[0].Place = new Vec2(-27_000, 30_000);
            Assert.Equal((OrderKind.Move, new Vec2(-27_000, 13_000)), (camp.Until(304).World.Heroes[0].Order, camp.World.Heroes[0].MoveGoal));
            var gate = new UnitBattle().Place(0, 0, 26_000).Send(0, Verb.AttackTarget, RedUpperGate).Until(10);
            Assert.Equal((OrderKind.Attack, RedUpperGate), OrderOf(gate.World.Heroes[0]));
        }

        [Fact]
        public void The_place_where_a_camp_died_unseen_tells_nothing()
        {
            // He loses the camp and walks to where he last saw it, at y = 13000. Out of his sight it goes to y = 17000, and there he can see
            // from y = 5000 on. If it died there before that, he must do exactly the same as when it is alive and far away.
            string[] Trace(bool dies, bool isAskedAgain)
            {
                var battle = new UnitBattle().Place(0, -27_000, 1_100).Place(4, -24_500, 15_500).Place(1, 0, -26_000).Place(2, 5_000, -26_000).Until(301).Send(0, Verb.AttackTarget, WestFang).Until(303);
                battle.Units.At(303, _ => battle.World.Camps[0].Place = dies ? new Vec2(-27_000, 17_000) : FarEast);
                if (dies) battle.Units.At(305, tick => tick.Hits.Add(new PendingHit(99, 5, WestFang, 9_000)));
                battle.Until(306);
                Assert.Equal((OrderKind.Move, WestFang), (battle.World.Heroes[0].Order, battle.World.Heroes[0].LostTargetId));
                Assert.Equal(!dies, battle.World.Camps[0].State.IsHere);

                var trace = new List<string>();
                while (battle.World.Tick < 420)
                {
                    var hero = battle.World.Heroes[0];
                    if (isAskedAgain && battle.World.Tick == 350) battle.Send(0, Verb.AttackTarget, WestFang);
                    battle.Until(battle.World.Tick + 1);
                    trace.Add($"{hero.Position} {hero.MoveRemainder} {hero.Facing.X} {hero.Facing.Y} {hero.Order} {hero.OrderTargetId} {hero.LostTargetId} {hero.MoveGoal} {hero.TargetSeenAt} {hero.Windup.HasValue} {hero.AttackReadyTick}");
                }
                Assert.Equal((OrderKind.None, new Vec2(-27_000, 13_000)), (battle.World.Heroes[0].Order, battle.World.Heroes[0].Position));
                Assert.DoesNotContain(battle.Events, e => e.SourceId == 1);
                return trace.ToArray();
            }
            Assert.Equal(Trace(false, false), Trace(true, false));
            Assert.Equal(Trace(false, true), Trace(true, true));
        }

        [Fact]
        public void A_flicker_does_not_end_the_chase()
        {
            MapMatch Lost()
            {
                var match = new MapMatch().Place(0, 0, 0).Place(3, 8_000, 0).Order(0, Verb.AttackTarget, target: 4).Steps(5);
                match[3].Position = FarEast;
                match.Step();
                Assert.Equal((OrderKind.Move, EntityIds.None), OrderOf(match[0]));
                return match;
            }

            // Back after one tick, or much later but in time: he goes on after him, to where he is now.
            foreach (int ticks in new[] { 0, 25 })
            {
                var match = Lost().Steps(ticks).Place(3, 6_000, 4_000);
                Assert.Equal((OrderKind.Attack, 4), OrderOf(match.Steps(1)[0]));
                Assert.Equal(new Vec2(6_000, 4_000), match[0].MoveGoal);
                Assert.Contains(match.Steps(60).Events, e => e.Kind == SimEventKind.Damage && e.TargetId == 4);
            }

            // It also counts if he comes into sight on the last step.
            var last = Lost();
            while (last[0].MoveGoal is Vec2 goal && (goal - last[0].Position).LengthSquared > 180 * 180) last.Step();
            last.Place(3, 19_990, 0).Step();
            Assert.Equal((OrderKind.Attack, 4), OrderOf(last[0]));

            // Not after he has arrived, and not after another order, not even one to the very same place.
            Assert.Equal((OrderKind.None, EntityIds.None), OrderOf(Lost().Steps(60).Place(3, 6_000, 4_000).Steps(5)[0]));
            foreach (var verb in new[] { Verb.Stop, Verb.Hold, Verb.Move })
            {
                var match = Lost().Order(0, verb, 8_000).Steps(1).Place(3, 6_000, 4_000).Steps(5);
                Assert.NotEqual(OrderKind.Attack, match[0].Order);
                Assert.Equal(0, match[0].LostTargetId);
            }
            // A new order to attack him now is refused, and changes nothing: he still goes after him.
            Assert.Equal((OrderKind.Attack, 4), OrderOf(Lost().Order(0, Verb.AttackTarget, target: 4).Steps(1).Place(3, 6_000, 4_000).Steps(1)[0]));
            // A cast is no other order.
            Assert.Equal((OrderKind.Attack, 4), OrderOf(Lost().Order(0, Verb.CastQ, 1_000).Steps(3).Place(3, 6_000, 4_000).Steps(1)[0]));
            // Someone else is.
            var other = Lost().Place(4, 5_000, 5_000).Order(0, Verb.AttackTarget, target: 5).Steps(1).Place(3, 6_000, 4_000).Steps(5);
            Assert.Equal((OrderKind.Attack, 5), OrderOf(other[0]));

            // The dead forget.
            var fallen = Lost();
            fallen[0].Hp = 0;
            fallen.Steps(2);
            fallen[0].Hp = 1_000;
            Assert.Equal((OrderKind.None, EntityIds.None), OrderOf(fallen.Place(3, 6_000, 4_000).Steps(5)[0]));
        }

        /// <summary>
        /// The edge of brush is where a blow just reaches (2 m both). The attacker stands 2 m from someone right in front of it, who walks
        /// in after some ticks or right away, or is suddenly in it on the last one, just inside and just outside of the step of 183 mm and the grace of 440 mm. It has
        /// to come out exactly as on open ground: brush saves nobody from a blow that has begun, and costs nobody the step or the grace.
        /// </summary>
        [Fact]
        public void A_blow_that_began_ends_as_on_open_ground()
        {
            var results = new List<SimEventKind>();
            var stepped = new List<int>();
            foreach (var (walks, jumpsTo) in new[] { (0, 0), (1, 0), (2, 0), (3, 0), (6, 0), (0, 533), (0, 534) })
            {
                SimEventKind[] Play(int y)
                {
                    var match = AtTheBrush().Place(0, -15_000, y - 2_000).Place(3, -15_000, y);
                    match.Order(0, Verb.AttackTarget, target: 4).Steps(6 - walks);
                    if (jumpsTo > 0) match.Place(3, -15_000, y + jumpsTo);
                    else match.Move(3, new Vec2(-15_000, y + 2_000));
                    match.Steps(1 + walks);
                    Assert.Null(match[0].Windup);
                    Assert.Equal(30, match[0].AttackReadyTick); // spent either way
                    stepped.Add(match[0].Position.Y - (y - 2_000));
                    return match.Events.Where(e => e.SourceId == 1).Select(e => e.Kind).ToArray();
                }
                var inBrush = Play(17_400);
                Assert.Equal(Play(10_000), inBrush);
                Assert.Equal(stepped[^1], stepped[^2]);
                Assert.Equal(2, inBrush.Length);
                results.Add(inBrush[1]);
            }
            // One step brings him to 2183 mm and into the brush, where nobody sees him, and the blow still lands.
            Assert.Equal(6 * 183, stepped.Max(), 2.0);
            Assert.Equal(Enumerable.Repeat(SimEventKind.Damage, 6).Append(SimEventKind.Miss), results);
        }

        [Fact]
        public void A_windup_does_not_tell_that_the_unseen_target_died()
        {
            string[] Play(bool dies)
            {
                var match = new MapMatch().Place(0, 0, 0).Place(3, 1_500, 0).Order(0, Verb.AttackTarget, target: 4).Steps(2);
                Assert.NotNull(match[0].Windup);
                match[3].Position = FarEast;
                if (dies) match[3].Hp = 0;
                var trace = new List<string>();
                for (int i = 0; i < 40; i++)
                {
                    match.Step();
                    trace.Add($"{match[0].Position} {match[0].Order} {match[0].OrderTargetId} {match[0].MoveGoal} {match[0].Windup?.StartTick} {match[0].AttackReadyTick}");
                }
                Assert.DoesNotContain(match.Events, e => e.Kind == SimEventKind.AttackCancelled);
                Assert.Equal((OrderKind.None, new Vec2(1_500, 0), 30), (match[0].Order, match[0].Position, match[0].AttackReadyTick));
                return trace.ToArray();
            }
            Assert.Equal(Play(false), Play(true));
        }

        [Fact]
        public void A_shot_after_someone_unseen_gives_up() // ruling R34
        {
            var archer = new HeroDef(1_000, 5_000, 500, new BasicAttackDef(76, 7_000, 30, 6, 22_000));
            var match = AtTheBrush(new WorldState(1, Enumerable.Repeat(archer, 6).ToArray()))
                .Place(0, -15_000, 11_000).Place(3, -15_000, 17_400).Order(0, Verb.AttackTarget, target: 4).Steps(3).Move(3, new Vec2(-15_000, 19_000)).Steps(4);
            Assert.Equal(new[] { SimEventKind.AttackStarted, SimEventKind.Miss }, match.Events.Select(e => e.Kind));
            Assert.Equal((6, 1_000), (match.Events[^1].Tick, match[3].Hp));
            Assert.Equal(30, match[0].AttackReadyTick);
        }

        [Fact]
        public void A_guard_ends_a_windup_on_someone_unseen_too()
        {
            var match = new MapMatch().Place(0, 0, 0).Place(3, 1_500, 0).Order(0, Verb.AttackTarget, target: 4).Steps(2);
            match[3].Position = FarEast;
            match.Steps(1).Order(0, Verb.CastW, 0, 1_000).Steps(1);
            Assert.Null(match[0].Windup);
            Assert.Contains(match.Events, e => e.Kind == SimEventKind.AttackCancelled);
            // So does another order.
            match = new MapMatch().Place(0, 0, 0).Place(3, 1_500, 0).Order(0, Verb.AttackTarget, target: 4).Steps(2);
            match[3].Position = FarEast;
            Assert.Null(match.Steps(1).Order(0, Verb.Stop).Steps(1)[0].Windup);
            Assert.Contains(match.Events, e => e.Kind == SimEventKind.AttackCancelled);
        }
    }
}
