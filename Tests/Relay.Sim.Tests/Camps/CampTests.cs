using System.Collections;
using System.Reflection;
using Relay.Sim;
using static Relay.Sim.CampEventKind;

namespace Relay.Sim.Tests.Camps
{
    // Ticks are written out: 30 per second. Camps come at 00:10 = 300, a respawn takes 90 s = 2700, 15:00 is 27000.
    public class CampTests
    {
        [Fact]
        public void Numbers()
        {
            // HP, damage, period, from how near it starts, tell, shot speed, from how far it still lands. 2 s = 60, 3 s = 90, 2.5 s = 75, 0.7 s = 21.
            Assert.Equal((2400, 40, 60, 2200, 15, 0, 2800), Row(CampKind.Fang));
            Assert.Equal((2700, 60, 90, 3000, 21, 0, 3000), Row(CampKind.Shell));
            Assert.Equal((3000, 50, 75, 6000, 15, 12000, 6000), Row(CampKind.Ember));

            foreach (var (kind, hp) in new[] { (CampKind.Fang, 2400), (CampKind.Shell, 2700), (CampKind.Ember, 3000) })
                Assert.Equal(hp, new CampRun(kind).Until(301).State.Hp);

            static (int, int, int, int, int, int, int) Row(CampKind kind)
            {
                var n = CampNumbers.Of(kind);
                return (n.MaxHp, n.Damage, n.PeriodTicks, n.ReachMm, n.TellTicks, n.BoltMmPerSec, n.LandMm);
            }
        }

        [Fact]
        public void Every_spawn_of_a_match()
        {
            // Nobody comes: it stands there from 00:10 to 15:00.
            var alone = new CampRun(CampKind.Fang).Until(300);
            Assert.False(alone.State.IsHere);
            alone.Until(28_900);
            Assert.Equal(new[] { (300, Spawned), (27_000, Removed) }, alone.Kinds);
            Assert.False(alone.State.IsHere);
            Assert.Null(alone.State.SpawnTick);

            // Killed on the tick it comes, every time.
            var farmed = new CampRun(CampKind.Shell).Put(1, 1000, 0);
            while (farmed.Tick < 28_900)
            {
                if (farmed.State.SpawnTick == farmed.Tick) farmed.Step((1, 2700));
                else farmed.Step();
            }
            int[] spawns = { 300, 3000, 5700, 8400, 11_100, 13_800, 16_500, 19_200, 21_900, 24_600 };
            Assert.Equal(spawns, farmed.TicksOf(Spawned));
            Assert.Equal(spawns, farmed.TicksOf(Died));
            Assert.Empty(farmed.TicksOf(Removed));

            // Its own death counts, not its spawn: killed at 00:28 it is back at 01:58 (T03), at home and with full HP.
            var later = new CampRun(CampKind.Fang, new Vec2(500, 600)).Put(1, 1500, 600).Until(840).Step((1, 2400));
            Assert.Equal((840, Died), later.Kinds.Last());
            Assert.Equal(0, later.State.Hp);
            later.Until(3540);
            Assert.False(later.State.IsHere);
            later.Step();
            Assert.Equal((3540, Spawned), later.Kinds.Last());
            Assert.Equal((new Vec2(500, 600), 2400, CampMode.Calm), (later.Place, later.State.Hp, later.State.Mode));

            // The last death that still brings one back, and the first that does not.
            var last = new CampRun(CampKind.Ember).Put(1, 1000, 0).Until(24_299).Step((1, 3000)).Until(28_000);
            Assert.Equal(new[] { (300, Spawned), (24_299, Died), (26_999, Spawned), (27_000, Removed) }, last.Kinds);
            var never = new CampRun(CampKind.Ember).Put(1, 1000, 0).Until(24_300).Step((1, 3000)).Until(28_000);
            Assert.Equal(new[] { (300, Spawned), (24_300, Died) }, never.Kinds);
        }

        [Fact]
        public void Picks_its_target()
        {
            // Two heroes stand on top of it for a minute, and nothing happens.
            var calm = new CampRun(CampKind.Fang).Put(1, 500, 0).Put(4, -500, 0).Until(2100);
            Assert.Equal(new[] { (300, Spawned) }, calm.Kinds);
            Assert.Equal(CampMode.Calm, calm.State.Mode);

            // The first attacker, even with a bigger one standing by. Ticks 2100 and 2110 count up to 2219 and 2229.
            calm.Step((4, 50));
            Assert.Equal((2100, Woke, 4), (calm.Log.Last().Tick, calm.Log.Last().Event.Kind, calm.Log.Last().Event.HeroId));
            Assert.Equal(4, calm.Step().State.TargetId);

            // More damage takes it over. Several hits add up.
            calm.Until(2110).Step((1, 30));
            Assert.Equal(4, calm.Step().State.TargetId);
            calm.Step((1, 21));
            Assert.Equal(1, calm.Step().State.TargetId); // 51 against 50

            // The 30 of tick 2110 count up to 2229, then the 21 of tick 2112 up to 2231. Hero 4 hits for 40 at 2200.
            calm.Until(2200).Step((4, 40));
            Assert.Equal(4, calm.Step().State.TargetId); // 90 against 51
            calm.Until(2220);
            Assert.Equal(4, calm.State.TargetId);
            Assert.Equal(1, calm.Step().State.TargetId); // the 50 are gone: 40 against 51
            calm.Until(2230);
            Assert.Equal(1, calm.State.TargetId);
            Assert.Equal(4, calm.Step().State.TargetId); // 40 against 21

            // Equal damage: the nearest to the camp, not to its home.
            var even = new CampRun(CampKind.Ember).Put(1, 3000, 0).Put(2, 0, 2999).Put(3, 0, 1).Put(5, -2999, 0).Until(300);
            even.Step((1, 100), (2, 60), (5, 100), (2, 40), (3, 99));
            Assert.Equal(2, even.Step().State.TargetId); // as near as hero 5, see Fair_ties
            even.Place = new Vec2(-1, 0);
            Assert.Equal(5, even.Step().State.TargetId);
            even.Place = new Vec2(10, 0);
            Assert.Equal(1, even.Step().State.TargetId);
            even.Place = default;

            // Only the living inside the ring. The edge counts, and it is measured from the home.
            even.Put(2, 0, 4000).Put(5, -3000, 0, alive: false).Put(1, 4001, 0);
            Assert.Equal(2, even.Step().State.TargetId);
            even.Place = new Vec2(3500, 0);
            Assert.Equal(2, even.Step().State.TargetId);
            even.Place = default;
            even.Put(2, 0, 4001);
            Assert.Equal(3, even.Step().State.TargetId); // 99 is the most that is left
            even.Put(2, 0, 4000);
            Assert.Equal(2, even.Step().State.TargetId);
        }

