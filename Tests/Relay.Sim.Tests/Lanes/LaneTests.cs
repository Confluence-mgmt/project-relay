using System.Collections;
using System.Reflection;
using System.Runtime.CompilerServices;
using Relay.Sim;
using static Relay.Sim.LaneEventKind;
using static Relay.Sim.UnitKind;

namespace Relay.Sim.Tests.Lanes
{
    // Ticks are written out: 30 per second. A windup takes 6, a hero who hurts an ally is fair game for 2 s = 60,
    // 15:00 is 27000. "Me" is always blue, stands at 0,0 and has id 100, unless a test says otherwise.
    public class LaneTests
    {
        private const int Me = 100;
        private static readonly Vec2 Here = default;

        [Fact]
        public void Numbers_of_section_07()
        {
            // HP, damage, period, reach, shot speed, times damage to structures. 1.3 s = 39, 1.5 s = 45, 2 s = 60, 1 s = 30.
            Assert.Equal((360, 26, 39, 1400, 0, 1), Row(MeleeMinion));
            Assert.Equal((230, 32, 45, 5000, 15_000, 1), Row(RangedMinion));
            Assert.Equal((850, 65, 60, 3000, 0, 2), Row(SiegeRam));
            Assert.Equal((3000, 145, 30, 9000, 20_000, 1), Row(Gate));
            Assert.Equal((4500, 175, 30, 9000, 20_000, 1), Row(Core));

            Assert.Equal(new[] { 350, 350, 350, 2000, 3000 }, Of(n => n.RadiusMm));
            Assert.Equal(new[] { true, true, true, false, false }, Of(n => n.CanBeBlocked));
            Assert.Equal(4000, LaneNumbers.MarchMmPerSec);

            foreach (var kind in new[] { MeleeMinion, RangedMinion, SiegeRam }) Assert.Equal(Row(kind).Item1, MinionState.Spawn(kind, 750).Hp);
            foreach (var kind in new[] { Gate, Core }) Assert.Equal(Row(kind).Item1, StructureState.AtStart(kind).Hp);

            static T[] Of<T>(Func<LaneNumbers, T> pick) =>
                new[] { MeleeMinion, RangedMinion, SiegeRam, Gate, Core }.Select(k => pick(LaneNumbers.Of(k))).ToArray();

            static (int, int, int, int, int, int) Row(UnitKind kind)
            {
                var n = LaneNumbers.Of(kind);
                return (n.MaxHp, n.Damage, n.PeriodTicks, n.ReachMm, n.ShotMmPerSec, n.StructureFactor);
            }
        }

        [Fact]
        public void Wave_line_up()
        {
            // The road leaves the core at (-62,0) for the gate at (-46,26): 16 east and 26 north on a length of 30.52867 m.
            // The rear unit is 4 m along it, the others 1.2 m apart in front of it.
            (UnitKind, int, int)[] normal =
            {
                (MeleeMinion, -57_388, 7495), (MeleeMinion, -58_017, 6473), (MeleeMinion, -58_646, 5451),
                (RangedMinion, -59_275, 4429), (RangedMinion, -59_904, 3407),
            };
            (UnitKind, int, int)[] twoRams =
            {
                (MeleeMinion, -56_130, 9539), (MeleeMinion, -56_759, 8517), (MeleeMinion, -57_388, 7495),
                (RangedMinion, -58_017, 6473), (RangedMinion, -58_646, 5451),
                (SiegeRam, -59_275, 4429), (SiegeRam, -59_904, 3407),
            };
            foreach (var (wave, expected) in new[] { (new Wave(3, 2, 0), normal), (new Wave(3, 2, 2), twoRams) })
            {
                foreach (int east in new[] { 1, -1 }) // blue, red
                {
                    foreach (int north in new[] { 1, -1 }) // upper, lower
                    {
                        Vec2[] road = { new(-62_000 * east, 0), new(-46_000 * east, 26_000 * north), new(0, 26_000 * north) };
                        Assert.Equal(expected.Select(e => (e.Item1, e.Item2 * east, e.Item3 * north)),
                            WaveLineUp.Of(wave, road).Select(p => (p.Kind, p.Place.X, p.Place.Y)));
                    }
                }
            }

            // Round the bend of a road, and with the rear unit of one ram.
            var bent = WaveLineUp.Of(new Wave(1, 1, 1), new Vec2[] { new(0, 0), new(5000, 0), new(5000, 9000) });
            Assert.Equal(new[] { (MeleeMinion, 5000, 1400), (RangedMinion, 5000, 200), (SiegeRam, 4000, 0) },
                bent.Select(p => (p.Kind, p.Place.X, p.Place.Y)));

            Assert.Empty(WaveLineUp.Of(new Wave(0, 0, 0), new Vec2[] { new(0, 0), new(5000, 0) }));
        }

