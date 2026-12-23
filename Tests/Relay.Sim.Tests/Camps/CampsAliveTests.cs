using Relay.Sim;
using Relay.Sim.Tests.Combat;
using Relay.Sim.Tests.Loop;
using Relay.Sim.Tests.World;
using Xunit.Abstractions;
using static Relay.Sim.MatchEventKind;
using static Relay.Sim.SimEventKind;

namespace Relay.Sim.Tests.Camps
{
    /// <summary>
    /// The camps in the real loop. What they decide is in <see cref="CampTests"/>. Every match here is played on both halves at once, and
    /// <see cref="CampMatch"/> compares them after every tick.
    /// </summary>
    // Ticks are written out: 30 per second. Camps come at 300. An attack ordered on 301, the first tick on which they can be a target,
    // lands on 307.
    public class CampsAliveTests
    {
        private const int Fighter = 1, Friend = 0, Third = 2;
        private const int Fang = CampMatch.Fang, Shell = CampMatch.Shell, Ember = CampMatch.Ember;

        private readonly ITestOutputHelper _output;

        public CampsAliveTests(ITestOutputHelper output) => _output = output;

        /// <summary>Jinwoo with another punch.</summary>
        private static HeroDef Punching(int damage, int maxHp = 1_200) => new HeroDef(maxHp, 5_500, 500, new BasicAttackDef(damage, 2_000, 30, 6, 0),
            JinwooKit.Hero.Q, JinwooKit.Hero.W, JinwooKit.Hero.E, JinwooKit.Hero.R);

        // ---- 1. The first round is in HeroRouteTests, for all heroes

        // ---- 2. The attacks

        [Fact]
        public void Attacks_can_be_avoided()
        {
            Bites_can_be_avoided();
            Slams_can_be_avoided();
            Bolts_can_be_avoided();
        }

        /// <summary>One hit on tick 307 from 2 m west of its home, and then he only stands there.</summary>
        private static CampMatch Poke(int id, CampMatch? on = null)
        {
            var match = on ?? new CampMatch();
            var home = match.Of(id).Place;
            match.Place(Fighter, home.X - 2_000, home.Y).Until(301).Attack(Fighter, id).Until(308);
            Assert.Equal(new[] { (300, Spawned), (307, CampWoke) }, match.Told(id));
            Assert.Equal(CampMode.Fighting, match.Of(id).State.Mode);
            return match.Order(Fighter, Verb.Stop); // on hold he would hit whoever comes into reach
        }

        private static void Bites_can_be_avoided()
        {
            // Who stands there is bitten once: the tell a period after the first hit, on 367, and the bite 15 ticks later. After 4 s it has forgotten him.
            var match = Poke(Fang).Until(428);
            Assert.Equal(new[] { (382, Damage, 40) }, match.HitsOn(Fighter));
            Assert.Equal(1_160, match[Fighter].Hp);
            Assert.Equal(new Vec2(-27_000, 13_000), match.Of(Fang).Place);
            Assert.Equal((-Direction.Scale, 0), (match.Of(Fang).Facing.X, match.Of(Fang).Facing.Y));
            // The start of the attack for the screen, and the same id on the hit.
            var bite = match.Events.Where(e => e.SourceId == Fang).ToArray();
            Assert.Equal(new[] { (367, AttackStarted), (382, Damage) }, bite.Select(e => (e.Tick, e.Kind)));
            Assert.Single(bite.Select(e => e.CastId).Distinct());

            // He walks out of it. 0.8 m from where he stands are five steps, so 378 is the last tick for that. It bites the air.
            Assert.Equal(new[] { Miss }, WalkOut(on: 367));
            Assert.Equal(new[] { Miss }, WalkOut(on: 378));
            Assert.Equal(new[] { Damage }, WalkOut(on: 379));

            // Who circles around it near the edge of the ring is not bitten, although it is ready from 367 on.
            match = Poke(Fang);
            Circle(match, Fang, 3_700, until: 428);
            Assert.Empty(match.HitsOn(Fighter));
            Assert.Equal(CampMode.Fighting, match.Of(Fang).State.Mode);

            // Dead before it lands: nothing comes of it.
            match = Poke(Fang).Until(370).SetHp(Fighter, 0).Until(390);
            Assert.Equal(new[] { AttackStarted, AttackCancelled }, match.Events.Where(e => e.SourceId == Fang).Select(e => e.Kind));

            Guarding(Fang, lands: 382, damage: 40);

            static SimEventKind[] WalkOut(int on) => Poke(Fang).Until(on).Walk(Fighter, -30_500, 13_000).Until(383)
                .Events.Where(e => e.SourceId == Fang && e.Kind != AttackStarted).Select(e => e.Kind).ToArray();
        }