        [Fact]
        public void Attack_patterns()
        {
            // Fang: the first tell one period after the first hit, then every 60 ticks, from exactly 2.2 m. It lands 15 ticks later.
            var fang = Fight(CampKind.Fang, 2200, 0, until: 550);
            Assert.Equal(new[] { 360, 420, 480, 540 }, fang.TicksOf(BiteStarted));
            Assert.Equal(new[] { 375, 435, 495 }, fang.TicksOf(Bite));
            Assert.All(fang.Of(Bite), e => Assert.Equal((1, 40), (e.HeroId, e.Damage)));
            Assert.Equal((default, 555), (fang.Place, fang.State.Tell!.Value.LandTick));

            // Out of reach when it is ready: it follows at 3 m/s, 100 mm per tick, and starts as soon as it can.
            var late = new CampRun(CampKind.Fang).Put(1, 1000, 0).Until(300).Step((1, 1)).Until(360).Put(1, 3201, 0).Step((1, 1));
            Assert.Equal((new Vec2(3201, 0), 3000), (late.Walk!.Value.Goal, late.Walk.Value.MmPerSec));
            late.Until(380);
            Assert.Equal(new[] { 371 }, late.TicksOf(BiteStarted)); // 1001 mm too far: eleven steps, on ticks 360 to 370
            Assert.Equal(new Vec2(1100, 0), late.Place);
            Assert.Null(late.Walk);

            // It stands still during the tell, and bites whoever is still within 2.8 m of it. 0.2 m back is not enough. Then it follows again.
            foreach (var (x, lands) in new[] { (2200, true), (2400, true), (2800, true), (2801, false), (3999, false) })
            {
                var back = Fight(CampKind.Fang, 2200, 0, until: 361).Put(1, x, 0);
                while (back.Tick < 375)
                {
                    back.Step();
                    Assert.Equal(default, back.Place);
                }
                back.Step();
                Assert.Equal((375, lands ? Bite : BiteMissed), back.Kinds.Last());
                Assert.Equal(x > 2200, back.Walk.HasValue);
            }

            // It is meant for the one it began with. Another may have hurt it more by then. If he dies nothing comes of it, and the next bite is on time.
            var other = Fight(CampKind.Fang, 2000, 0, until: 361).Put(4, -500, 0).Step((4, 500)).Until(376);
            Assert.Equal((4, 1), (other.State.TargetId, other.Of(Bite).Single().HeroId));
            var died = Fight(CampKind.Fang, 2000, 0, until: 361).Put(4, -500, 0).Step((4, 500)).Put(1, 2000, 0, alive: false).Until(422);
            Assert.Equal(new[] { (375, TellStopped), (420, BiteStarted) }, died.Kinds.TakeLast(2));
            Assert.Equal(4, died.Of(BiteStarted).Last().HeroId);

            // The way out: circle around it at 5 m/s, near the edge of the ring. It cuts the corner, and what it starts never lands.
            var circled = new CampRun(CampKind.Fang).Put(1, 3800, 0).Until(300);
            for (int i = 0; i < 1200; i++)
            {
                double angle = i * (5.0 / 30 / 3.8);
                circled.Put(1, (int)(3800 * Math.Cos(angle)), (int)(3800 * Math.Sin(angle)));
                if (i % 30 == 0) circled.Step((1, 1));
                else circled.Step();
            }
            Assert.Equal(CampMode.Fighting, circled.State.Mode);
            Assert.Empty(circled.TicksOf(Bite));

            // Shell: the tell every 90 ticks, the slam 21 later, on everybody within 3 m of the circle, first hit or not.
            var shell = new CampRun(CampKind.Shell).Put(1, 1000, 0).Put(2, 0, 3000).Put(3, 0, 3001).Put(4, -3000, 0).Put(5, 0, 1, alive: false);
            Fight(shell, until: 520);
            Assert.Equal(new[] { 390, 480 }, shell.TicksOf(SlamStarted));
            Assert.Equal(new[] { 411, 501 }, shell.TicksOf(SlamLanded));
            Assert.Equal(new[] { (411, 1), (411, 2), (411, 4), (501, 1), (501, 2), (501, 4) },
                shell.Log.Where(x => x.Event.Kind == SlamHit).Select(x => (x.Tick, x.Event.HeroId)));
            Assert.All(shell.Of(SlamHit), e => Assert.Equal(60, e.Damage));

            // It stands still during the tell, and the circle stays where it was shown. He walks 2.1 m in the 0.7 s.
            var dodge = new CampRun(CampKind.Shell).Put(1, 1000, 0).Until(300).Step((1, 1)).Until(390).Step((1, 1));
            Assert.Equal(new Vec2(0, 0), dodge.Of(SlamStarted).Single().Place);
            for (int i = 1; i <= 21; i++)
            {
                Assert.Equal((new Vec2(0, 0), 411), (dodge.State.Tell!.Value.Place, dodge.State.Tell.Value.LandTick));
                Assert.Null(dodge.Walk);
                dodge.Put(1, 1000 + i * 100, 0).Step();
            }
            Assert.Equal(new[] { 411 }, dodge.TicksOf(SlamLanded));
            Assert.Empty(dodge.TicksOf(SlamHit));
            Assert.Null(dodge.State.Tell);
            Assert.Equal(new Vec2(3100, 0), dodge.Walk!.Value.Goal);
            var pushed = new CampRun(CampKind.Shell).Put(1, 2000, 0).Until(300).Step((1, 1)).Until(391);
            pushed.Place = new Vec2(-1500, 0);
            pushed.Until(412);
            Assert.Equal((1, new Vec2(0, 0)), (pushed.Of(SlamHit).Single().HeroId, pushed.Of(SlamHit).Single().Place));

            // After a chase the circle is where it stands, not at its home. It came 900 mm nearer. Hero 2 is 3001 mm away from there, hero 3 3000.
            var chased = new CampRun(CampKind.Shell).Put(1, 3900, 0).Put(2, -2101, 0).Put(3, 900, 3000)
                .Until(300).Step((1, 1)).Until(389).Step((1, 1)).Until(412);
            Assert.Equal(new[] { (390, SlamStarted), (411, SlamLanded), (411, SlamHit), (411, SlamHit) }, chased.Kinds.Where(x => x.Item1 >= 390));
            Assert.Equal(new Vec2(900, 0), chased.Of(SlamStarted).Single().Place);
            Assert.Equal(new Vec2(900, 0), chased.Of(SlamLanded).Single().Place);
            Assert.Equal(new[] { (1, new Vec2(900, 0)), (3, new Vec2(900, 0)) }, chased.Of(SlamHit).Select(e => (e.HeroId, e.Place)));

            // Ember: a tell every 75 ticks, and 15 later the shot.
            var ember = Fight(CampKind.Ember, 0, 4000, until: 530);
            Assert.Equal(new[] { 375, 450, 525 }, ember.TicksOf(BoltStarted));
            Assert.Equal(new[] { 390, 465 }, ember.TicksOf(BoltLeft));
            Assert.All(ember.Of(BoltLeft), e => Assert.Equal((1, 50, new Vec2(0, 0), 0, 1_000_000),
                (e.HeroId, e.Damage, e.Place, e.Direction.X, e.Direction.Y)));
            // From exactly 6 m, which only happens when it is not at home.
            var far = Fight(CampKind.Ember, 0, 4000, until: 375).Put(1, 4000, 0);
            far.Place = new Vec2(-2001, 0);
            Assert.Empty(far.Step().TicksOf(BoltStarted));
            Assert.Equal(new[] { 376 }, far.Step().TicksOf(BoltStarted)); // one step of 100 mm nearer

            // It aims when it leaves, from where it stands to where he is then: 2.4 m east and 3.2 m north. He may have left the ring.
            foreach (var (hero, east, north) in new[] { (new Vec2(2400, 2200), 600_000, 800_000), (new Vec2(0, 5000), 0, 1_000_000) })
            {
                var moved = Fight(CampKind.Ember, 0, 3000, until: 380).Put(1, hero.X, hero.Y);
                moved.Place = new Vec2(0, -1000);
                var bolt = moved.Until(391).Of(BoltLeft).Single();
                Assert.Equal((1, new Vec2(0, -1000), east, north), (bolt.HeroId, bolt.Place, bolt.Direction.X, bolt.Direction.Y));
            }
            // At a dead one it does not shoot.
            Assert.Equal((390, TellStopped), Fight(CampKind.Ember, 0, 3000, until: 380).Put(1, 0, 3000, alive: false).Until(400).Kinds.Last());

            // A hero exactly on top of it is shot at to the north, on either half.
            Assert.Equal((0, 1_000_000), Fight(CampKind.Ember, 0, 0, until: 391).Of(BoltLeft).Select(e => (e.Direction.X, e.Direction.Y)).Single());
        }