        [Fact]
        public void Minion_targets()
        {
            // Minion, hero, gate, core, however near the others are.
            LaneUnit minion = Red(4, MeleeMinion, 5000), hero = Red(3, Hero, 4000), gate = Red(2, Gate, 3000), core = Red(1, Core, 2500);
            Assert.Equal(4, Pick(core, gate, hero, minion));
            Assert.Equal(3, Pick(core, gate, hero));
            Assert.Equal(2, Pick(core, gate));
            Assert.Equal(1, Pick(core));
            Assert.Equal(0, Pick());
            foreach (var kind in new[] { RangedMinion, SiegeRam }) Assert.Equal(4, Pick(hero, Red(4, kind, 5000)));

            // 6 m to the center, edge included, also for a structure.
            foreach (var kind in new[] { Hero, SiegeRam, Gate, Core })
            {
                Assert.Equal(7, Pick(Red(7, kind, 0, -6000)));
                Assert.Equal(0, Pick(Red(7, kind, 0, -6001)));
            }

            // The nearest, then the lowest id. The order of ids does not beat a millimetre.
            foreach (var kind in new[] { Hero, MeleeMinion })
            {
                Assert.Equal(8, Pick(Red(7, kind, 3001), Red(8, kind, 0, 3000)));
                Assert.Equal(7, Pick(Red(7, kind, -3000), Red(8, kind, 0, 3000), Red(9, kind, 3000)));
            }

            // Friends, the dead and the unseen do not count.
            Assert.Equal(0, Pick(new LaneUnit(5, Hero, Team.Blue, Here), new LaneUnit(6, Hero, Team.Red, Here, isAlive: false),
                new LaneUnit(7, Hero, Team.Red, Here, isSeen: false)));

            // It helps: hero 5 hurts an ally 5 m away on tick 0. Tick 59 is the last of 60, although a minion is nearer.
            LaneUnit wave = Red(4, MeleeMinion, 2000), five = Red(5, Hero, 0, 6000), six = Red(6, Hero, 0, -6000);
            LaneUnit[] both = { wave, five, six };
            var start = Turn(Fresh(MeleeMinion), 0, both).Next;
            var helping = start.SeeAllyHurt(0, Here, 5, new Vec2(5000, 0));
            Assert.Equal(Enumerable.Repeat(5, 59).Append(4).Append(4), Play(helping, 1, 61, both).Select(t => t.TargetId));
            Assert.Equal(4, Turn(start.SeeAllyHurt(0, Here, 5, new Vec2(5001, 0)), 1, both).TargetId);
            Assert.Equal(4, Turn(helping, 1, wave, Red(5, Hero, 0, 6001), six).TargetId);
            Assert.Equal(4, Turn(helping, 1, wave, new LaneUnit(5, Hero, Team.Red, new Vec2(0, 2000), isSeen: false), six).TargetId);

            // Another hit starts the 2 s again: tick 30 + 60 = 90.
            var longer = Play(helping, 1, 30, both).Last().Next.SeeAllyHurt(30, Here, 5, Here);
            Assert.Equal(Enumerable.Repeat(5, 59).Append(4), Play(longer, 31, 60, both).Select(t => t.TargetId));

            // Two of them: the nearest, then the lowest id, whoever hit first. When one is out of time, the other one.
            var two = Turn(start.SeeAllyHurt(0, Here, 6, Here), 1, both).Next.SeeAllyHurt(1, Here, 5, Here);
            Assert.Equal(5, Turn(two, 2, both).TargetId);
            Assert.Equal(6, Turn(two, 2, wave, five, Red(6, Hero, 0, -5999)).TargetId);
            var turns = Play(start.SeeAllyHurt(0, Here, 5, Here), 1, 1, both).Last().Next.SeeAllyHurt(1, Here, 6, Here);
            Assert.Equal(new[] { 5, 6, 4 }, Play(turns, 2, 60, both).Where((_, i) => i is 57 or 58 or 59).Select(t => t.TargetId));

            // Whoever hits again keeps his one place, also when an earlier one is free: there is still room for all three.
            var three = start.SeeAllyHurt(0, Here, 5, Here);
            three = Play(three, 1, 30, both).Last().Next.SeeAllyHurt(30, Here, 6, Here).SeeAllyHurt(30, Here, 4, Here);
            three = Play(three, 31, 31, both).Last().Next.SeeAllyHurt(61, Here, 6, Here).SeeAllyHurt(61, Here, 5, Here);
            Assert.Equal(5, Turn(three, 62, both).TargetId);

            // The same for each of the three places. All hit on tick 0, one again on 30 and 61, the other two on 61.
            LaneUnit[] team = { five, six, Red(7, Hero, 6000), Red(8, MeleeMinion, 2000) };
            foreach (int again in new[] { 5, 6, 7 })
            {
                var state = Turn(Fresh(MeleeMinion), 0, team).Next;
                foreach (int id in new[] { 5, 6, 7 }) state = state.SeeAllyHurt(0, Here, id, Here);
                state = Play(state, 1, 30, team).Last().Next.SeeAllyHurt(30, Here, again, Here);
                Assert.Equal(Enumerable.Repeat(again, 30).Append(8), Play(state, 31, 60, team).Skip(29).Select(t => t.TargetId)); // 60 to 90
                state = Play(state, 31, 31, team).Last().Next.SeeAllyHurt(61, Here, again, Here);
                Assert.Equal(Enumerable.Repeat(again, 59).Append(8), Play(state, 62, 60, team).Select(t => t.TargetId));
                foreach (int id in new[] { 5, 6, 7 }) state = state.SeeAllyHurt(61, Here, id, Here);
                Assert.Equal(5, Turn(state, 62, team).TargetId);
            }

            static int Pick(params LaneUnit[] units) => Turn(Fresh(MeleeMinion), 0, units).TargetId;
        }