        private static void Slams_can_be_avoided()
        {
            // The tell on 307 + 90 = 397, and it lands 21 ticks later on everyone within 3 m, also on who never touched it.
            var match = Poke(Shell);
            match.Place(Friend, -39_000, 2_900).Place(Third, -39_000, -3_001).Until(398);
            var told = Assert.Single(match.Announcements, a => a.Kind == SlamStarted);
            Assert.Equal((397, Shell, new Vec2(-39_000, 0), 418), (told.Tick, told.UnitId, told.Place, told.Amount));
            int cast = Assert.Single(match.Events, e => e.SourceId == Shell).CastId;
            match.Until(419);
            Assert.Equal((418, new Vec2(-39_000, 0)), match.Announcements.Where(a => a.Kind == SlamLanded).Select(a => (a.Tick, a.Place)).Single());
            Assert.Equal(new[] { (418, Damage, 60) }, match.HitsOn(Fighter));
            Assert.Equal(new[] { (418, Damage, 60) }, match.HitsOn(Friend));
            Assert.Empty(match.HitsOn(Third));
            Assert.Equal(new[] { cast, cast, cast }, match.Events.Where(e => e.SourceId == Shell).Select(e => e.CastId));

            // He walks out of it. From 2 m away the last tick for that is 413: half a second after the tell.
            Assert.Empty(WalkOut(on: 398));
            Assert.Empty(WalkOut(on: 413));
            Assert.Equal(new[] { (418, Damage, 60) }, WalkOut(on: 414));

            Guarding(Shell, lands: 418, damage: 60);

            static (int, SimEventKind, int)[] WalkOut(int on) =>
                Poke(Shell).Until(on).Walk(Fighter, -46_000, 0).Until(420).HitsOn(Fighter);
        }

        private static void Bolts_can_be_avoided()
        {
            // The tell on 307 + 75 = 382, and it leaves on 397. From 2 m it arrives three ticks later.
            var match = Poke(Ember).Until(397);
            Assert.Empty(match.World.Projectiles);
            var bolt = Assert.Single(match.Until(398).World.Projectiles, p => p.OwnerId == Ember);
            Assert.Equal((new Vec2(-27_000, -13_000), 50, 12_000, 6_000, (Team?)null), (bolt.Origin, bolt.Shot.Damage, bolt.Shot.SpeedMmPerSec, bolt.Shot.RangeMm, bolt.TargetTeam));
            match.Until(420);
            Assert.Equal(new[] { (400, Damage, 50) }, match.HitsOn(Fighter));
            Assert.Empty(match.World.Projectiles);
            var shot = match.Events.Where(e => e.SourceId == Ember).ToArray();
            Assert.Equal(new[] { (382, AttackStarted), (400, Damage) }, shot.Select(e => (e.Tick, e.Kind)));
            Assert.Single(shot.Select(e => e.CastId).Distinct());

            // Close to it he has to keep moving: who circles is never hit, all the 4 s that it remembers him.
            match = Poke(Ember);
            Circle(match, Ember, 2_000, until: 428);
            Assert.Single(match.Events, e => e.SourceId == Ember && e.Kind == AttackStarted);
            Assert.Empty(match.HitsOn(Fighter));

            // From the edge of the ring he can wait until it has left, and then step aside. During the tell it still aims.
            Assert.Empty(StepAside(on: 398));
            Assert.Empty(StepAside(on: 402));
            Assert.Equal(new[] { (405, Damage, 50) }, StepAside(on: 404));

            // It flies on, and hits whoever stands behind him. Then it is gone, and a third one behind is safe.
            match = Poke(Ember).Walk(Fighter, -30_900, -13_000).Until(380);
            match.Place(Friend, -32_000, -13_100).Place(Third, -33_100, -13_000).Until(398).Walk(Fighter, -30_900, -16_000).Until(420);
            Assert.Empty(match.HitsOn(Fighter));
            Assert.Single(match.HitsOn(Friend));
            Assert.Empty(match.HitsOn(Third));

            // Of both teams: a red hero who steps in takes it.
            match = Poke(Ember);
            match.Place(Friend, 28_300, -13_000).Until(420); // so red's seat 3 is at the western camp
            Assert.Empty(match.HitsOn(Fighter));
            Assert.Single(match.HitsOn(3));

            // A shot that has left still arrives when the camp is dead. This one leaves on 397, the camp dies on 398.
            match = Poke(Ember, new CampMatch(Punching(1_600))).Until(392).Attack(Fighter, Ember).Until(420);
            Assert.Equal(398, match.Events.Single(e => e.TargetId == Ember && e.Flags == SimEventFlags.Lethal).Tick);
            Assert.Equal(new[] { (400, Damage, 50) }, match.HitsOn(Fighter));

            Guarding(Ember, lands: 400, damage: 50);

            // He goes to 3.9 m after his hit and stands there.
            static (int, SimEventKind, int)[] StepAside(int on)
            {
                const int ember = 21; // the only camp on this side of the room
                var match = Poke(ember, OpenRoom(CampKind.Ember)).Walk(Fighter, -13_900, -4_000).Until(398);
                Assert.Equal((new Vec2(-13_900, -4_000), RoomHome), (match[Fighter].Position, match.Of(ember).Place));
                Assert.Single(match.World.Projectiles, p => p.OwnerId == ember);
                return match.Until(on).Walk(Fighter, -13_900, -7_000).Until(420).HitsOn(Fighter);
            }
        }

        /// <summary>
        /// W stops the attack that lands on this tick if it is open and he looks at the camp. It gives no power (SPEC section 12), and nobody
        /// else is protected.
        /// </summary>
        private static void Guarding(int id, int lands, int damage)
        {
            Assert.Equal((Blocked, damage, true), Try(press: lands, aimX: 1_000)); // the arms stay up (ruling R101)
            Assert.Equal((Blocked, damage, true), Try(press: lands - 40, aimX: 1_000));
            Assert.Equal((Damage, damage, false), Try(press: lands - 40, aimX: 1_000, down: lands)); // he takes them down on the very tick
            Assert.Equal((Damage, damage, true), Try(press: lands - 2, aimX: -1_000)); // from behind

            (SimEventKind, int, bool IsStillOpen) Try(int press, int aimX, int down = 0)
            {
                var match = Poke(id).Until(press).Order(Fighter, Verb.CastW, x: aimX);
                if (down > 0) match.Until(down).Order(Fighter, Verb.CastW, x: aimX);
                match.Until(lands + 1);
                var hero = match[Fighter];
                Assert.Null(hero.DamageBuff);
                var hit = Assert.Single(match.HitsOn(Fighter));
                Assert.Equal(lands, hit.Tick);
                Assert.Equal(hit.Kind == Blocked ? 1_200 : 1_200 - damage, hero.Hp);
                return (hit.Kind, hit.Amount, hero.Guard.HasValue);
            }
        }