        [Fact]
        public void Gives_up_and_heals()
        {
            // Hit once at 310. That is remembered up to 429, so 430 is the first tick without a target, and 459 the thirtieth.
            var left = new CampRun(CampKind.Fang).Put(1, 1500, 0).Until(310).Step((1, 700)).Until(459);
            Assert.Equal((CampMode.Fighting, 1700, 1), (left.State.Mode, left.State.Hp, left.State.Patience));
            left.Step();
            Assert.Equal(new[] { (300, Spawned), (310, Woke), (370, BiteStarted), (385, Bite), (459, GaveUp), (459, GotHome) }, left.Kinds);
            Assert.Equal((CampMode.Calm, 2400, 0, 30), (left.State.Mode, left.State.Hp, left.State.TargetId, left.State.Patience));
            Assert.Empty(left.State.Damage);

            // Stepping out and in: it adds up. Out for 20 ticks, in for some, and out for 10 is too much unless he stays for 60 in a row.
            foreach (var (inside, givesUp) in new[] { (1, true), (30, true), (59, true), (60, false), (100, false) })
            {
                var steps = new CampRun(CampKind.Shell).Put(1, 4000, 0).Until(330).Step((1, 10)).Put(1, 4001, 0).Until(351);
                Assert.Equal(10, steps.State.Patience);
                steps.Put(1, 4000, 0).Step((1, 10));
                while (steps.Tick < 351 + inside) steps.Step(steps.Tick % 60 == 0 ? new[] { (1, 1) } : new (int, int)[0]);
                Assert.Equal(givesUp ? 10 : 30, steps.State.Patience);
                steps.Put(1, 4001, 0).Until(351 + inside + 10);
                Assert.Equal(givesUp ? new[] { 351 + inside + 9 } : new int[0], steps.TicksOf(GaveUp));
            }

            // T03: at 4.0 m it still fights, at 4.1 m it turns at once. Home is 4100 mm away at 200 mm per tick: 21 steps.
            var home = new Vec2(-27_000, 13_000);
            var dragged = new CampRun(CampKind.Shell, home).Put(1, -27_000, 16_000).Until(400).Step((1, 1500));
            dragged.Place = new Vec2(-27_000, 17_000);
            dragged.Step();
            Assert.Equal(CampMode.Fighting, dragged.State.Mode);
            dragged.Place = new Vec2(-27_000, 17_100);
            dragged.Step();
            Assert.Equal((402, GaveUp), dragged.Kinds.Last());
            Assert.Equal((home, 6000), (dragged.Walk!.Value.Goal, dragged.Walk.Value.MmPerSec));

            // Nothing hurts it on the way, it attacks nobody, and it does not turn around.
            for (int tick = 403; tick < 423; tick++)
            {
                dragged.Put(1, dragged.Place.X, dragged.Place.Y).Step((1, 600));
                Assert.Equal((CampMode.Returning, 1200, false), (dragged.State.Mode, dragged.State.Hp, dragged.State.CanBeHurt));
            }
            Assert.Equal(home, dragged.Place);
            dragged.Step((1, 600)); // home on this tick: full first, then hit, and that is a new fight
            Assert.Equal(new[] { (300, Spawned), (400, Woke), (402, GaveUp), (423, GotHome), (423, Woke) }, dragged.Kinds);
            Assert.Equal((2100, 513), (dragged.State.Hp, dragged.State.ReadyTick)); // 90 ticks after the new hit

            // A tell that has begun ends with the fight.
            var cut = new CampRun(CampKind.Shell).Put(1, 1000, 0).Until(300).Step((1, 1)).Until(395);
            Assert.NotNull(cut.State.Tell);
            cut.Place = new Vec2(0, 4001);
            cut.Until(600);
            Assert.Empty(cut.TicksOf(SlamLanded));

            // Nudged without a fight, it walks back to its place and can be hurt.
            var nudged = new CampRun(CampKind.Fang).Until(301);
            nudged.Place = new Vec2(200, 0);
            nudged.Step();
            Assert.Equal((new Vec2(0, 0), 3000, true), (nudged.Walk!.Value.Goal, nudged.Walk.Value.MmPerSec, nudged.State.CanBeHurt));
            Assert.Null(nudged.Step().Step().Walk);
        }