        [Fact]
        public void Gives_up_the_chase()
        {
            // It marches, sees hero 4 and goes after him. What counts is how far it is from where that began.
            var march = Turn(Fresh(MeleeMinion), 0);
            Assert.Equal((MinionWalk.AlongRoad, 0), (march.Walk, march.TargetId));
            var chase = At(march.Next, 1, 1000, 0, Red(4, Hero, 4000));
            Assert.Equal((MinionWalk.ToTarget, 4), (chase.Walk, chase.TargetId));
            chase = At(chase.Next, 2, 1000, 7000, Red(4, Hero, 1000, 11_000));
            Assert.Equal((MinionWalk.ToTarget, 4), (chase.Walk, chase.TargetId));

            // One millimetre more. It goes back and looks at nobody, not even at someone next to it.
            chase = At(chase.Next, 3, 1000, 7001, Red(4, Hero, 1000, 8000));
            Assert.Equal((MinionWalk.BackToRoad, 0, None), (chase.Walk, chase.TargetId, chase.Event.Kind));
            chase = At(chase.Next, 4, 1000, 4001, Red(4, Hero, 1000, 5000));
            Assert.Equal((MinionWalk.BackToRoad, 0, None), (chase.Walk, chase.TargetId, chase.Event.Kind));

            // On the road it marches on. It hits who is in reach, and follows nobody until it has been left alone.
            chase = At(chase.Next, 5, 1000, 4000, Red(4, Hero, 1000, 2599));
            Assert.Equal((MinionWalk.AlongRoad, 0), (chase.Walk, chase.TargetId));
            var hits = At(chase.Next, 6, 1000, 4000, Red(4, Hero, 1000, 2600));
            Assert.Equal((MinionWalk.Stay, 4, WindupStarted), (hits.Walk, hits.TargetId, hits.Event.Kind));
            // Someone in reach is company too. When he steps away after the blow of tick 12, it still does not follow.
            for (int tick = 7; tick <= 13; tick++) hits = At(hits.Next, tick, 1000, 4000, Red(4, Hero, 1000, 2600));
            hits = At(hits.Next, 14, 1000, 4000, Red(4, Hero, 1000, 2599));
            Assert.Equal((MinionWalk.AlongRoad, 0), WalkOf(hits));
            chase = At(chase.Next, 6, 1000, 4000, Red(4, Hero, 1000, -2001));
            chase = At(chase.Next, 7, 1000, 4000, Red(4, Hero, 1000, 2000));
            Assert.Equal((MinionWalk.ToTarget, 4), (chase.Walk, chase.TargetId));

            // A chase that lost its target is over. The next one counts from where it begins, not from the old place.
            var fresh = At(Fresh(MeleeMinion), 0, 0, 0, Red(4, Hero, 5000));
            Assert.Equal((MinionWalk.ToTarget, 4), WalkOf(fresh));
            fresh = At(fresh.Next, 1, 100, 0);
            Assert.Equal((MinionWalk.AlongRoad, 0), WalkOf(fresh));
            fresh = At(fresh.Next, 2, 8000, 0, Red(5, Hero, 12_000));
            Assert.Equal((MinionWalk.ToTarget, 5), WalkOf(fresh));
            fresh = At(fresh.Next, 3, 8100, 0, Red(5, Hero, 12_000));
            Assert.Equal((MinionWalk.ToTarget, 5), WalkOf(fresh));

            // Never into the jungle: it only hits what is in reach there. Somebody on the road is better than nothing.
            var hidden = new LaneUnit(3, Hero, Team.Red, new Vec2(0, 1401), isInJungle: true);
            var near = new LaneUnit(3, Hero, Team.Red, new Vec2(0, 1400), isInJungle: true);
            Assert.Equal((MinionWalk.AlongRoad, 0), WalkOf(Turn(Fresh(MeleeMinion), 0, hidden)));
            Assert.Equal((MinionWalk.ToTarget, 4), WalkOf(Turn(Fresh(MeleeMinion), 0, hidden, Red(4, Hero, 5000))));
            Assert.Equal((MinionWalk.Stay, 3), WalkOf(Turn(Fresh(MeleeMinion), 0, near)));

            // Pushed into the jungle it comes back first.
            var pushed = Fresh(MeleeMinion).Act(0, new LaneUnit(Me, MeleeMinion, Team.Blue, Here, isInJungle: true), false, new[] { Red(4, Hero, 1000) });
            Assert.Equal((MinionWalk.BackToRoad, 0), WalkOf(pushed));
            pushed = Turn(Fresh(MeleeMinion), 0, Red(4, Hero, 1000)).Next
                .Act(1, new LaneUnit(Me, MeleeMinion, Team.Blue, Here, isInJungle: true), false, new[] { Red(4, Hero, 1000) });
            Assert.Equal((MinionWalk.BackToRoad, 0, WindupStopped), (pushed.Walk, pushed.TargetId, pushed.Event.Kind));

            // A hero who always stays 3 m behind it cannot lead it home by more than 7 m and one step.
            var run = new LaneRun().Put(Me, MeleeMinion, 0);
            int back = 0, ahead = 0;
            for (int i = 0; i < 600; i++)
            {
                run.MoveHero(1004, run.PlaceOf(Me).X - 3000, 0);
                run.Step();
                back = Math.Min(back, run.PlaceOf(Me).X);
                ahead = run.PlaceOf(Me).X;
            }
            Assert.InRange(back, -7133, -7001);
            Assert.InRange(ahead, 60_000, 80_000);

            static MinionTurn At(MinionState state, int tick, int x, int y, params LaneUnit[] units) =>
                state.Act(tick, new LaneUnit(Me, MeleeMinion, Team.Blue, new Vec2(x, y)), Math.Abs(y) <= 4000, units);
            static (MinionWalk, int) WalkOf(MinionTurn turn) => (turn.Walk, turn.TargetId);
        }