        [Fact]
        public void A_perfect_block_breaks_it()
        {
            foreach (var (id, blocked, damage) in new[] { (Fang, 382, 40), (Shell, 418, 60), (Ember, 400, 50) })
            {
                // The one who blocks, a friend, and a thief of the other team: all of them hit it for 100, and for 200 on the 60 ticks after the block.
                var match = Poke(id);
                Vec2 home = match.Of(id).State.Home;
                match.Until(blocked - 1).Order(Fighter, Verb.CastW, x: 1_000).Until(blocked);
                match.Place(Friend, home.X, home.Y - 2_000).Until(blocked + 1);
                Assert.Equal(new[] { (blocked, Blocked, damage) }, match.HitsOn(Fighter));
                Assert.Equal((CampMode.Kneeling, blocked + 61), (match.Of(id).State.Mode, match.Of(id).State.UpTick));
                Assert.Null(match[Fighter].DamageBuff); // no other bonus (ruling R42)

                match.Place(Third, -home.X, home.Y + 2_000); // so red's seat 5 is at the western camp
                match.Attack(Fighter, id).Attack(Friend, id).Attack(5, id).Until(blocked + 61);
                Assert.Equal(CampMode.Fighting, match.Step() is null ? default : match.Of(id).State.Mode);
                match.Until(blocked + 75);
                foreach (int hero in new[] { 1, 2, 6 })
                {
                    var hits = match.Events.Where(e => e.TargetId == id && e.SourceId == hero && e.Kind == Damage && e.Tick > blocked).ToArray();
                    Assert.Equal(new[] { 7, 37, 67 }.Select(t => (blocked + t, t < 60 ? 200 : 100)), hits.Select(e => (e.Tick, e.Amount)));
                }
                // It does nothing before 15 ticks after it stands again.
                Assert.DoesNotContain(match.Events, e => e.SourceId == id && e.Kind == AttackStarted && e.Tick > blocked);
                match.Until(blocked + 120);
                Assert.InRange(match.Events.First(e => e.SourceId == id && e.Kind == AttackStarted && e.Tick > blocked).Tick, blocked + 76, blocked + 95);
            }

            // A hit on the very tick of the block counts once, whoever comes first. Jinwoo's Q counts in full, and doubled too.
            var same = Poke(Fang).Until(376);
            same.Place(Friend, -27_000, 11_000).Place(Third, 27_000, 15_000).Attack(Friend, Fang).Attack(5, Fang).Until(381).Order(Fighter, Verb.CastW, x: 1_000).Until(383);
            Assert.Equal(new[] { 100, 100 }, same.Events.Where(e => e.TargetId == Fang && e.Kind == Damage && e.Tick == 382).Select(e => e.Amount));
            same.Order(Friend, Verb.CastQ, y: 1_000).Until(445);
            Assert.Equal(new[] { 110, 110, 110, 110, 400 }, same.Events.Where(e => e.TargetId == Fang && e.SourceId == 1 && e.Kind == Damage && e.Tick > 385).Select(e => e.Amount));
        }

        /// <summary>
        /// Fang stands still during its tell, but its eyes follow him, and it bites all around. On its knees nothing of it moves. Then it turns to him again.
        /// </summary>
        [Fact]
        public void Where_it_looks()
        {
            // The tell from 367 to 382. He walks from the west to the north of it, 2 m away all the time.
            var match = Poke(Fang).Until(368);
            Vec2 home = match.Of(Fang).Place;
            Assert.Equal(West, match.Of(Fang).Facing);
            for (int step = 1; step <= 14; step++)
            {
                double angle = Math.PI - step * Math.PI / 28;
                match.Place(Fighter, home.X + (int)(2_000 * Math.Cos(angle)), home.Y + (int)(2_000 * Math.Sin(angle))).Step();
                Assert.Equal((home, true), (match.Of(Fang).Place, match.Of(Fang).State.Tell.HasValue));
                Assert.Equal(Direction.From(match[Fighter].Position - home), match.Of(Fang).Facing);
            }
            Assert.Equal((382, North), (match.Tick, match.Of(Fang).Facing));

            // Every camp on its knees looks where it looked when he blocked, wherever he goes. On the first tick after it, it looks at him.
            foreach (var (id, blocked) in new[] { (Fang, 382), (Shell, 418), (Ember, 400) })
            {
                match = Poke(id).Until(blocked - 1).Order(Fighter, Verb.CastW, x: 1_000).Until(blocked + 1);
                home = match.Of(id).State.Home;
                match.Place(Fighter, home.X, home.Y + 2_000).Attack(Fighter, id);
                while (match.Tick < blocked + 61)
                {
                    match.Step();
                    Assert.Equal((CampMode.Kneeling, West, home), (match.Of(id).State.Mode, match.Of(id).Facing, match.Of(id).Place));
                }
                match.Step();
                Assert.Equal((CampMode.Fighting, North), (match.Of(id).State.Mode, match.Of(id).Facing));
            }
        }