        [Fact]
        public void Kneels_when_blocked()
        {
            // Blocked on 375. It kneels on the 60 ticks after that, 376 to 435, and takes double. Nothing else: no walk, no attack.
            var run = Fight(CampKind.Fang, 2200, 0, until: 376).Block();
            Assert.Equal((CampMode.Kneeling, 436, 20_000, true), (run.State.Mode, run.State.UpTick, run.State.TakenBp, run.State.CanBeHurt));
            run.Put(1, 3500, 0);
            while (run.Tick < 436)
            {
                run.Step(run.Tick == 400 ? new[] { (1, 1) } : new (int, int)[0]);
                Assert.Equal((CampMode.Kneeling, 20_000), (run.State.Mode, run.State.TakenBp));
                Assert.Null(run.Walk);
            }
            // It stands on 436 and follows. It attacks from 451 on, although it was ready on 420.
            run.Step();
            Assert.Equal((CampMode.Fighting, 10_000, 451), (run.State.Mode, run.State.TakenBp, run.State.ReadyTick));
            Assert.NotNull(run.Walk);
            Assert.Equal(451, run.Put(1, 1000, 0).Until(460).TicksOf(BiteStarted).Last());

            // Shell would be ready on 390 + 90 = 480. Blocked on 411 it is up on 472, and that and 15 is later. Blocked on 394 it is up on 455, and 480 stays.
            Assert.Equal(487, Fight(CampKind.Shell, 1000, 0, until: 412).Block().State.ReadyTick);
            Assert.Equal(480, Fight(CampKind.Shell, 1000, 0, until: 395).Block().State.ReadyTick);

            // Its patience stands still: 20 gone before, and after it 10 more are left.
            var waits = new CampRun(CampKind.Ember).Put(1, 1000, 0).Until(330).Step((1, 1)).Put(1, 4001, 0).Until(351).Block();
            Assert.Equal(10, waits.Until(411).State.Patience);
            Assert.Equal(new[] { 420 }, waits.Until(430).TicksOf(GaveUp));

            // So does the time he has held it: 29 ticks before, 31 more after it stands, and only then is its patience full again.
            var holds = new CampRun(CampKind.Ember).Put(1, 1000, 0).Until(330).Step((1, 1)).Put(1, 4001, 0).Until(351).Put(1, 1000, 0).Step((1, 1)).Until(380);
            Assert.Equal((10, 29), (holds.State.Patience, holds.State.HeldTicks));
            Assert.Equal((10, 29), (holds.Block().State.Patience, holds.State.HeldTicks));
            Assert.Equal((10, 29), (holds.Until(440).State.Patience, holds.State.HeldTicks));
            Assert.Equal((10, 59), (holds.Until(470).State.Patience, holds.State.HeldTicks));
            Assert.Equal((30, 60), (holds.Step().State.Patience, holds.State.HeldTicks));

            // A tell that runs stops. Whoever kneels already gets up when he would have. Whoever sleeps, goes home or is dead does nothing.
            var telling = Fight(CampKind.Shell, 1000, 0, until: 395);
            Assert.NotNull(telling.State.Tell);
            Assert.Null(telling.Block().State.Tell);
            Assert.Empty(telling.Until(450).TicksOf(SlamLanded));
            Assert.Equal(455, telling.Block().State.UpTick);
            var calm = new CampRun(CampKind.Fang).Until(301);
            Assert.Same(calm.State, calm.State.Break(300));
            Assert.Throws<ArgumentOutOfRangeException>(() => calm.State.Break(301));
            var dead = Fight(CampKind.Fang, 1000, 0, until: 310).Step((1, 5000));
            Assert.Same(dead.State, dead.State.Break(310));
        }