        [Fact]
        public void Attacks()
        {
            // A new attack starts one period after the last one started, and lands 6 ticks after its own start.
            var hero = Red(4, Hero, 1000);
            Assert.Equal("0 WindupStarted 0, 6 Struck 26, 39 WindupStarted 0, 45 Struck 26, 78 WindupStarted 0, 84 Struck 26", Minion(MeleeMinion, 90, hero));
            Assert.Equal("0 WindupStarted 0, 6 ShotLeft 32, 45 WindupStarted 0, 51 ShotLeft 32, 90 WindupStarted 0", Minion(RangedMinion, 91, hero));
            Assert.Equal("0 WindupStarted 0, 6 Struck 65, 60 WindupStarted 0, 66 Struck 65, 120 WindupStarted 0", Minion(SiegeRam, 121, hero));
            Assert.Equal("0 WindupStarted 0, 6 ShotLeft 145, 30 WindupStarted 0, 36 ShotLeft 145, 60 WindupStarted 0", Structure(Gate, 61, hero));
            Assert.Equal("0 WindupStarted 0, 6 ShotLeft 175, 30 WindupStarted 0, 36 ShotLeft 175, 60 WindupStarted 0", Structure(Core, 61, hero));

            // Twice the damage of a ram, and only of a ram, on gates and cores.
            foreach (var kind in new[] { Gate, Core })
            {
                Assert.Equal("0 WindupStarted 0, 6 Struck 26", Minion(MeleeMinion, 30, Red(4, kind, 3400)));
                Assert.Equal("0 WindupStarted 0, 6 ShotLeft 32", Minion(RangedMinion, 30, Red(4, kind, 5000)));
                Assert.Equal("0 WindupStarted 0, 6 Struck 130", Minion(SiegeRam, 30, Red(4, kind, 5000)));
            }
            Assert.Equal("0 WindupStarted 0, 6 Struck 65", Minion(SiegeRam, 30, Red(4, MeleeMinion, 3000)));

            // Reach goes to the center of a unit and to the surface of a structure: gate + 2 m, core + 3 m.
            foreach (var (me, target, reach) in new[]
            {
                (MeleeMinion, Hero, 1400), (MeleeMinion, SiegeRam, 1400), (MeleeMinion, Gate, 3400), (MeleeMinion, Core, 4400),
                (RangedMinion, Hero, 5000), (SiegeRam, Hero, 3000), (SiegeRam, Gate, 5000), (SiegeRam, Core, 6000),
            })
            {
                Assert.Equal(MinionWalk.Stay, Turn(Fresh(me), 0, Red(4, target, 0, reach)).Walk);
                if (reach < 6000) Assert.Equal(MinionWalk.ToTarget, Turn(Fresh(me), 0, Red(4, target, 0, reach + 1)).Walk);
            }

            // Out of reach at the end of the windup, by more than 25 cm: a miss, and the attack is spent. A shot leaves anyway.
            Assert.Equal((Struck, WindupStarted), AfterSlipping(MeleeMinion, 1650, 39));
            Assert.Equal((Missed, WindupStarted), AfterSlipping(MeleeMinion, 1651, 39));
            Assert.Equal((Struck, WindupStarted), AfterSlipping(SiegeRam, 3250, 60));
            Assert.Equal((Missed, WindupStarted), AfterSlipping(SiegeRam, 3251, 60));
            Assert.Equal((ShotLeft, WindupStarted), AfterSlipping(RangedMinion, 5900, 45));

            // A windup stays with its target, also when a better one comes. The next attack takes the better one.
            var other = Red(3, MeleeMinion, 500);
            var turn = Play(Turn(Fresh(MeleeMinion), 0, hero).Next, 1, 6, other, hero).Last();
            Assert.Equal((Struck, 4, 3), (turn.Event.Kind, turn.Event.TargetId, turn.TargetId));

            // The target dies or disappears during the windup: no hit, and the next attack starts at once with a full windup.
            foreach (var gone in new[] { new LaneUnit(4, Hero, Team.Red, Here, isAlive: false), new LaneUnit(4, Hero, Team.Red, Here, isSeen: false) })
            {
                var windup = Play(Fresh(MeleeMinion), 0, 6, hero).Last().Next;
                Assert.Equal((WindupStopped, 0), Event(Turn(windup, 6, gone).Event));
                Assert.Equal((WindupStarted, 5), Event(Turn(windup, 6, gone, Red(5, Hero, 1000)).Event));
                Assert.Equal("6 WindupStarted 0, 12 Struck 26, 45 WindupStarted 0", Tell(Play(windup, 6, 40, gone, Red(5, Hero, 1000)).Select(t => t.Event), 6));

                var gate = Watch(StructureState.AtStart(Gate), 0, 6, hero).Last().Next;
                Assert.Equal((WindupStopped, 0), Event(Watch(gate, 6, 1, gone).Single().Event));
                Assert.Equal((WindupStarted, 5), Event(Watch(gate, 6, 1, gone, Red(5, Hero, 1000)).Single().Event));
            }

            static (LaneEventKind, int) Event(LaneEvent e) => (e.Kind, e.TargetId);
            static string Minion(UnitKind kind, int ticks, params LaneUnit[] units) => Tell(Play(Fresh(kind), 0, ticks, units).Select(t => t.Event), 0);
            static string Structure(UnitKind kind, int ticks, params LaneUnit[] units) =>
                Tell(Watch(StructureState.AtStart(kind), 0, ticks, units).Select(t => t.Event), 0);

            static (LaneEventKind, LaneEventKind) AfterSlipping(UnitKind kind, int distance, int period)
            {
                var state = Play(Fresh(kind), 0, 6, Red(4, Hero, 1000)).Last().Next;
                var release = Turn(state, 6, Red(4, Hero, distance));
                Assert.Equal(4, release.Event.TargetId);
                var rest = Play(release.Next, 7, period - 6, Red(4, Hero, 1000));
                Assert.All(rest.SkipLast(1), t => Assert.Equal(None, t.Event.Kind));
                return (release.Event.Kind, rest.Last().Event.Kind);
            }
        }

        [Fact]
        public void Structure_targets()
        {
            foreach (var kind in new[] { Gate, Core })
            {
                // Minions, then the nearest hero, within 9 m to the center. Never another structure.
                Assert.Equal(7, Pick(kind, Red(5, Hero, 1000), Red(6, MeleeMinion, 9001), Red(7, SiegeRam, 9000)));
                Assert.Equal(7, Pick(kind, Red(6, Hero, 0, 8001), Red(7, Hero, 8000)));
                Assert.Equal(6, Pick(kind, Red(6, Hero, 0, 8000), Red(7, Hero, 8000)));
                Assert.Equal(6, Pick(kind, Red(6, MeleeMinion, 0, 8000), Red(7, RangedMinion, 8000)));
                Assert.Equal(0, Pick(kind, Red(6, Hero, 9001), Red(7, Gate, 5000), Red(8, Core, 5000)));
                Assert.Equal(0, Pick(kind, new LaneUnit(5, Hero, Team.Blue, Here), new LaneUnit(6, Hero, Team.Red, Here, isAlive: false),
                    new LaneUnit(7, Hero, Team.Red, Here, isSeen: false)));

                // Hero 5 hurts an ally 9 m away on tick 0. That wins until tick 60, over a minion and a nearer hero.
                LaneUnit[] units = { Red(4, Hero, 1000), Red(5, Hero, 9000), Red(6, MeleeMinion, 2000) };
                var start = Watch(StructureState.AtStart(kind), 0, 1, units).Single().Next;
                Assert.Equal("0 WindupStarted 6", Tell(Watch(StructureState.AtStart(kind), 0, 1, units).Select(t => t.Event), 0, targets: true));
                var angry = start.SeeAllyHurt(0, Here, 5, new Vec2(0, 9000));
                // The first shot is already meant for the minion and stays with it. 30 and 36 go to the hero, 60 is over.
                Assert.Equal("6 ShotLeft 6, 30 WindupStarted 5, 36 ShotLeft 5, 60 WindupStarted 6, 66 ShotLeft 6",
                    Tell(Watch(angry, 1, 70, units).Select(t => t.Event), 1, targets: true));
                Assert.Equal(5, Watch(angry, 1, 59, units).Last().TargetId);

                // The ally was too far away, or the attacker is.
                var calm = start.SeeAllyHurt(0, Here, 5, new Vec2(0, 9001));
                Assert.DoesNotContain(Watch(calm, 1, 60, units), t => t.TargetId == 5);
                Assert.DoesNotContain(Watch(angry, 1, 60, units[0], Red(5, Hero, 9001), units[2]), t => t.TargetId == 5);
            }

            static int Pick(UnitKind kind, params LaneUnit[] units) => Watch(StructureState.AtStart(kind), 0, 1, units).Single().TargetId;
        }