        private static readonly Direction West = Direction.From(new Vec2(-1, 0)), North = Direction.From(new Vec2(0, 1));

        /// <summary>Whoever recalls next to a camp he has woken is hit like anyone else, and that is the end of it.</summary>
        [Fact]
        public void Its_hit_ends_a_recall()
        {
            foreach (var (id, lands) in new[] { (Fang, 382), (Shell, 418), (Ember, 400) })
            {
                var match = Poke(id).Until(320).Order(Fighter, Verb.Recall).Until(lands);
                Assert.Equal(320, match[Fighter].RecallStartTick);
                match.Step();
                Assert.Null(match[Fighter].RecallStartTick);
                Assert.Equal((lands, Damage), Assert.Single(match.HitsOn(Fighter).Select(h => (h.Tick, h.Kind))));
                Assert.Equal((lands, 0), match.Announcements.Where(a => a.Kind == RecallEnded && a.UnitId == Fighter + 1).Select(a => (a.Tick, a.Amount)).Single());
            }
        }

        [Fact]
        public void The_edge_and_its_patience()
        {
            // An archer 4.0 m away hurts it, and wakes it. From 1 mm further nothing happens, and he does not even shoot: he goes into the ring first.
            var archer = new HeroDef(1_200, 5_500, 500, new BasicAttackDef(100, 7_000, 30, 6, 22_000));
            foreach (int distance in new[] { 4_000, 4_001, 6_500 })
            {
                var match = CampMatch.InRoom(RoomHome, _ => false, archer, CampKind.Ember).Place(Fighter, -10_000, -4_000 + distance).Until(301).Attack(Fighter, Fang).Until(330);
                Assert.Equal(CampMode.Fighting, match.Of(Fang).State.Mode);
                int started = match.Events.First(e => e.SourceId == Fighter + 1 && e.Kind == AttackStarted).Tick;
                Assert.Equal(301 + (distance - 4_000 + 182) / 183, started);
                Assert.InRange((match[Fighter].Position - RoomHome).Length, 3_800, 4_000);
            }

            // What counts is where he stands when it lands. He shoots from the edge and steps back, or stays.
            foreach (bool stepsOut in new[] { false, true })
            {
                var match = CampMatch.InRoom(RoomHome, _ => false, archer, CampKind.Ember).Place(Fighter, -10_000, 0).Until(301).Attack(Fighter, Fang).Until(308);
                if (stepsOut) match.Walk(Fighter, -10_000, 2_000);
                match.Until(320);
                Assert.Equal(stepsOut ? CampMode.Calm : CampMode.Fighting, match.Of(Fang).State.Mode);
                Assert.Equal(stepsOut ? 3_000 : 2_900, match.Of(Fang).State.Hp);
                Assert.Equal(stepsOut, match.Events.All(e => e.TargetId != Fang || e.Kind != Damage));
            }
            // If he dies meanwhile it is where he fell. The camp has nobody then, and goes home.
            var last = CampMatch.InRoom(RoomHome, _ => false, archer, CampKind.Ember).Place(Fighter, -10_000, 0).Until(301).Attack(Fighter, Fang).Until(308).SetHp(Fighter, 0).Until(312);
            Assert.Equal((CampMode.Fighting, 2_900), (last.Of(Fang).State.Mode, last.Of(Fang).State.Hp));
            int woke = last.Told(Fang).Last().Tick;
            Assert.Equal(new[] { (woke, CampWoke), (woke + 30, CampGaveUp), (woke + 30, CampGotHome) }, last.Until(400).Told(Fang).Skip(1));

            // Jinwoo steps out for a moment, in for less than 2 s, and out again, now for less than 1 s: it goes home, cannot be hurt on the way, and is full there. The ring is about
            // its home, not about itself.
            var steps = Poke(Fang).Walk(Fighter, -33_000, 13_000);
            GoOn(steps, () => steps.Of(Fang).State.Patience == 30);
            Assert.True((steps[Fighter].Position - new Vec2(-27_000, 13_000)).Length > 4_000);
            GoOn(steps, () => steps.Of(Fang).State.Patience > 23);
            steps.Attack(Fighter, Fang);
            GoOn(steps, () => steps.Of(Fang).State.HeldTicks < 45);
            int patience = steps.Of(Fang).State.Patience;
            Assert.InRange(patience, 5, 22);
            steps.Walk(Fighter, -33_000, 13_000);
            GoOn(steps, () => steps.Of(Fang).State.HeldTicks > 0);
            int left = steps.Tick - 1;
            GoOn(steps, () => steps.Of(Fang).State.Mode == CampMode.Fighting);
            Assert.InRange(steps.Of(Fang).State.Hp, 1, 2_300);
            int gaveUp = steps.Told(Fang).Last().Tick;
            Assert.Equal(left + patience - 1, gaveUp);
            Assert.Equal(CampGaveUp, steps.Told(Fang).Last().Kind);
            steps.Attack(Fighter, Fang).Until(gaveUp + 60);
            Assert.Equal((gaveUp, CampGaveUp), steps.Told(Fang)[^2]);
            Assert.Equal((CampMode.Calm, 2_400, new Vec2(-27_000, 13_000)), (steps.Of(Fang).State.Mode, steps.Of(Fang).State.Hp, steps.Of(Fang).Place));

            // The ring is about its home, not about where it stands now. And who hits it from outside at the moment of its death has no share of it.
            foreach (var (x, counts) in new[] { (-23_000, true), (-22_999, false), (-31_000, true), (-31_001, false) })
            {
                var battle = new UnitBattle().Place(0, x, 13_000).Place(3, -27_000, 11_000).Until(301);
                battle.World.Camps[0].Place = new Vec2(-24_200, 13_000);
                battle.Units.At(305, tick => tick.Hits.Add(new PendingHit(900, 1, Fang, 100)));
                Assert.Equal(counts ? 2_300 : 2_400, battle.Until(306).HpOf(Fang));
                battle.Units.At(306, tick =>
                {
                    tick.Hits.Add(new PendingHit(901, 1, Fang, 100));
                    tick.Hits.Add(new PendingHit(902, 4, Fang, 9_000));
                });
                var death = Assert.Single(battle.Until(307).Deaths);
                Assert.Equal(counts ? (1, 4) : (4, EntityIds.None), (death.KillerId, death.RivalId));
            }
        }