        [Fact]
        public void Fair_ties()
        {
            // One of each team, equal damage, equally far. Without a target it takes the intruder: blue in the east, red in the west.
            foreach (var (x, owner, intruder) in new[] { (-27_000, 1, 4), (27_000, 4, 1), (-27_000, 3, 4), (27_000, 6, 1), (-27_000, 1, 6) })
                foreach (bool ownerFirst in new[] { true, false })
                {
                    CampRun Tie() => new CampRun(CampKind.Ember, new Vec2(x, 0)).Put(owner, x + 2000, 0).Put(intruder, x - 2000, 0);
                    var tie = Tie().Until(300).Step(ownerFirst ? new[] { (owner, 9), (intruder, 9) } : new[] { (intruder, 9), (owner, 9) }).Step();
                    Assert.Equal(intruder, tie.State.TargetId);
                    // It keeps whom it has.
                    var kept = Tie().Until(300).Step((owner, 9)).Step((intruder, 9)).Step();
                    Assert.Equal(owner, kept.State.TargetId);
                    // One millimetre or one point of damage more decides before all that.
                    kept.Put(intruder, x - 1999, 0).Step();
                    Assert.Equal(intruder, kept.State.TargetId);
                    kept.Step((owner, 1)).Step();
                    Assert.Equal(owner, kept.State.TargetId);
                }
            // Two of one team: the lowest seat, on both sides.
            foreach (var (first, second) in new[] { (1, 3), (4, 6) })
                Assert.Equal(first, new CampRun(CampKind.Ember, new Vec2(-27_000, 0)).Put(second, -25_000, 0).Put(first, -29_000, 0).Until(300).Step((second, 9), (first, 9)).Step().State.TargetId);
        }

        [Fact]
        public void Kill_restores()
        {
            Assert.Equal(656, CampNumbers.HpAfterKill(500, 1300)); // 12% of 1300 is 156
            Assert.Equal(1300, CampNumbers.HpAfterKill(1144, 1300));
            Assert.Equal(1300, CampNumbers.HpAfterKill(1145, 1300));
            Assert.Equal(1300, CampNumbers.HpAfterKill(1300, 1300));
            Assert.Equal(112, CampNumbers.HpAfterKill(1, 925)); // exactly 111, no rounding up from 1
            Assert.Equal(120, CampNumbers.HpAfterKill(1, 999)); // 119.88 rounds down
            Assert.Equal(0, CampNumbers.HpAfterKill(0, 1300)); // the dead stay dead
            Assert.Equal(int.MaxValue, CampNumbers.HpAfterKill(int.MaxValue - 1, int.MaxValue));

            // The killer is whoever takes the last HP, not who did the most. What lands after it changes nothing.
            var run = new CampRun(CampKind.Fang).Put(1, 1000, 0).Put(4, -1000, 0).Until(300).Step((1, 2399)).Step((4, 1), (1, 500));
            Assert.Equal(new[] { 4 }, run.Of(Died).Select(e => e.HeroId));
            Assert.Equal((0, false, 3001), (run.State.Hp, run.State.IsHere, run.State.SpawnTick));
        }

        [Fact]
        public void Timers_are_earned()
        {
            // The first spawn is a rule of the game, so both teams know it.
            var run = new CampRun(CampKind.Fang).Put(1, 1000, 0);
            Assert.Equal((CampTimerKind.Returns, 300), Timer(run, Team.Blue));
            run.Until(300);
            Assert.Equal((CampTimerKind.Returns, 300), Timer(run, Team.Red));
            run.Step();
            Assert.Equal((CampTimerKind.Standing, 0), Timer(run, Team.Blue));
            Assert.Equal((CampTimerKind.Standing, 0), Timer(run, Team.Red));

            // Blue sees it die at 1000. Red does not, and its map does not give it away.
            run.BlueSees = true;
            run.Until(1000).Step((1, 2400));
            Assert.Equal((CampTimerKind.Returns, 3700), Timer(run, Team.Blue));
            Assert.Equal((CampTimerKind.Standing, 0), Timer(run, Team.Red));

            // Red finds the empty place at 1500, leaves again, and still does not know when.
            run.Until(1500);
            run.RedSees = true;
            run.Step();
            Assert.Equal((CampTimerKind.Unknown, 0), Timer(run, Team.Red));
            run.RedSees = false;
            run.BlueSees = false;
            run.Until(3700);
            Assert.Equal((CampTimerKind.Returns, 3700), Timer(run, Team.Blue));

            // Back at 3700. Blue counted, red has to look.
            run.Until(3800);
            Assert.Equal((CampTimerKind.Standing, 0), Timer(run, Team.Blue));
            Assert.Equal((CampTimerKind.Unknown, 0), Timer(run, Team.Red));
            run.RedSees = true;
            run.Step();
            Assert.Equal((CampTimerKind.Standing, 0), Timer(run, Team.Red));

            // Now only red sees it die, at 3801. Blue comes to the empty place later.
            run.Step((1, 2400));
            Assert.Equal((CampTimerKind.Standing, 0), Timer(run, Team.Blue));
            Assert.Equal((CampTimerKind.Returns, 6501), Timer(run, Team.Red));
            run.BlueSees = true;
            run.Step();
            Assert.Equal((CampTimerKind.Unknown, 0), Timer(run, Team.Blue));
            Assert.Equal((CampTimerKind.Returns, 6501), Timer(run, Team.Red)); // seeing the empty place takes nothing away

            // A death after 13:30 brings nothing back. At 15:00 that is true for everybody.
            run.RedSees = false;
            run.Until(24_300).Step((1, 2400));
            Assert.Equal((CampTimerKind.Over, 0), Timer(run, Team.Blue));
            Assert.Equal((CampTimerKind.Standing, 0), Timer(run, Team.Red));
            run.Until(27_000);
            Assert.Equal((CampTimerKind.Standing, 0), Timer(run, Team.Red));
            run.Step();
            Assert.Equal((CampTimerKind.Over, 0), Timer(run, Team.Red));

            static (CampTimerKind, int) Timer(CampRun run, Team team)
            {
                var timer = run.State.TimerFor(team);
                return (timer.Kind, timer.ReturnTick);
            }
        }