        [Fact]
        public void T13_escort_and_core()
        {
            // Without a wave 15%, rounded down once and at least 1. With one enemy minion within 9 m all of it.
            Assert.Equal(15, Hurt(Gate, 100));
            Assert.Equal(11, Hurt(Gate, 76));
            Assert.Equal(1, Hurt(Gate, 1));
            Assert.Equal(1500, Hurt(Gate, 10_000));
            Assert.Equal(16, Hurt(Gate, 100, 11_000)); // 16.5, not 15% of 110 in two steps
            Assert.Equal(100, Hurt(Gate, 100, 10_000, Red(200, MeleeMinion, 0, 9000)));
            Assert.Equal(110, Hurt(Gate, 100, 11_000, Red(200, SiegeRam, 9000)));
            Assert.Equal(100, Hurt(Gate, 100, 10_000, new LaneUnit(200, MeleeMinion, Team.Red, Here, isSeen: false))); // a wave in brush is a wave
            Assert.Equal(15, Hurt(Gate, 100, 10_000, Red(200, MeleeMinion, 0, 9001)));
            Assert.Equal(15, Hurt(Gate, 100, 10_000, new LaneUnit(200, MeleeMinion, Team.Red, Here, isAlive: false)));
            Assert.Equal(15, Hurt(Gate, 100, 10_000, new LaneUnit(200, MeleeMinion, Team.Blue, Here), Red(201, Hero, 0), Red(202, Gate, 5000)));

            // The core takes nothing while both of its gates stand, then the same as a gate. Red gates do not matter.
            var wave = Red(200, MeleeMinion, 1000);
            Assert.Equal(0, Hurt(Core, 100, 10_000, wave));
            Assert.Equal(0, Hurt(Core, 100, 10_000, wave, Red(201, Gate, 1000, alive: false), Red(202, Gate, 1000, alive: false)));
            foreach (var (upper, lower) in new[] { (false, true), (true, false), (false, false) })
            {
                Assert.Equal(100, Hit(Watch(StructureState.AtStart(Core), 0, 1, upper, lower, wave).Single().Next, 100));
                Assert.Equal(15, Hit(Watch(StructureState.AtStart(Core), 0, 1, upper, lower).Single().Next, 100));
            }

            // Both can change from one tick to the next: a gate falls, and the wave is gone.
            var core = Watch(StructureState.AtStart(Core), 0, 1, true, true, wave).Single().Next;
            Assert.Equal(0, Hit(core, 100));
            Assert.Equal(100, Hit(Watch(core, 1, 1, true, false, wave).Single().Next, 100, 1));
            var alone = Watch(StructureState.AtStart(Gate), 0, 1, wave).Single().Next;
            Assert.Equal(100, Hit(alone, 100));
            Assert.Equal(15, Hit(Watch(alone, 1, 1).Single().Next, 100, 1));

            // Thirty hits of 101 fell a gate. The last one only takes what is left, and what comes after it nothing.
            var gate = Watch(StructureState.AtStart(Gate), 0, 1, wave).Single().Next;
            for (int i = 0; i < 29; i++) gate = gate.Hit(0, 101, 10_000).Next;
            Assert.Equal(71, gate.Hp);
            var last = gate.Hit(0, 101, 10_000);
            Assert.Equal((71, true, 0), (last.Taken, last.IsLast, last.Next.Hp));
            var late = last.Next.Hit(0, 101, 10_000);
            Assert.Equal((0, false, 0), (late.Taken, late.IsLast, late.Next.Hp));

            // A fallen gate does nothing any more, also not the shot it was winding up. The other one goes on.
            var fallen = new LaneUnit(Me, Gate, Team.Blue, Here, isAlive: false);
            var silent = last.Next.Act(1, fallen, new[] { fallen, wave });
            Assert.Equal((None, 0, 0), (silent.Event.Kind, silent.TargetId, silent.Next.Hp));

            // From 15:00 on nothing hurts a structure and it does not shoot. The tick before is normal.
            var clock = Watch(StructureState.AtStart(Gate), 0, 27_000, wave).Last();
            Assert.Equal(100, Hit(clock.Next, 100, 26_999));
            var over = Watch(clock.Next, 27_000, 40, wave);
            Assert.Equal(0, Hit(over[0].Next, 100, 27_000));
            Assert.All(over, t => Assert.Equal((None, 0), (t.Event.Kind, t.TargetId)));

            static int Hurt(UnitKind kind, int damage, int attackerBp = 10_000, params LaneUnit[] units) =>
                Hit(Watch(StructureState.AtStart(kind), 0, 1, units).Single().Next, damage, 0, attackerBp);

            static int Hit(StructureState state, int damage, int tick = 0, int attackerBp = 10_000)
            {
                var hit = state.Hit(tick, damage, attackerBp);
                Assert.Equal(state.Hp - hit.Taken, hit.Next.Hp);
                return hit.Taken;
            }
        }

        [Fact]
        public void Fountain()
        {
            var center = new Vec2(-68_000, 0);
            LaneUnit friend = Unit(1, Hero, Team.Blue, -72_000), foe = Unit(4, Hero, Team.Red, -64_000);

            // 20% and 500 a second, in halves: 10% and 250 on every 15th tick.
            for (int tick = 0; tick < 60; tick++)
            {
                bool pulse = tick is 0 or 15 or 30 or 45;
                Assert.Equal((pulse ? 120 : 0, 0), Pulse(tick, friend, 500, 1200));
                Assert.Equal((0, pulse ? 250 : 0), Pulse(tick, foe, 500, 1200));
            }
            Assert.Equal((122, 0), Pulse(15, friend, 1, 1225));      // 122.5 is rounded down each time
            Assert.Equal((20, 0), Pulse(15, friend, 1180, 1200));    // never past the maximum
            Assert.Equal((0, 0), Pulse(15, friend, 1200, 1200));
            Assert.Equal((0, 250), Pulse(15, foe, 10, 1200));        // how much of it he still has is for the hit to say
            Assert.Equal((0, 250), Pulse(28_000 / 15 * 15, foe, 1200, 1200)); // still there in overtime

            // Minions as well. Not beyond 4 m, not the dead, and no structure ever.
            Assert.Equal((23, 0), Pulse(15, Unit(9, RangedMinion, Team.Blue, -68_000), 100, 230));
            Assert.Equal((0, 250), Pulse(15, Unit(9, MeleeMinion, Team.Red, -68_000), 100, 360));
            Assert.Equal((0, 0), Pulse(15, Unit(1, Hero, Team.Blue, -72_001), 500, 1200));
            Assert.Equal((0, 0), Pulse(15, Unit(4, Hero, Team.Red, -63_999), 500, 1200));
            Assert.Equal((0, 0), Pulse(15, new LaneUnit(1, Hero, Team.Blue, center, isAlive: false), 0, 1200));
            Assert.Equal((0, 0), Pulse(15, Unit(9, Core, Team.Blue, -68_000), 100, 4500));
            Assert.Equal((0, 250), Pulse(15, new LaneUnit(4, Hero, Team.Red, center, isSeen: false), 500, 1200));

            // Red's own fountain does the opposite.
            var red = FountainRules.At(15, Team.Red, new Vec2(68_000, 0), Unit(4, Hero, Team.Red, 64_000), 500, 1200);
            Assert.Equal((120, 0), (red.Heal, red.Damage));

            (int, int) Pulse(int tick, LaneUnit unit, int hp, int maxHp)
            {
                var pulse = FountainRules.At(tick, Team.Blue, center, unit, hp, maxHp);
                return (pulse.Heal, pulse.Damage);
            }
            static LaneUnit Unit(int id, UnitKind kind, Team team, int x) => new(id, kind, team, new Vec2(x, 0));
        }