        /// <summary>As long as this is true.</summary>
        private static void GoOn(CampMatch match, Func<bool> isTrue)
        {
            for (int end = match.Tick + 300; isTrue(); match.Step()) Assert.True(match.Tick < end, $"Tick {match.Tick}: nothing changes.");
        }

        /// <summary>Walks around the home of a camp, with a click five times a second.</summary>
        private static void Circle(CampMatch match, int id, int radius, int until)
        {
            Vec2 home = match.Of(id).State.Home;
            while (match.Tick < until)
            {
                if (match.Tick % 6 == 2)
                {
                    Vec2 from = match[Fighter].Position - home;
                    double angle = Math.Atan2(from.Y, from.X) + 0.6, reach = radius / Math.Cos(0.3);
                    match.Walk(Fighter, home.X + (int)(Math.Cos(angle) * reach), home.Y + (int)(Math.Sin(angle) * reach));
                }
                match.Step();
            }
        }

        // ---- 3. Going home

        /// <summary>Four metres wide and one thick, right between the home and the north.</summary>
        private static bool Wall(Vec2 p) => p.X > -12_000 && p.X < -8_000 && p.Y > -1_000 && p.Y < 0;

        private static readonly Vec2 RoomHome = new Vec2(-10_000, -4_000), NearWall = new Vec2(-10_000, -2_500);

        private static CampMatch OpenRoom(CampKind kind) => CampMatch.InRoom(RoomHome, _ => false, null, kind);

        [Fact]
        public void Goes_home()
        {
            // He hits it, runs, and stops 3.9 m from its home. It follows up to its reach and bites.
            var match = Poke(Fang, OpenRoom(CampKind.Fang)).Walk(Fighter, -13_900, -4_000).Until(420);
            Assert.Equal(new Vec2(-13_900, -4_000), match[Fighter].Position);
            Assert.NotEmpty(match.HitsOn(Fighter));
            var there = match.Of(Fang).Place;
            Assert.InRange(match[Fighter].Position.X - there.X, -2_200, -2_100);

            // On 427 it has forgotten the hit of 307, and on the thirtieth tick from then it gives up. He has walked around it and stands on its home.
            match.Walk(Fighter, -10_000, -4_000).Until(456);
            Assert.Equal((CampMode.Fighting, 2_300), (match.Of(Fang).State.Mode, match.Of(Fang).State.Hp));
            Assert.Equal(match.Of(Fang).State.Home, match[Fighter].Position);
            match.Step();
            Assert.Equal((456, CampGaveUp), match.Told(Fang).Last());
            var from = match.Of(Fang).Place + new Vec2(-200, 0); // 6 m/s are 200 mm a tick
            Assert.InRange(from.X, -11_800, -11_600);

            // Nobody can hurt it on the way. An attack order on it is dropped (ruling R43), and Q goes through it.
            match.Attack(Fighter, Fang).Order(Fighter, Verb.CastQ, x: -1_000).Step();
            Assert.Equal(OrderKind.None, match[Fighter].Order);
            int way = RoomHome.X - from.X, arrives = 456 + (way + 199) / 200;
            for (; match.Tick < arrives; match.Step())
            {
                Assert.Equal((CampMode.Returning, 2_300), (match.Of(Fang).State.Mode, match.Of(Fang).State.Hp));
                Assert.Equal(from.X + 200 * (match.Tick - 456), match.Of(Fang).Place.X);
                Assert.Equal(Direction.Scale, match.Of(Fang).Facing.X);
            }
            match.Step();
            Assert.Contains(match.Events, e => e.Kind == CastReleased && e.Tick > 456 && e.Tick < arrives);

            // Nobody stands in its way either. It is home, full, and looks where it always did.
            Assert.Equal((arrives, CampGotHome), match.Told(Fang).Last());
            Assert.Equal((match.Of(Fang).State.Home, CampMode.Calm), (match.Of(Fang).Place, match.Of(Fang).State.Mode));
            Assert.Equal(Direction.From(new Vec2(1, 0)), match.Of(Fang).Facing);
            Assert.DoesNotContain(match.Events, e => e.TargetId == Fang && e.Tick > 307 && e.Tick < arrives);
        }