        [Fact]
        public void First_route_fixture()
        {
            // T02 with the new camps: hits of 130 land at the end of every second. Between two camps the hero walks for 5 s.
            var (blue, blueCamps) = Route(Team.Blue, detourTicks: 0);
            Assert.Equal(new[] { 870, 1650, 2520 }, blue); // 0:29, 0:55, 1:24
            var (red, redCamps) = Route(Team.Red, detourTicks: 720); // 24 s
            Assert.Equal(new[] { 870, 2370, 3240 }, red); // 0:29, 1:19, 1:48

            // 1:24 and 1:48, counting 80 gold for each kill up to then.
            Assert.Equal((240, 160), (Gold(blue, 2520), Gold(red, 2520)));
            Assert.Equal((240, 240), (Gold(blue, 3240), Gold(red, 3240)));

            // 1:59, 2:25, 2:54 against 1:59, 2:49, 3:18.
            Assert.Equal(new[] { 3570, 4350, 5220 }, blueCamps.Select(c => c.Until(6000).TicksOf(Spawned)[1]));
            Assert.Equal(new[] { 3570, 5070, 5940 }, redCamps.Select(c => c.Until(6000).TicksOf(Spawned)[1]));

            static int Gold(int[] kills, int tick) => kills.Count(k => k <= tick) * 80;
        }

        private static (int[] Kills, CampRun[] Camps) Route(Team team, int detourTicks)
        {
            int side = team == Team.Blue ? 1 : -1, hero = team == Team.Blue ? 2 : 5;
            var camps = new[]
            {
                new CampRun(CampKind.Fang, new Vec2(-27_000 * side, 13_000)),
                new CampRun(CampKind.Shell, new Vec2(-39_000 * side, 0)),
                new CampRun(CampKind.Ember, new Vec2(-27_000 * side, -13_000)),
            };
            int current = 0, start = 300;
            for (int tick = 0; tick < 3500; tick++)
            {
                for (int i = 0; i < 3; i++)
                {
                    var home = camps[i].State.Home;
                    bool fights = i == current && tick >= start;
                    if (fights) camps[i].Put(hero, home.X + 1000 * side, home.Y);
                    else camps[i].Put(hero, -68_000 * side, 0);
                    if (fights && tick > start && (tick - start) % 30 == 0) camps[i].Step((hero, 130));
                    else camps[i].Step();
                }
                if (current < 3 && camps[current].TicksOf(Died).Length > 0)
                {
                    start = tick + 150 + (current == 0 ? detourTicks : 0);
                    current++;
                }
            }
            return (camps.SelectMany(c => c.TicksOf(Died)).ToArray(), camps);
        }

        /// <summary>
        /// Whoever sees the empty home learns that it is empty, and not whether the camp is dead or fights someone out of sight nearby. Otherwise the
        /// map would tell of a fight that nobody has seen.
        /// </summary>
        [Fact]
        public void An_empty_home_does_not_tell_of_a_fight()
        {
            CampTimer[] Look(bool dies)
            {
                var run = new CampRun(CampKind.Fang) { BlueSeesHome = false }.Put(1, 3_000, 0).Until(400).Step((1, dies ? 2_400 : 10));
                run.Place += new Vec2(2_500, 0);
                run.Until(410);
                Assert.Equal(!dies, run.State.IsHere);
                Assert.NotEqual(run.State.Home, run.Place);
                var before = run.State.TimerFor(Team.Blue);
                run.BlueSeesHome = true;
                run.Step();
                var found = run.State.TimerFor(Team.Blue);
                run.BlueSeesHome = false;
                run.Step();
                var after = run.State.TimerFor(Team.Blue);
                if (dies) return new[] { before, found, after };
                // Whoever sees it knows more again, wherever it is.
                run.BlueSees = true;
                run.Step();
                Assert.Equal(CampTimerKind.Standing, run.State.TimerFor(Team.Blue).Kind);
                return new[] { before, found, after };
            }
            Assert.Equal(new[] { CampTimerKind.Standing, CampTimerKind.Unknown, CampTimerKind.Unknown }, Look(dies: false).Select(t => t.Kind));
            Assert.Equal(Look(dies: true), Look(dies: false));
        }