        [Fact]
        public void Mirror_and_state()
        {
            // An uneven battle, and the same one with the sides swapped: the same story, millimetre by millimetre.
            LaneRun west = Battle(false), east = Battle(true);
            Assert.Equal(west.Log, east.Log);
            Assert.Contains(west.Log, l => l.Contains("Struck"));
            Assert.Contains(west.Log, l => l.Contains("ShotLeft"));
            Assert.True(west.Minions.Count < 13, "Nobody died.");
            Assert.True(west.Structures[1300].Hp < 3000, "Nobody reached the gate.");

            // Equal states have equal checksums and different ones different checksums, over all of the battle.
            var byContent = new Dictionary<string, ulong>();
            foreach (var state in west.States) byContent[Dump(state)] = Checksum(state);
            Assert.True(byContent.Count > 1000, $"Only {byContent.Count} states.");
            Assert.Equal(byContent.Count, byContent.Values.Distinct().Count());
            Assert.All(west.States, s => Assert.Equal(byContent[Dump(s)], Checksum(s)));

            // Every single field is in the checksum, the private ones too, so a new one cannot be forgotten.
            var ally = Red(4, Hero, 1000);
            var minion = Turn(Fresh(MeleeMinion), 0, Red(4, Hero, 2000)).Next.SeeAllyHurt(0, Here, 4, Here);
            minion = Turn(minion, 1, ally).Next.SeeAllyHurt(1, Here, 5, Here).SeeAllyHurt(1, Here, 6, Here);
            var gate = Watch(StructureState.AtStart(Gate), 0, 1, ally).Single().Next.SeeAllyHurt(0, Here, 4, Here);
            foreach (object state in new object[] { minion, gate })
            {
                var variants = Variants(state).ToArray();
                Assert.True(variants.Length >= 12, $"{variants.Length} fields.");
                Assert.All(variants, v => Assert.NotEqual(Checksum(state), Checksum(v)));
            }

            // A copy is a save: playing on from it does not change it, and gives the same again.
            MinionState saved = minion;
            string before = Dump(saved);
            var once = Play(minion, 2, 100, ally).Select(t => Checksum(t.Next)).ToArray();
            minion = minion.Hit(1, 100).Next;
            Assert.Equal((360, 260), (saved.Hp, minion.Hp));
            Assert.Equal(before, Dump(saved));
            Assert.Equal(once, Play(saved, 2, 100, ally).Select(t => Checksum(t.Next)));

            static LaneRun Battle(bool swap)
            {
                var run = new LaneRun(swap);
                for (int i = 0; i < 3; i++) run.Put(100 + i, MeleeMinion, -3000 - 1200 * i, 300 * i);
                run.Put(103, RangedMinion, -6600).Put(104, RangedMinion, -7800).Put(105, SiegeRam, -9000).Put(106, SiegeRam, -10_200);
                for (int i = 0; i < 3; i++) run.Put(1100 + i, MeleeMinion, 3000 + 1200 * i, -200 * i);
                run.Put(1103, RangedMinion, 6600).Put(1104, RangedMinion, 7800);
                run.Put(300, Gate, -15_000).Put(1300, Gate, 15_000);
                run.MoveHero(1, -3000, 1500);
                run.MoveHero(1001, 4000, 2000);
                run.MoveHero(1002, 9000, -2000);
                while (run.Tick < 1200)
                {
                    if (run.Tick == 500) // the red heroes go home, or the wave would stay with them
                    {
                        run.MoveHero(1001, 60_000, 0);
                        run.MoveHero(1002, 60_000, 0);
                    }
                    if (run.Tick % 200 == 50) run.Step((1001, 1), (1, 1001));
                    else if (run.Tick % 200 == 51) run.Step((1002, 1));
                    else run.Step();
                }
                return run;
            }
        }