        [Fact]
        public void Goes_home_around_walls()
        {
            foreach (var kind in Enum.GetValues<CampKind>())
            {
                // He hits it from the west, walks around the wall and stands right behind it, 3.8 m from the home.
                var match = CampMatch.InRoom(NearWall, Wall, null, kind);
                match.Place(Fighter, -12_000, -2_500).Until(301).Attack(Fighter, Fang).Until(308).Walk(Fighter, -10_000, 1_300);
                match.Until(427);
                Assert.Equal(new Vec2(-10_000, 1_300), match[Fighter].Position);
                if (kind == CampKind.Fang)
                {
                    // It came around the wall and bit him there. In a straight line it would never have got past.
                    Assert.True(match.Of(Fang).Place.Y > 0, $"It stands at {match.Of(Fang).Place}");
                    Assert.NotEmpty(match.HitsOn(Fighter));
                }
                // The bolt hits the wall.
                if (kind == CampKind.Ember)
                {
                    Assert.Contains(match.Events, e => e.SourceId == Fang && e.Kind == AttackStarted);
                    Assert.Empty(match.HitsOn(Fighter));
                }
                match.Until(456);
                var there = match.Of(Fang).Place;
                match.Until(530);
                var told = match.Told(Fang).Where(t => t.Kind is not (SlamStarted or SlamLanded)).ToArray();
                Assert.Equal((456, CampGaveUp), told[2]);
                Assert.Equal(CampGotHome, told[3].Kind);
                Assert.Equal((NearWall, CampMode.Calm, CampNumbers.Of(kind).MaxHp), (match.Of(Fang).Place, match.Of(Fang).State.Mode, match.Of(Fang).State.Hp));
                // At 200 mm a tick, and not further than twice the straight way.
                int ticks = told[3].Tick - 456;
                Assert.InRange(ticks, (there - NearWall).Length / 200, 2 * (there - NearWall).Length / 200 + 2);
            }
        }

        [Fact]
        public void Always_gets_home()
        {
            // Dropped anywhere in the room, also in corners and against walls: it always finds home, and never takes much longer than a hero.
            var random = new Random(3);
            var match = CampMatch.InRoom(RoomHome, p => Wall(p) || p.X > -13_000 && p.X < -12_000 && p.Y > -8_000 && p.Y < 0, null, CampKind.Shell);
            match.Place(Fighter, -10_000, -2_000);
            match.Until(301);
            for (int round = 0; round < 60; round++)
            {
                match.Attack(Fighter, Fang);
                while (match.Of(Fang).State.Mode == CampMode.Calm) match.Step();
                match.Order(Fighter, Verb.Hold);
                Vec2 place;
                do place = new Vec2(random.Next(-19_500, -400), random.Next(-11_500, 11_500));
                while (!match.CanStand(place) || Ranges.InRange(place, RoomHome, CampNumbers.LeashMm));
                for (int i = 0; i < 2; i++) match.World.Camps[i].Place = i == 0 ? place : CampMatch.Flip(place);
                int start = match.Tick;
                while (match.Of(Fang).State.Mode != CampMode.Calm)
                {
                    match.Step();
                    Assert.True(match.Tick < start + 250, $"Dropped at {place}, it is still at {match.Of(Fang).Place}.");
                }
                Assert.Equal(RoomHome, match.Of(Fang).Place);
            }
        }

        // ---- 4. The timers

        [Fact]
        public void Timers_are_earned()
        {
            // The mirror of red's seat 3 is blue's seat 0. So a blue one sent to the east means that a red one comes to the west.
            const int redScout = 3;
            var match = new CampMatch(Punching(1_400));
            match.Place(Fighter, -41_000, 0).Until(301).Attack(Fighter, Shell);
            Assert.Equal((CampTimerKind.Standing, 0), Timer(match, Shell, Team.Red));

            // Two hits, and it falls on 337. Blue saw it. Red did not, and the map does not tell.
            match.Until(338);
            Assert.False(match.Of(Shell).State.IsHere);
            Assert.Equal((CampTimerKind.Returns, 337 + 2_700), Timer(match, Shell, Team.Blue));
            Assert.Equal((CampTimerKind.Standing, 0), Timer(match, Shell, Team.Red));

            // Where it died means nothing any more. What counts is its home.
            match.World.Camps[Shell - 21].Place = new Vec2(-45_000, 0);
            match.World.Camps[Shell - 21 + 3].Place = new Vec2(45_000, 0);

            // A red one comes within 12 m of the empty place. Now they know that it is gone, but not since when.
            match.Place(Fighter, -66_000, 0).Place(Friend, 26_999, 0).Step();
            Assert.Equal(new Vec2(-26_999, 0), match[redScout].Position);
            Assert.Equal((CampTimerKind.Standing, 0), Timer(match, Shell, Team.Red));
            match.Place(Friend, 27_000, 0).Step();
            Assert.Equal((CampTimerKind.Unknown, 0), Timer(match, Shell, Team.Red));
            Assert.Equal((CampTimerKind.Returns, 3_037), Timer(match, Shell, Team.Blue));

            // Back at home on time, wherever it was when it died. Blue counted along, and red has to look again.
            match.Place(Friend, -66_000, 5_000).Until(3_037);
            Assert.False(match.Of(Shell).State.IsHere);
            match.Step();
            Assert.Equal((3_037, Spawned), match.Told(Shell).Last());
            Assert.Equal((new Vec2(-39_000, 0), 2_700), (match.Of(Shell).Place, match.Of(Shell).State.Hp));
            Assert.Equal((CampTimerKind.Standing, 0), Timer(match, Shell, Team.Blue));
            Assert.Equal((CampTimerKind.Unknown, 0), Timer(match, Shell, Team.Red));

            // The first camp, stolen by red. Nobody of blue is near: they know nothing, and nothing is announced to them.
            match.Place(Friend, 25_000, 13_000).Attack(redScout, Fang);
            while (match.Of(Fang).State.IsHere) match.Step();
            int died = match.Tick - 1;
            Assert.Equal((CampTimerKind.Returns, died + 2_700), Timer(match, Fang, Team.Red));
            Assert.Equal((CampTimerKind.Standing, 0), Timer(match, Fang, Team.Blue));

            // 11.7 m from it, but with the sight wall between: still nothing.
            match.Place(Third, -20_999, 2_000).Step();
            Assert.Equal((CampTimerKind.Standing, 0), Timer(match, Fang, Team.Blue));

            static (CampTimerKind, int) Timer(CampMatch match, int id, Team team)
            {
                var timer = match.Of(id).State.TimerFor(team);
                return (timer.Kind, timer.ReturnTick);
            }
        }