        [Fact]
        public void Mirror_and_state()
        {
            // A match full of nonsense for each kind, and the same with the teams and the sides of the map swapped.
            var states = new Dictionary<string, ulong>();
            var seen = new HashSet<CampEventKind>();
            for (int seed = 1; seed <= 3; seed++)
            {
                var random = new Random(seed);
                var kind = (CampKind)(1 + seed % 3);
                var home = new Vec2(-27_000, 13_000);
                CampState state = new CampState(kind, home), mirrored = new CampState(kind, Swap(home));
                Vec2 place = home;
                var places = new Vec2[6];
                for (int tick = 0; tick < 27_100; tick++)
                {
                    if (tick % 40 == 0)
                    {
                        int spread = random.Next(3) == 0 ? 6000 : 2500;
                        for (int i = 0; i < 6; i++) places[i] = home + new Vec2(random.Next(-spread, spread), random.Next(-spread, spread));
                    }
                    if (random.Next(1500) == 0) place = home + new Vec2(random.Next(-5000, 5000), random.Next(-2000, 2000));
                    var heroes = Enumerable.Range(0, 6).Select(i => new CampHero(i + 1, places[i], random.Next(300) > 0)).ToArray();
                    var swapped = heroes.Select(h => new CampHero(SwapId(h.Id), Swap(h.Place), h.IsAlive)).OrderBy(h => h.Id).ToArray();
                    bool blueSees = random.Next(3) == 0, redSees = random.Next(3) == 0;
                    CampSight blue = new(blueSees, blueSees || tick % 7 == 0), red = new(redSees, redSees || tick % 11 == 0);

                    var turn = Both(s => s.Act(tick, place, heroes, blue, red),
                        s => s.Act(tick, Swap(place), swapped, red, blue));
                    if (turn.Events.Any(e => e.Kind == Spawned)) place = home;
                    if (turn.Walk is CampWalk walk)
                    {
                        var way = walk.Goal - place;
                        int step = walk.MmPerSec / 30;
                        place = way.LengthSquared <= step * step ? walk.Goal : place + Direction.From(way).Offset(step);
                    }
                    if (!state.IsHere || tick % 600 > 400) continue; // breaks, so that it gives up now and then
                    for (int n = random.Next(12) == 0 ? random.Next(1, 4) : 0; n > 0; n--)
                    {
                        int hero = random.Next(1, 7), damage = random.Next(1, 60);
                        Both(s => s.Hit(tick, hero, damage, blueSees, redSees),
                            s => s.Hit(tick, SwapId(hero), damage, redSees, blueSees));
                    }
                    if (random.Next(400) == 0) (state, mirrored) = (state.Break(tick), mirrored.Break(tick));
                }

                CampTurn Both(Func<CampState, CampTurn> play, Func<CampState, CampTurn> playSwapped)
                {
                    var saved = state;
                    bool check = random.Next(10) == 0; // slow, so not every time
                    ulong before = check ? Checksum(saved) : 0;
                    CampTurn turn = play(state), other = playSwapped(mirrored);
                    if (turn.Events.Count + other.Events.Count > 0)
                        Assert.Equal(turn.Events.Select(e => Plain(e, true)).OrderBy(x => x), other.Events.Select(e => Plain(e, false)).OrderBy(x => x));
                    if (Signs(turn, true) != Signs(other, false)) // Assert.Equal alone is too slow for every tick
                        Assert.Equal(Signs(turn, true), Signs(other, false));

                    // A save is not touched by what comes after it, and goes on in the same way.
                    if (check)
                    {
                        Assert.Equal(before, Checksum(saved));
                        Assert.Equal(Checksum(turn.Next), Checksum(play(saved).Next));
                    }
                    state = turn.Next;
                    mirrored = other.Next;
                    seen.UnionWith(turn.Events.Select(e => e.Kind));
                    if (turn.Events.Count > 0) Remember(state);
                    return turn;
                }
            }
            Assert.Equal(Enum.GetValues<CampEventKind>().OrderBy(k => k), seen.OrderBy(k => k));

            // States that differ in one thing only.
            foreach (var kind in Enum.GetValues<CampKind>())
            foreach (var home in new[] { new Vec2(1, 2), new Vec2(2, 1) })
            foreach (var (blue, red) in new[] { (false, false), (true, false), (false, true), (true, true) })
            {
                var run = new CampRun(kind, home) { BlueSees = blue, RedSees = red }.Put(1, 1, 1).Put(4, 1, 1);
                Remember(run.State);
                Remember(run.Until(301).State);
                Remember(run.State.Hit(300, 1, 10, blue, red).Next);
                Remember(run.State.Hit(300, 4, 10, blue, red).Next);
                Remember(run.State.Hit(300, 1, 11, blue, red).Next);
                Remember(run.State.Hit(300, 1, 5000, blue, red).Next);
            }

            // Different states, different checksums.
            Assert.True(states.Count > 300, $"Only {states.Count} states.");
            Assert.Equal(states.Count, states.Values.Distinct().Count());

            // Three fields that hardly ever differ alone, so each gets two states where nothing else does.
            // The next attack: one bit at 360, the other could not reach.
            CampRun bit = Woken().Until(360).Step(), missed = Woken().Until(360).Put(1, 2201, 0).Step();
            Assert.Equal((420, 360), (bit.State.ReadyTick, missed.State.ReadyTick));
            Assert.NotEqual(Checksum(bit.State), Checksum(missed.State));

            // Its patience, and how long it has had a target.
            CampRun lost = Woken().Until(310).Put(1, 4001, 0).Until(312), lostLater = Woken().Until(311).Put(1, 4001, 0).Until(312);
            Assert.Equal((28, 29), (lost.State.Patience, lostLater.State.Patience));
            Assert.NotEqual(Checksum(lost.State), Checksum(lostLater.State));
            CampRun held = Woken().Until(312), heldAgain = Woken().Until(303).Put(1, 4001, 0).Until(304).Put(1, 1000, 0).Until(312);
            Assert.Equal((11, 8), (held.State.HeldTicks, heldAgain.State.HeldTicks));

            // When it stands up again.
            CampRun knelt = Woken().Until(310).Block().Until(312), kneltLater = Woken().Until(311).Block().Until(312);
            Assert.Equal((370, 371), (knelt.State.UpTick, kneltLater.State.UpTick));
            Assert.NotEqual(Checksum(knelt.State), Checksum(kneltLater.State));

            // The tick of its death, which only the checksum shows: too late to come back, and nobody saw it.
            CampRun died = Killed(24_300), diedLater = Killed(24_301);
            Assert.Equal(Dump(died.State), Dump(diedLater.State));
            Assert.NotEqual(Checksum(died.State), Checksum(diedLater.State));

            static CampRun Woken() => new CampRun(CampKind.Fang).Put(1, 1000, 0).Until(300).Step((1, 1));
            static CampRun Killed(int tick) => new CampRun(CampKind.Fang).Put(1, 1000, 0).Until(tick).Step((1, 2400)).Until(24_303);

            void Remember(CampState state) => states[Dump(state)] = Checksum(state);
        }