        [Fact]
        public void Cheap_enough()
        {
            // 60 minions, 6 heroes and 6 structures, all within reach of each other: the worst case.
            var units = new List<LaneUnit>();
            for (int i = 0; i < 6; i++) units.Add(new LaneUnit(1 + i, Hero, (Team)(i / 3), new Vec2(100 * i, 0)));
            for (int i = 0; i < 6; i++) units.Add(new LaneUnit(10 + i, i % 3 == 2 ? Core : Gate, (Team)(i / 3), new Vec2(0, 100 * i)));
            for (int i = 0; i < 60; i++) units.Add(new LaneUnit(100 + i, i % 5 < 3 ? MeleeMinion : RangedMinion, (Team)(i / 30), new Vec2(5 * i, 10 * i)));
            var counted = new Counted(units);
            // The same fight three times. What the rules allocate, they allocate on the same tick each time. What .NET does
            // on this thread by itself, such as loading a type, comes once.
            var allocated = new long[3, 100];
            int shots = 0;
            for (int round = 0; round < 3; round++)
            {
                var minions = Enumerable.Range(12, 60).Select(i => MinionState.Spawn(units[i].Kind, 0)).ToArray();
                var structures = Enumerable.Range(6, 6).Select(i => StructureState.AtStart(units[i].Kind)).ToArray();
                shots = 0;
                for (int tick = 0; tick < 100; tick++)
                {
                    counted.Reads = 0;
                    long before = GC.GetAllocatedBytesForCurrentThread();
                    for (int i = 0; i < minions.Length; i++)
                    {
                        var turn = minions[i].Act(tick, units[12 + i], true, counted);
                        minions[i] = turn.Next.SeeAllyHurt(tick, units[12 + i].Place, i < 30 ? 4 : 1, units[12 + i].Place);
                        if (turn.Event.Kind is Struck or ShotLeft) shots++;
                    }
                    for (int i = 0; i < structures.Length; i++)
                    {
                        var turn = structures[i].Act(tick, units[6 + i], counted);
                        structures[i] = turn.Next;
                        if (turn.Event.Kind == ShotLeft) shots++;
                    }
                    allocated[round, tick] = GC.GetAllocatedBytesForCurrentThread() - before;

                    // 66 choosers look at 72 units once each. A tick has room for millions of such looks.
                    Assert.InRange(counted.Reads, 66, 66 * 72);
                }
            }
            Assert.All(Enumerable.Range(0, 100), t => Assert.Equal(0, Enumerable.Range(0, 3).Min(round => allocated[round, t])));
            Assert.True(shots > 200, $"Only {shots} attacks, so this was not a fight.");
        }