        // ---- What the contract asks for besides

        [Fact]
        public void A_kill_heals()
        {
            // 12% of 1,200 are 144. Whoever takes the last HP gets it, not who hits it too.
            var match = new CampMatch(Punching(1_200)).SetHp(Fighter, 500).SetHp(Friend, 500);
            match.Place(Fighter, -29_000, 13_000).Place(Friend, -27_000, 15_000).Until(301).Attack(Fighter, Fang).Until(303).Attack(Friend, Fang).Until(330);
            Assert.Equal((500, 644), (match[Fighter].Hp, match[Friend].Hp));
            var healed = Assert.Single(match.Announcements, a => a.Kind == Healed);
            Assert.Equal((309, 1, Fang, 144), (healed.Tick, healed.UnitId, healed.OtherId, healed.Amount));

            // Never above the maximum, which grows with the rank, and it says how much it really was.
            foreach (var (hp, rank, gain) in new[] { (1_100, 0, 100), (1_200, 0, 0), (1_200, 2, (int?)null) })
            {
                match = new CampMatch(Punching(2_400)).SetHp(Fighter, hp).Place(Fighter, -29_000, 13_000);
                match[Fighter].Rank = match[Fighter + 3].Rank = rank;
                match.Until(301).Attack(Fighter, Fang).Until(310);
                int max = match[Fighter].MaxHp, expected = gain ?? Math.Min(max - hp, max * 12 / 100);
                Assert.Equal(hp + expected, match[Fighter].Hp);
                Assert.Equal(expected, match.Announcements.Where(a => a.Kind == Healed).Sum(a => a.Amount));
                Assert.Equal(expected > 0 ? 1 : 0, match.Announcements.Count(a => a.Kind == Healed));
            }

            // Hit by both teams at the same moment: they share, 6% each (ruling R41).
            match = new CampMatch(Punching(600)) { ComparesEvents = false }.SetHp(Fighter, 500).SetHp(Friend, 500);
            match.Place(Fighter, -29_000, 13_000).Place(Friend, 25_500, 13_000).Until(301).Attack(Fighter, Fang).Until(391).Attack(3, Fang).Until(400);
            var death = Assert.Single(match.Deaths);
            Assert.Equal((2, 4), (death.KillerId, death.RivalId));
            Assert.Equal(500 + 72, match[3].Hp);
            Assert.Equal(500 + 72 - 40, match[Fighter].Hp); // bitten once
            Assert.Equal(new[] { 72, 72 }, match.Announcements.Where(a => a.Kind == Healed).Select(a => a.Amount));

            // Its last bite on the same tick kills him. The dead stay dead.
            match = Poke(Fang, new CampMatch(Punching(1_200))).Until(376).Attack(Fighter, Fang).SetHp(Fighter, 10).Until(385);
            Assert.False(match.Of(Fang).State.IsHere);
            Assert.Equal(0, match[Fighter].Hp);
            Assert.DoesNotContain(match.Announcements, a => a.Kind == Healed);
        }

        [Fact]
        public void The_jungle_is_empty_at_15_00()
        {
            // Two just stand there, and one is in the middle of its tell.
            var match = new CampMatch(Punching(1));
            match.Place(Fighter, -41_000, 0).Until(26_899).Attack(Fighter, Shell).Until(26_906).Order(Fighter, Verb.Hold).Until(27_000);
            Assert.True(match.Of(Shell).State.Tell.HasValue);
            int cast = match.Of(Shell).CastId;
            match.Step();
            foreach (int id in new[] { Fang, Shell, Ember })
            {
                Assert.False(match.Of(id).State.IsHere);
                Assert.Equal((27_000, Removed), match.Told(id).Last());
            }
            Assert.Equal((AttackCancelled, cast), match.Events.Where(e => e.SourceId == Shell).Select(e => (e.Kind, e.CastId)).Last());
            match.Until(27_060);
            Assert.Empty(match.HitsOn(Fighter));
            Assert.Empty(match.Deaths);
        }