        [Fact]
        public void Odd_input_is_refused()
        {
            var none = Array.Empty<CampHero>();
            CampHero one = new CampHero(1, default, true), two = new CampHero(2, default, true);
            foreach (int kind in new[] { 0, 4, -1 })
            {
                Assert.Throws<ArgumentOutOfRangeException>(() => CampNumbers.Of((CampKind)kind));
                Assert.Throws<ArgumentOutOfRangeException>(() => new CampState((CampKind)kind, default));
            }
            Assert.Throws<ArgumentOutOfRangeException>(() => new CampHero(0, default, true));
            Assert.Throws<ArgumentOutOfRangeException>(() => CampNumbers.HpAfterKill(-1, 100));
            Assert.Throws<ArgumentOutOfRangeException>(() => CampNumbers.HpAfterKill(101, 100));
            Assert.Throws<ArgumentOutOfRangeException>(() => CampNumbers.HpAfterKill(0, 0));

            var run = new CampRun(CampKind.Fang).Put(1, 0, 0).Put(2, 0, 0).Until(301);
            var state = run.State;
            foreach (int tick in new[] { -1, 0, 300, 302 }) // repeated and skipped ones
                Assert.Throws<ArgumentOutOfRangeException>(() => state.Act(tick, default, none, default, default));
            Assert.Throws<ArgumentNullException>(() => state.Act(301, default, null!, default, default));
            Assert.Throws<ArgumentException>(() => state.Act(301, default, new[] { two, one }, default, default));
            Assert.Throws<ArgumentException>(() => state.Act(301, default, new[] { one, one }, default, default));
            Assert.Throws<ArgumentOutOfRangeException>(() => state.TimerFor((Team)2));
            foreach (int tick in new[] { -1, 299, 301 })
                Assert.Throws<ArgumentOutOfRangeException>(() => state.Hit(tick, 1, 1, false, false));
            Assert.Throws<ArgumentOutOfRangeException>(() => state.Hit(300, 0, 1, false, false));
            Assert.Throws<ArgumentOutOfRangeException>(() => state.Hit(300, 1, 0, false, false));

            // An attacker who is missing from the list. A hit on a camp that is not there.
            var hit = state.Hit(300, 1, 1, false, false).Next;
            Assert.Throws<ArgumentException>(() => hit.Act(301, default, new[] { two }, default, default));
            var early = new CampState(CampKind.Fang, default);
            Assert.Throws<ArgumentOutOfRangeException>(() => early.Hit(-1, 1, 1, false, false));
            early = early.Act(0, default, none, default, default).Next;
            Assert.Throws<InvalidOperationException>(() => early.Hit(0, 1, 1, false, false));
            var dead = state.Hit(300, 1, 2400, false, false).Next;
            Assert.Same(dead, dead.Hit(300, 1, 1, false, false).Next); // on the tick of the death it is only too late
            dead = dead.Act(301, default, none, default, default).Next;
            Assert.Throws<InvalidOperationException>(() => dead.Hit(301, 1, 1, false, false));
        }

        /// <summary>One hero stands still and hits once a second from the spawn on.</summary>
        private static CampRun Fight(CampKind kind, int x, int y, int until) => Fight(new CampRun(kind).Put(1, x, y), until);

        private static CampRun Fight(CampRun run, int until)
        {
            run.Until(300);
            while (run.Tick < until)
            {
                if (run.Tick % 30 == 0) run.Step((1, 1));
                else run.Step();
            }
            return run;
        }

        private static ulong Checksum(CampState state)
        {
            var hasher = new StateHasher();
            state.WriteTo(hasher);
            return hasher.Checksum;
        }

        private static Vec2 Swap(Vec2 place) => new Vec2(-place.X, place.Y);

        private static int SwapId(int id) => id == 0 ? 0 : id <= 3 ? id + 3 : id - 3;

        /// <summary>All of an event, as it is or with the sides swapped. Exact: not one millionth of a direction may differ.</summary>
        private static (CampEventKind, int, int, int, int, int, int) Plain(CampEvent e, bool swap) => swap
            ? (e.Kind, SwapId(e.HeroId), e.Damage, -e.Place.X, e.Place.Y, -e.Direction.X, e.Direction.Y)
            : (e.Kind, e.HeroId, e.Damage, e.Place.X, e.Place.Y, e.Direction.X, e.Direction.Y);

        /// <summary>The walk, the state and the timers, as they are or with the sides swapped.</summary>
        private static (int?, Vec2, int, CampMode, int, CampTimerKind, int, CampTimerKind, int) Signs(CampTurn turn, bool swap)
        {
            var goal = turn.Walk?.Goal ?? default;
            CampTimer first = turn.Next.TimerFor(swap ? Team.Red : Team.Blue), second = turn.Next.TimerFor(swap ? Team.Blue : Team.Red);
            return (turn.Walk?.MmPerSec, swap ? Swap(goal) : goal, turn.Next.Hp, turn.Next.Mode,
                swap ? SwapId(turn.Next.TargetId) : turn.Next.TargetId, first.Kind, first.ReturnTick, second.Kind, second.ReturnTick);
        }

        /// <summary>Every public property and field and both timers, down to plain numbers, so that a new one is in here by itself.</summary>
        private static string Dump(object? value)
        {
            if (value == null) return "-";
            if (value is IEnumerable list) return "[" + string.Join(" ", list.Cast<object>().Select(Dump)) + "]";
            var type = value.GetType();
            if (type.IsPrimitive || type.IsEnum) return value.ToString()!;
            const BindingFlags Own = BindingFlags.Public | BindingFlags.Instance;
            var parts = type.GetProperties(Own).Where(p => p.Name != nameof(Vec2.LengthSquared) && p.Name != nameof(Vec2.Length)).Select(p => Dump(p.GetValue(value)))
                .Concat(type.GetFields(Own).Select(f => Dump(f.GetValue(value))));
            if (value is CampState camp) parts = parts.Append(Dump(camp.TimerFor(Team.Blue))).Append(Dump(camp.TimerFor(Team.Red)));
            return "(" + string.Join(",", parts) + ")";
        }
    }
}