        [Fact]
        public void Odd_input_is_refused()
        {
            LaneUnit me = new(Me, MeleeMinion, Team.Blue, Here), gate = new(Me, Gate, Team.Blue, Here), core = new(Me, Core, Team.Blue, Here);
            LaneUnit[] none = { };
            foreach (int kind in new[] { 0, 1, 5, 6, 9, -1 })
            {
                if (kind != 1) Assert.Throws<ArgumentOutOfRangeException>(() => new LaneUnit(1, (UnitKind)kind, Team.Blue, Here));
                Assert.Throws<ArgumentOutOfRangeException>(() => LaneNumbers.Of((UnitKind)kind));
                Assert.Throws<ArgumentOutOfRangeException>(() => MinionState.Spawn((UnitKind)kind, 0));
                Assert.Throws<ArgumentOutOfRangeException>(() => StructureState.AtStart((UnitKind)kind));
            }
            Assert.Throws<ArgumentOutOfRangeException>(() => MinionState.Spawn(Gate, 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => StructureState.AtStart(SiegeRam));
            Assert.Throws<ArgumentOutOfRangeException>(() => MinionState.Spawn(MeleeMinion, -1));
            Assert.Throws<ArgumentOutOfRangeException>(() => new LaneUnit(0, Hero, Team.Blue, Here));
            Assert.Throws<ArgumentOutOfRangeException>(() => new LaneUnit(1, Hero, (Team)2, Here));

            // Ticks come one by one, from the spawn on. Hits belong to the tick that was just played.
            var minion = MinionState.Spawn(MeleeMinion, 750);
            Assert.Throws<ArgumentOutOfRangeException>(() => minion.Hit(749, 1));
            Assert.Throws<ArgumentOutOfRangeException>(() => minion.Hit(750, 1));
            minion = minion.Act(750, me, true, none).Next;
            var tower = StructureState.AtStart(Gate);
            Assert.Throws<ArgumentOutOfRangeException>(() => tower.Hit(-1, 1, 10_000));
            tower = tower.Act(0, gate, none).Next;
            foreach (int skip in new[] { -1, 0, 2 })
            {
                Assert.Throws<ArgumentOutOfRangeException>(() => minion.Act(751 + skip - 1, me, true, none));
                Assert.Throws<ArgumentOutOfRangeException>(() => tower.Act(1 + skip - 1, gate, none));
            }
            foreach (int off in new[] { -1, 1 })
            {
                Assert.Throws<ArgumentOutOfRangeException>(() => minion.Hit(750 + off, 1));
                Assert.Throws<ArgumentOutOfRangeException>(() => minion.SeeAllyHurt(750 + off, Here, 4, Here));
                Assert.Throws<ArgumentOutOfRangeException>(() => tower.Hit(off, 1, 10_000));
                Assert.Throws<ArgumentOutOfRangeException>(() => tower.SeeAllyHurt(off, Here, 4, Here));
            }
            Assert.Throws<ArgumentOutOfRangeException>(() => minion.Hit(750, 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => tower.Hit(0, 0, 10_000));
            Assert.Throws<ArgumentOutOfRangeException>(() => tower.Hit(0, 1, -1));
            Assert.Throws<ArgumentOutOfRangeException>(() => minion.SeeAllyHurt(750, Here, 0, Here));

            // Somebody else's state, a list out of order, three enemy heroes are all there are.
            Assert.Throws<ArgumentException>(() => minion.Act(751, gate, true, none));
            Assert.Throws<ArgumentException>(() => tower.Act(1, core, none));
            Assert.Throws<ArgumentException>(() => default(MinionState).Act(0, me, true, none));
            Assert.Throws<ArgumentException>(() => minion.Act(751, new LaneUnit(Me, MeleeMinion, Team.Blue, Here, isAlive: false), true, none));
            Assert.Throws<ArgumentException>(() => minion.Act(751, new LaneUnit(Me, MeleeMinion, Team.Blue, Here, isInJungle: true), true, none));
            Assert.Throws<ArgumentException>(() => tower.Act(1, new LaneUnit(Me, Gate, Team.Blue, Here, isAlive: false), none));
            Assert.Throws<ArgumentNullException>(() => minion.Act(751, me, true, null!));
            Assert.Throws<ArgumentNullException>(() => tower.Act(1, gate, null!));
            foreach (var bad in new[] { new[] { Red(5, Hero, 0), Red(4, Hero, 0) }, new[] { Red(4, Hero, 0), Red(4, Hero, 0) }, new LaneUnit[1] })
            {
                Assert.Throws<ArgumentException>(() => minion.Act(751, me, true, bad));
                Assert.Throws<ArgumentException>(() => tower.Act(1, gate, bad));
            }
            var three = minion.SeeAllyHurt(750, Here, 4, Here).SeeAllyHurt(750, Here, 5, Here).SeeAllyHurt(750, Here, 6, Here);
            Assert.Throws<InvalidOperationException>(() => three.SeeAllyHurt(750, Here, 7, Here));

            // A core needs to know about both of its gates, standing or not.
            var heart = StructureState.AtStart(Core);
            Assert.Throws<ArgumentException>(() => heart.Act(0, core, none));
            Assert.Throws<ArgumentException>(() => heart.Act(0, core, new[] { new LaneUnit(1, Gate, Team.Blue, Here), Red(2, Gate, 0) }));

            // The dead do nothing, and die once. At 15:00 minions go.
            var dying = minion.Hit(750, 400);
            Assert.Equal((360, true, 0), (dying.Taken, dying.IsLast, dying.Next.Hp));
            Assert.Equal((0, false), (dying.Next.Hit(750, 1).Taken, dying.Next.Hit(750, 1).IsLast));
            Assert.Throws<InvalidOperationException>(() => dying.Next.Act(751, me, true, none));
            var end = Turn(MinionState.Spawn(MeleeMinion, 26_999), 26_999, Red(4, Hero, 1000));
            Assert.Equal(WindupStarted, end.Event.Kind);
            end = Turn(end.Next, 27_000, Red(4, Hero, 1000));
            Assert.Equal((Removed, MinionWalk.Stay, 0, 0), (end.Event.Kind, end.Walk, end.TargetId, end.Next.Hp));

            Assert.Throws<ArgumentNullException>(() => WaveLineUp.Of(new Wave(1, 0, 0), null!));
            Assert.Throws<ArgumentException>(() => WaveLineUp.Of(new Wave(1, 0, 0), new Vec2[] { new(0, 0), new(3999, 0) }));
            Assert.Throws<ArgumentOutOfRangeException>(() => WaveLineUp.Of(new Wave(-1, 3, 0), new Vec2[] { new(0, 0), new(9999, 0) }));
            Assert.Throws<ArgumentOutOfRangeException>(() => FountainRules.At(-1, Team.Blue, Here, me, 1, 1));
            Assert.Throws<ArgumentOutOfRangeException>(() => FountainRules.At(0, (Team)2, Here, me, 1, 1));
            Assert.Throws<ArgumentOutOfRangeException>(() => FountainRules.At(0, Team.Blue, Here, me, 2, 1));
            Assert.Throws<ArgumentOutOfRangeException>(() => FountainRules.At(0, Team.Blue, Here, me, 0, 1));
        }

        private static LaneUnit Red(int id, UnitKind kind, int x, int y = 0, bool alive = true) => new(id, kind, Team.Red, new Vec2(x, y), alive);

        private static MinionState Fresh(UnitKind kind) => MinionState.Spawn(kind, 0);

        /// <summary>One tick of a minion that stands on the road at 0,0.</summary>
        private static MinionTurn Turn(MinionState state, int tick, params LaneUnit[] units) =>
            state.Act(tick, new LaneUnit(Me, state.Kind, Team.Blue, Here), true, units);

        /// <summary>That many ticks of a minion that is held in place.</summary>
        private static List<MinionTurn> Play(MinionState state, int tick, int ticks, params LaneUnit[] units)
        {
            var turns = new List<MinionTurn>();
            for (int i = 0; i < ticks; i++)
            {
                turns.Add(Turn(state, tick + i, units));
                state = turns[i].Next;
            }
            return turns;
        }

        private static List<StructureTurn> Watch(StructureState state, int tick, int ticks, params LaneUnit[] units) =>
            Watch(state, tick, ticks, true, true, units);

        /// <summary>That many ticks of a structure at 0,0. For a core, its two gates are far away and stand or not.</summary>
        private static List<StructureTurn> Watch(StructureState state, int tick, int ticks, bool upper, bool lower, params LaneUnit[] units)
        {
            var all = units.ToList();
            if (state.Kind == Core)
            {
                all.Add(new LaneUnit(900, Gate, Team.Blue, new Vec2(16_000, 26_000), upper));
                all.Add(new LaneUnit(901, Gate, Team.Blue, new Vec2(16_000, -26_000), lower));
            }
            var turns = new List<StructureTurn>();
            for (int i = 0; i < ticks; i++)
            {
                turns.Add(state.Act(tick + i, new LaneUnit(Me, state.Kind, Team.Blue, Here), all));
                state = turns[i].Next;
            }
            return turns;
        }

        private static string Tell(IEnumerable<LaneEvent> events, int firstTick, bool targets = false) => string.Join(", ",
            events.Select((e, i) => (e, i)).Where(x => x.e.Kind != None).Select(x => $"{firstTick + x.i} {x.e.Kind} {(targets ? x.e.TargetId : x.e.Damage)}"));

        private static ulong Checksum(object state)
        {
            var hasher = new StateHasher();
            if (state is MinionState minion) minion.WriteTo(hasher);
            else ((StructureState)state).WriteTo(hasher);
            return hasher.Checksum;
        }

        private static FieldInfo[] Fields(object value) =>
            value.GetType().GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);

        /// <summary>Every field, down to plain numbers.</summary>
        private static string Dump(object? value) =>
            value == null ? "-" : value.GetType().IsPrimitive || value.GetType().IsEnum ? value.ToString()!
            : "(" + string.Join(",", Fields(value).Select(f => Dump(f.GetValue(value)))) + ")";

        /// <summary>The value again and again, each time with one plain number in it changed. All of them must be there.</summary>
        private static IEnumerable<object> Variants(object? value)
        {
            Assert.NotNull(value);
            if (value is int number) yield return number + 1;
            else if (value is bool flag) yield return !flag;
            else if (value.GetType().IsEnum) yield return Enum.ToObject(value.GetType(), Convert.ToInt32(value) + 1);
            else
            {
                foreach (var field in Fields(value))
                {
                    foreach (var other in Variants(field.GetValue(value)))
                    {
                        object copy = RuntimeHelpers.GetObjectValue(value);
                        field.SetValue(copy, other);
                        yield return copy;
                    }
                }
            }
        }

        private sealed class Counted : IReadOnlyList<LaneUnit>
        {
            private readonly List<LaneUnit> _units;
            public Counted(List<LaneUnit> units) => _units = units;
            public int Reads { get; set; }
            public int Count => _units.Count;
            public LaneUnit this[int index]
            {
                get
                {
                    Reads++;
                    return _units[index];
                }
            }
            public IEnumerator<LaneUnit> GetEnumerator() => throw new NotSupportedException("Loop by index: this would allocate.");
            IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
        }
    }
}