        [Fact]
        public void A_copy_goes_on_the_same()
        {
            // Nonsense around the wall and on the real map. Copies are taken on the way, and each must go on exactly like the original.
            var seen = new HashSet<CampMode>();
            int withRoute = 0;
            foreach (int seed in new[] { 1, 2, 3, 4 })
            {
                var random = new Random(seed);
                bool inRoom = seed % 2 == 1;
                var match = inRoom ? CampMatch.InRoom(NearWall, Wall, Punching(40, 9_000), Enum.GetValues<CampKind>()) : new CampMatch(Punching(40, 9_000));
                int[] camps = { Fang, Shell, Ember };
                if (!inRoom) match.Place(0, -29_000, 13_000).Place(1, -41_000, 0).Place(2, -29_000, -13_000);
                var log = new List<ulong>();
                var copies = new List<WorldState>();
                while (match.Tick < 2_500)
                {
                    for (int seat = 0; seat < 3; seat++)
                    {
                        if (match.Tick < 300 || random.Next(25) != 0) continue;
                        Vec2 home = match.Of(camps[seat]).State.Home;
                        int what = random.Next(10);
                        if (what < 5) match.Attack(seat, camps[inRoom ? random.Next(3) : seat]);
                        else if (what < 9) match.Walk(seat, home.X + random.Next(-4_500, 4_500), home.Y + random.Next(-4_500, 4_500));
                        else match.Order(seat, Verb.CastQ, x: random.Next(-9, 9), y: 5);
                    }
                    // Now and then someone blocks what comes at him.
                    foreach (int camp in camps)
                        if (match.Of(camp).State.Tell is CampTell tell && tell.LandTick == match.Tick + 1 && tell.HeroId is >= 1 and <= 3)
                        {
                            Vec2 aim = match.Of(camp).Place - match[tell.HeroId - 1].Position;
                            match.Order(tell.HeroId - 1, Verb.CastW, x: aim.X, y: aim.Y);
                        }
                    if (random.Next(80) == 0)
                    {
                        copies.Add(match.World.Clone());
                        withRoute += copies[^1].Camps.Count(c => c.Path.Route?.Length > 1);
                    }
                    foreach (var camp in match.World.Camps) seen.Add(camp.State.Mode);
                    match.Step();
                    log.Add(TestWorlds.Checksum(match.World));
                }
                foreach (var copy in copies)
                {
                    int tick = copy.Tick, ahead = Math.Min(200, log.Count - copy.Tick);
                    ChecksumLog.AssertSame(log.GetRange(tick, ahead), ChecksumLog.Run(match.Continue(copy), match.Script.GetRange(tick, ahead)), tick);
                }
            }
            Assert.Equal(5, seen.Count);
            Assert.True(withRoute > 3, $"Only {withRoute} of the copied camps were on their way around a wall.");
        }

        [Fact]
        public void Every_field_changes_the_checksum()
        {
            var world = TestWorlds.Busy();
            for (int i = 0; i < world.Camps.Length; i++)
                world.Camps[i].Path = new CampPath { Route = new[] { new Vec2(1, 2), new Vec2(3, 4) }, RouteGoal = new Vec2(3, 4), NextSearchTick = 9 };
            var tried = new List<string>();
            Assert.Empty(StateFields.NotInChecksum(world, () => TestWorlds.Checksum(world), tried, new List<string>()));
            Assert.Contains("WorldState.Camps[1].Path.Route[1].Y", tried);

            // A copy has a route of its own.
            ulong before = TestWorlds.Checksum(world);
            var copy = world.Clone();
            Assert.Equal(before, TestWorlds.Checksum(copy));
            copy.Camps[0].Path.Route![0] = new Vec2(7, 7);
            Assert.Equal(before, TestWorlds.Checksum(world));
        }

        [Fact]
        public void Six_awake_camps_are_cheap()
        {
            // The worst that can happen: all six chase someone around a wall, with 60 minions looking on. And the same on the real map.
            var room = CampMatch.InRoom(NearWall, Wall, Punching(1, 1_000_000), Enum.GetValues<CampKind>());
            var map = new CampMatch(Punching(1, 1_000_000));
            map.Place(0, -29_000, 13_000).Place(1, -41_000, 0).Place(2, -29_000, -13_000);
            foreach (var (name, match) in new[] { ("around a wall", room), ("on the map", map) })
            {
                for (int i = 0; i < 60; i++)
                {
                    var place = new Vec2((i % 2 == 0 ? -1 : 1) * (10_000 + 20 * i), 8_000 - 100 * (i / 2));
                    match.World.SpawnMinion(UnitKind.MeleeMinion, (Team)(i % 2), SmithLane.Upper, place, Direction.From(new Vec2(1, 0)));
                }
                int[] camps = { Fang, Shell, Ember };
                Vec2[] around = { new Vec2(-12_600, 500), new Vec2(-7_400, 500), new Vec2(-7_400, -1_700), new Vec2(-12_600, -1_700) };
                // The best of some rounds: a busy machine only ever makes it slower.
                double best = double.MaxValue, bestWorst = double.MaxValue;
                int routes = 0, awake = 0;
                match.Until(301);
                for (int round = 0; round < 8; round++)
                {
                    var times = new List<double>();
                    for (int i = 0; i < 360; i++)
                    {
                        for (int seat = 0; seat < 3; seat++)
                        {
                            int at = i + 7 * seat;
                            if (at % 90 < 20 && i % 10 == 0) match.Attack(seat, camps[seat]);
                            else if (i % 10 == 0 && match == room) match.Walk(seat, around[(at / 15) % 4].X, around[(at / 15) % 4].Y);
                        }
                        match.Step();
                        times.Add(match.LastMs);
                        awake += match.World.Camps.Count(c => c.State.Mode == CampMode.Fighting);
                        routes += match.World.Camps.Count(c => c.Path.Route?.Length > 1);
                    }
                    best = Math.Min(best, times.Average());
                    bestWorst = Math.Min(bestWorst, times.Max());
                }
                _output.WriteLine($"Six camps {name}: {best:0.0000} ms a tick, {bestWorst:0.000} on the worst tick. {awake / 2_880.0:0.0} awake, {routes / 2_880.0:0.0} on a way with turns");
                Assert.True(awake > 2_880 * 3, "They sleep.");
                if (match == room) Assert.True(routes > 2_880, "Nobody walks around the wall.");
                Assert.True(best < 1, $"The camps took {best} ms a tick, the limit is 1.");
            }
        }
    }
}
