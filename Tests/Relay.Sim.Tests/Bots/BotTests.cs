using System.Reflection;
using Relay.Sim;
using static Relay.Sim.BotWishKind;

namespace Relay.Sim.Tests.Bots
{
    // Ticks and distances are written out. Bots think on ticks 0, 6, 12 and so on. A jungle bot helps a lane for 450 ticks at most.
    public class BotTests
    {
        private static readonly Vec2 Home = new Vec2(-68_000, 0);
        private static readonly Vec2 Camp1 = new Vec2(-27_000, 13_000), Camp2 = new Vec2(-39_000, 0), Camp3 = new Vec2(-27_000, -13_000);
        private static readonly CampTimerKind Up = CampTimerKind.Standing, Back = CampTimerKind.Returns, Unknown = CampTimerKind.Unknown, Over = CampTimerKind.Over;

        private static BotUnit Hero(int id, int x, int y) => new BotUnit(id, UnitKind.Hero, id <= 3 ? Team.Blue : Team.Red, new Vec2(x, y), 600);

        private static BotUnit Minion(int id, Team team, int x, int y, int hp = 360, SmithLane lane = SmithLane.Upper, UnitKind kind = UnitKind.MeleeMinion) =>
            new BotUnit(id, kind, team, new Vec2(x, y), hp, lane);

        private static BotUnit Gate(int id, Team team, int x, int y, UnitKind kind = UnitKind.Gate) => new BotUnit(id, kind, team, new Vec2(x, y), 3000);

        /// <summary>Blue seat 0 with 1000 maximum HP and 60 damage.</summary>
        private static BotView View(int x, int y, params BotUnit[] units) => Hurt(1000, x, y, units);

        private static BotView Hurt(int hp, int x, int y, params BotUnit[] units) =>
            new BotView(0, Team.Blue, new Vec2(x, y), hp, 1000, Home, 60, units);

        private static BotCamp[] Camps(CampTimerKind one, CampTimerKind two, CampTimerKind three, int seen1 = 0, int seen2 = 0, int seen3 = 0) => new[]
        {
            new BotCamp(CampKind.Fang, Camp1, one, seen1), new BotCamp(CampKind.Shell, Camp2, two, seen2), new BotCamp(CampKind.Ember, Camp3, three, seen3),
        };

        private static BotView Jungle(Vec2 place, BotCamp[] camps, BotBoss boss = BotBoss.Away, int hp = 1000, params BotUnit[] units) =>
            new BotView(0, Team.Blue, place, hp, 1000, Home, 60, units, camps, boss);

        private static BotCrew One(BotRole role) => new BotCrew(new[] { (0, role) });

        /// <summary>The wish of a fresh bot in seat 0.</summary>
        private static BotWish Ask(BotRole role, BotView view) => One(role).Think(0, new[] { view }).Bots[0].Wish;

        private static void Is(BotWish wish, BotWishKind kind, int target = 0, Vec2 place = default, AbilitySlot slot = default, Vec2 aim = default) =>
            Assert.Equal((kind, target, place, slot, aim), (wish.Kind, wish.TargetId, wish.Place, wish.Slot, wish.Aim));

        [Fact]
        public void Thinks_every_six_ticks()
        {
            // The wave moves 100 mm a tick. The wish only follows on every sixth tick, for all bots on the same one.
            var crew = new BotCrew(new[] { (0, BotRole.UpperLane), (2, BotRole.LowerLane), (4, BotRole.UpperLane) });
            Assert.All(crew.Bots, b => Is(b.Wish, Stand));
            for (int tick = 0; tick <= 100; tick++)
            {
                var units = new[]
                {
                    Minion(100, Team.Blue, tick * 100, 0), Minion(101, Team.Blue, tick * 100, 1, lane: SmithLane.Lower), Minion(200, Team.Red, tick * 100, 2),
                };
                var views = new[] { 0, 2, 4 }.Select(s => new BotView(s, s < 3 ? Team.Blue : Team.Red, new Vec2(0, 0), 1000, 1000, Home, 60, units)).ToArray();
                Assert.Equal(tick % 6 == 0, BotCrew.IsThinking(tick));
                crew = crew.Think(tick, views);
                Assert.Equal(new[] { 0, 2, 4 }, crew.Bots.Select(b => b.Seat));
                Assert.Equal(new[] { BotRole.UpperLane, BotRole.LowerLane, BotRole.UpperLane }, crew.Bots.Select(b => b.Role));
                for (int i = 0; i < 3; i++) Is(crew.Bots[i].Wish, Walk, place: new Vec2(tick / 6 * 600, i));
            }

            // Between thoughts nobody looks at the views.
            Is(crew.Think(101, null!).Bots[0].Wish, Walk, place: new Vec2(9600, 0));
            Assert.Throws<ArgumentNullException>(() => crew.Think(102, null!));
            Assert.Throws<ArgumentOutOfRangeException>(() => crew.Think(-6, Array.Empty<BotView>()));
            Assert.Throws<ArgumentOutOfRangeException>(() => BotCrew.IsThinking(-1));

            // Seat order, everywhere, and each bot its own view.
            var zero = new BotView(0, Team.Blue, default, 1, 1, Home, 0, Array.Empty<BotUnit>());
            var one = new BotView(1, Team.Blue, default, 1, 1, Home, 0, Array.Empty<BotUnit>());
            var two = new BotCrew(new[] { (0, BotRole.UpperLane), (1, BotRole.LowerLane) });
            two.Think(0, new[] { zero, one });
            Assert.Throws<ArgumentException>(() => two.Think(0, new[] { one, zero }));
            Assert.Throws<ArgumentException>(() => two.Think(0, new[] { zero }));
            Assert.Throws<ArgumentException>(() => two.Think(0, new[] { zero, one, one }));
            Assert.Throws<ArgumentException>(() => new BotCrew(new[] { (1, BotRole.Jungle), (0, BotRole.Jungle) }));
            Assert.Throws<ArgumentException>(() => new BotCrew(new[] { (1, BotRole.Jungle), (1, BotRole.Jungle) }));
            Assert.Throws<ArgumentOutOfRangeException>(() => new BotCrew(new[] { (-1, BotRole.Jungle) }));
            Assert.Throws<ArgumentOutOfRangeException>(() => new BotCrew(new[] { (0, (BotRole)0) }));
            Assert.Throws<ArgumentOutOfRangeException>(() => new BotCrew(new[] { (0, (BotRole)5) }));
            Assert.Throws<ArgumentNullException>(() => new BotCrew(null!));

            // A match without bots.
            Assert.Empty(default(BotCrew).Think(0, Array.Empty<BotView>()).Bots);
        }

        [Fact]
        public void Training_target()
        {
            // An enemy, a minion to finish and hardly any HP: it stands there all the same.
            var view = Hurt(1, 0, 0, Hero(4, 1000, 0), Minion(200, Team.Red, 1000, 0, hp: 1));
            var crew = One(BotRole.TrainingTarget);
            var kinds = new List<(int, BotWishKind)>();
            for (int tick = 0; tick < 40; tick++)
            {
                if (tick == 7) crew = crew.Order(0, new BotAttack(AbilitySlot.R, new Vec2(3000, -4000)));
                if (tick == 24) crew = crew.Order(0, new BotAttack(AbilitySlot.Q, new Vec2(1, 2)));
                if (tick == 31) crew = crew.Order(0, new BotAttack(AbilitySlot.W, new Vec2(5, 6)));
                if (tick == 32) crew = crew.Order(0, new BotAttack(AbilitySlot.E, new Vec2(-7, 8)));
                crew = crew.Think(tick, new[] { view });
                var wish = crew.Bots[0].Wish;
                if (tick >= 12 && tick < 18) Is(wish, Cast, slot: AbilitySlot.R, aim: new Vec2(3000, -4000));
                else if (tick >= 24 && tick < 30) Is(wish, Cast, slot: AbilitySlot.Q, aim: new Vec2(1, 2)); // told on the very tick it thinks
                else if (tick >= 36) Is(wish, Cast, slot: AbilitySlot.E, aim: new Vec2(-7, 8)); // the newer order wins
                else Is(wish, Stand);
                Assert.Equal(tick is >= 7 and < 12 or >= 31 and < 36, crew.Bots[0].Order.HasValue);
            }
            Is(crew.Think(42, new[] { view }).Bots[0].Wish, Stand);

            // Dead: the order is lost, and it does not come up later.
            crew = crew.Order(0, new BotAttack(AbilitySlot.Q, default)).Think(42, new[] { Hurt(0, 0, 0) });
            Is(crew.Bots[0].Wish, Stand);
            Is(crew.Think(48, new[] { view }).Bots[0].Wish, Stand);

            // Only the target in that seat hears it.
            var mixed = new BotCrew(new[] { (0, BotRole.TrainingTarget), (1, BotRole.UpperLane), (2, BotRole.TrainingTarget) });
            var told = mixed.Order(2, new BotAttack(AbilitySlot.Q, default));
            Assert.Equal(new[] { false, false, true }, told.Bots.Select(b => b.Order.HasValue));
            Assert.All(mixed.Bots, b => Assert.Null(b.Order));
            Assert.Throws<ArgumentException>(() => mixed.Order(1, new BotAttack(AbilitySlot.Q, default)));
            Assert.Throws<ArgumentException>(() => mixed.Order(3, new BotAttack(AbilitySlot.Q, default)));
            Assert.Throws<ArgumentException>(() => default(BotCrew).Order(0, default));
            Assert.Throws<ArgumentOutOfRangeException>(() => new BotAttack((AbilitySlot)4, default));
            Assert.Throws<ArgumentOutOfRangeException>(() => new BotAttack((AbilitySlot)(-1), default));
        }

        [Fact]
        public void Lane_bot()
        {
            BotWish Upper(BotView view) => Ask(BotRole.UpperLane, view);
            var own = Minion(100, Team.Blue, 500, 0);

            // A last hit is a minion one basic finishes. All three kinds, on whatever road.
            foreach (var kind in new[] { UnitKind.MeleeMinion, UnitKind.RangedMinion, UnitKind.SiegeRam })
                Is(Upper(View(0, 0, own, Minion(200, Team.Red, 3000, 0, 60, SmithLane.Lower, kind))), Attack, 200);
            Is(Upper(View(0, 0, own, Minion(200, Team.Red, 3000, 0, 61))), Walk, place: own.Place);
            Is(Upper(View(0, 0, own, Minion(200, Team.Red, 6000, 0, 60))), Attack, 200);
            Is(Upper(View(0, 0, own, Minion(200, Team.Red, 6001, 0, 60))), Walk, place: own.Place);
            Is(Upper(View(0, 0, Minion(100, Team.Blue, 500, 0, 1))), Walk, place: own.Place); // its own
            Is(Upper(View(0, 0, new BotUnit(4, UnitKind.Hero, Team.Red, new Vec2(1000, 0), 1), own)), Walk, place: own.Place);

            // The nearest first, then the lowest id.
            Is(Upper(View(0, 0, Minion(200, Team.Red, 3001, 0, 5), Minion(201, Team.Red, 0, 3000, 60))), Attack, 201);
            Is(Upper(View(0, 0, Minion(200, Team.Red, 3000, 0, 60), Minion(201, Team.Red, 0, 3000, 5))), Attack, 200);

            // Safe from heroes: not more enemies than friends within 8 m of the minion, the bot counts as a friend.
            var prey = Minion(200, Team.Red, 4000, 0, 60);
            Is(Upper(View(0, 0, Hero(4, 5000, 0), own, prey)), Attack, 200);
            Is(Upper(View(0, 0, Hero(4, 5000, 0), Hero(5, 12_000, 0), own, prey)), Walk, place: own.Place);
            Is(Upper(View(0, 0, Hero(4, 5000, 0), Hero(5, 12_001, 0), own, prey)), Attack, 200);
            Is(Upper(View(0, 0, Hero(2, -4000, 0), Hero(4, 5000, 0), Hero(5, 5000, 0), own, prey)), Attack, 200);
            Is(Upper(View(0, 0, Hero(2, -4001, 0), Hero(4, 5000, 0), Hero(5, 5000, 0), own, prey)), Walk, place: own.Place);
            Is(Upper(View(0, 0, Hero(2, 0, 0), Hero(4, 5000, 0), Hero(5, 5000, 0), Hero(6, 5000, 0), own, prey)), Walk, place: own.Place);

            // Another minion is still fine when the nearest one is not.
            Is(Upper(View(0, 0, Hero(4, 11_000, 0), Hero(5, 11_000, 0), prey, Minion(201, Team.Red, -5000, 0, 60))), Attack, 201);

            // Safe from gates and cores: 9 m around them, unless an own minion is in there too.
            foreach (var kind in new[] { UnitKind.Gate, UnitKind.Core })
            {
                Is(Upper(View(0, 0, own, prey, Gate(300, Team.Red, 13_000, 0, kind))), Walk, place: own.Place);
                Is(Upper(View(0, 0, own, prey, Gate(300, Team.Red, 13_001, 0, kind))), Attack, 200);
                Is(Upper(View(0, 0, own, Minion(101, Team.Blue, 13_000, 9000), prey, Gate(300, Team.Red, 13_000, 0, kind))), Attack, 200);
                Is(Upper(View(0, 0, own, Minion(101, Team.Blue, 13_000, 9001), prey, Gate(300, Team.Red, 13_000, 0, kind))), Walk, place: own.Place);
                Is(Upper(View(0, 0, prey, Gate(300, Team.Blue, 4000, 1000, kind))), Attack, 200); // its own one is no danger
            }
            Is(Upper(View(0, 0, Hero(2, 9000, 0), own, prey, Gate(300, Team.Red, 13_000, 0))), Walk, place: own.Place); // a friend is no shield
            var second = Gate(301, Team.Red, 4000, 9000);
            Is(Upper(View(0, 0, own, Minion(101, Team.Blue, 13_000, -9000), prey, Gate(300, Team.Red, 13_000, 0), second)), Walk, place: own.Place);

            // Its wave: the nearest own minion on its road, then the lowest id. Without one it goes home.
            var units = new[]
            {
                Hero(2, 1, 0), Minion(100, Team.Blue, 0, 9000), Minion(101, Team.Blue, 50_000, 0, lane: SmithLane.Lower), Minion(102, Team.Blue, 9000, 0),
                Minion(103, Team.Blue, 0, -40_000, lane: SmithLane.Lower), Minion(200, Team.Red, 2, 0), Gate(300, Team.Blue, 3, 0),
            };
            Is(Upper(View(0, 0, units)), Walk, place: new Vec2(0, 9000));
            Is(Upper(View(1, 0, units)), Walk, place: new Vec2(9000, 0));
            Is(Ask(BotRole.LowerLane, View(0, 0, units)), Walk, place: new Vec2(0, -40_000));
            Is(Upper(View(0, 0, Hero(2, 1, 0), units[2], units[5], units[6])), Walk, place: Home);
            Is(Upper(View(0, 0)), Walk, place: Home);

            // Below 30% it goes home, even past a last hit, and it stays there until it is full.
            var crew = One(BotRole.UpperLane);
            int tick = 0;
            void Then(int hp, BotWishKind kind, bool retreating)
            {
                crew = crew.Think(tick, new[] { Hurt(hp, 0, 0, own, prey) });
                tick += 6;
                Is(crew.Bots[0].Wish, kind, kind == Attack ? 200 : 0, kind == Walk ? Home : default);
                Assert.Equal(retreating, crew.Bots[0].IsRetreating);
            }
            Then(300, Attack, false);
            Then(299, Walk, true);
            Then(300, Walk, true);
            Then(999, Walk, true);
            Then(1000, Attack, false);
            Then(300, Attack, false);
            Then(1, Walk, true);
            Then(0, Stand, false); // dead, and that ends the retreat
            Then(500, Attack, false);

            // No rounding, and no overflow.
            Is(Upper(new BotView(0, Team.Blue, default, 2, 7, Home, 60, new[] { prey })), Walk, place: Home);
            Is(Upper(new BotView(0, Team.Blue, default, 3, 7, Home, 60, new[] { prey })), Attack, 200);
            Is(Upper(new BotView(0, Team.Blue, default, int.MaxValue, int.MaxValue, Home, 60, new[] { prey })), Attack, 200);
        }

        [Fact]
        public void Jungle_bot()
        {
            var crew = One(BotRole.Jungle);
            int tick = 0;
            void Then(BotView view, BotStep step, BotWishKind kind, int target = 0, Vec2 place = default, int helpUntil = 0)
            {
                crew = crew.Think(tick, new[] { view });
                tick += 6;
                Is(crew.Bots[0].Wish, kind, target, place);
                Assert.Equal((step, helpUntil), (crew.Bots[0].Step, crew.Bots[0].HelpUntil));
            }
            var gate = Gate(300, Team.Blue, -46_000, 26_000);
            var threat = Minion(200, Team.Red, -40_000, 26_000);
            var both = new[] { threat, gate };

            // One whole round. It waits for camp 1, takes 1, 2 and 3 in order whatever else happens, helps, then goes for the Smith.
            Then(Jungle(Home, Camps(Back, Back, Back)), BotStep.Camp1, Walk, place: Camp1);
            Then(Jungle(Home, Camps(Up, Up, Up), BotBoss.Kneeling, 1000, both), BotStep.Camp1, Walk, place: Camp1);
            Then(Jungle(new Vec2(-30_000, 13_000), Camps(Up, Up, Up, 501, 502, 503), BotBoss.Kneeling, 1000, both), BotStep.Camp1, Attack, 501);
            Then(Jungle(Camp1, Camps(Up, Up, Up, 501), BotBoss.Kneeling, 1000, both), BotStep.Camp1, Attack, 501);
            Then(Jungle(Camp1, Camps(Back, Up, Up), BotBoss.Kneeling, 1000, both), BotStep.Camp2, Walk, place: Camp2);
            Then(Jungle(Camp2, Camps(Up, Up, Up, 501, 502, 503), BotBoss.Kneeling, 1000, both), BotStep.Camp2, Attack, 502); // 1 is back, that is for the next round
            Then(Jungle(Camp2, Camps(Up, Back, Up), BotBoss.Kneeling, 1000, both), BotStep.Camp3, Walk, place: Camp3);
            Then(Jungle(Camp3, Camps(Up, Up, Up, 501, 502, 503), BotBoss.Kneeling, 1000, both), BotStep.Camp3, Attack, 503);
            Then(Jungle(Camp3, Camps(Up, Up, Back), BotBoss.Kneeling, 1000, both), BotStep.Lane, Attack, 200, helpUntil: 48 + 450);
            Then(Jungle(Camp3, Camps(Up, Up, Up), BotBoss.Kneeling, 1000, both), BotStep.Lane, Attack, 200, helpUntil: 498);
            Then(Jungle(Camp3, Camps(Up, Up, Up), BotBoss.Sealed, 1000, gate), BotStep.Boss, Walk, place: default);
            Then(Jungle(Camp3, Camps(Up, Up, Up), BotBoss.Sealed, 1000, both), BotStep.Boss, Walk, place: default);
            Then(Jungle(new Vec2(1000, 0), Camps(Up, Up, Up), BotBoss.Kneeling, 1000, both), BotStep.Boss, Claim);
            Then(Jungle(new Vec2(1000, 0), Camps(Up, Up, Up), BotBoss.Away, 1000, both), BotStep.Camp1, Walk, place: Camp1);

            // Everything in between can be skipped in one thought. From the last step to itself, too.
            Then(Jungle(default, Camps(Back, Back, Over), BotBoss.Sealed), BotStep.Boss, Stand);
            Then(Jungle(default, Camps(Back, Back, Up)), BotStep.Camp3, Walk, place: Camp3);
            Then(Jungle(default, Camps(Back, Up, Back)), BotStep.Camp2, Walk, place: Camp2);
            Then(Jungle(default, Camps(Over, Over, Over)), BotStep.Camp1, Walk, place: Camp1);

            // Help lasts 15 s. After that the lane has to wait for the next round.
            tick = 600;
            crew = One(BotRole.Jungle);
            while (tick < 1050) Then(Jungle(Camp3, Camps(Back, Back, Back), BotBoss.Kneeling, 1000, both), BotStep.Lane, Attack, 200, helpUntil: 1050);
            var lateHelp = crew;
            Then(Jungle(Camp3, Camps(Back, Back, Back), BotBoss.Kneeling, 1000, both), BotStep.Boss, Walk, place: default);
            crew = lateHelp;
            tick = 1050;
            Then(Jungle(Camp3, Camps(Back, Back, Back), BotBoss.Away, 1000, both), BotStep.Camp1, Walk, place: Camp1);
            Then(Jungle(Camp3, Camps(Back, Back, Back), BotBoss.Away, 1000, both), BotStep.Lane, Attack, 200, helpUntil: 1056 + 450);

            // Hurt, it goes home until it is full. Then, or after a death, it goes on where it was.
            Then(Jungle(Camp3, Camps(Up, Up, Up, 501), hp: 300, units: both), BotStep.Lane, Attack, 200, helpUntil: 1506);
            Then(Jungle(Camp3, Camps(Up, Up, Up, 501), hp: 299, units: both), BotStep.Lane, Walk, place: Home, helpUntil: 1506);
            Then(Jungle(Camp3, Camps(Up, Up, Up, 501), hp: 999, units: both), BotStep.Lane, Walk, place: Home, helpUntil: 1506);
            Then(Jungle(Camp3, Camps(Up, Up, Up, 501), hp: 1000, units: both), BotStep.Lane, Attack, 200, helpUntil: 1506);
            Then(Jungle(Camp3, Camps(Up, Up, Up, 501), hp: 0, units: both), BotStep.Lane, Stand, helpUntil: 1506);
            Then(Jungle(Camp3, Camps(Up, Up, Up, 501), hp: 500, units: both), BotStep.Lane, Attack, 200, helpUntil: 1506);

            BotWish Fresh(BotView view) => Ask(BotRole.Jungle, view);

            // A camp nobody sees at 2 m from its home is not there. "Unknown" is worth that look, the other two are not.
            foreach (var timer in new[] { Up, Unknown })
            {
                Is(Fresh(Jungle(new Vec2(-27_000, 15_001), Camps(timer, Up, Up))), Walk, place: Camp1);
                Is(Fresh(Jungle(new Vec2(-27_000, 15_000), Camps(timer, Up, Up))), Walk, place: Camp2);
                Is(Fresh(Jungle(Camp1, Camps(timer, Up, Up, 501))), Attack, 501);
            }
            Is(Fresh(Jungle(Home, Camps(Over, Unknown, Up))), Walk, place: Camp2);

            // Threatened: an enemy hero or minion within 14 m of an own gate or core. The nearest to the bot, then the lowest id.
            BotWish Lanes(Vec2 place, params BotUnit[] units) => Fresh(Jungle(place, Camps(Back, Back, Back), units: units));
            foreach (var kind in new[] { UnitKind.Gate, UnitKind.Core })
            {
                Is(Lanes(default, Minion(200, Team.Red, -32_000, 26_000), Gate(300, Team.Blue, -46_000, 26_000, kind)), Attack, 200);
                Is(Lanes(default, Minion(200, Team.Red, -31_999, 26_000), Gate(300, Team.Blue, -46_000, 26_000, kind)), Walk, place: Camp1);
                Is(Lanes(default, Hero(4, -32_000, 26_000), Gate(300, Team.Blue, -46_000, 26_000, kind)), Attack, 4);
            }
            Is(Lanes(default, threat), Walk, place: Camp1); // no gate left
            Is(Lanes(default, threat, Gate(300, Team.Red, -46_000, 26_000)), Walk, place: Camp1);
            Is(Lanes(default, Hero(2, -40_000, 26_000), threat), Walk, place: Camp1); // friends are no gate
            Is(Lanes(default, Hero(2, -40_000, 26_000), Minion(100, Team.Blue, -40_000, 26_000), gate), Walk, place: Camp1);
            Is(Lanes(default, gate, Gate(301, Team.Red, -40_000, 26_000)), Walk, place: Camp1);
            var lower = new[] { gate, Gate(301, Team.Blue, -46_000, -26_000) };
            var up = Minion(200, Team.Red, -40_000, 26_000);
            var low = Minion(201, Team.Red, -40_000, -26_000, lane: SmithLane.Lower);
            Is(Lanes(new Vec2(-40_000, 0), up, low, lower[0], lower[1]), Attack, 200);
            Is(Lanes(new Vec2(-40_000, -1), up, low, lower[0], lower[1]), Attack, 201);

            // The Smith: enemy heroes within 9 m of him first, then 3 m near to him, then the claim.
            BotWish Pit(Vec2 place, BotBoss boss, params BotUnit[] units) => Fresh(Jungle(place, Camps(Back, Back, Back), boss, 1000, units));
            Is(Pit(new Vec2(0, 3000), BotBoss.Kneeling), Claim);
            Is(Pit(new Vec2(0, 3001), BotBoss.Kneeling), Walk, place: default);
            Is(Pit(new Vec2(0, 3000), BotBoss.Sealed), Stand);
            Is(Pit(new Vec2(0, 3001), BotBoss.Sealed), Walk, place: default);
            Is(Pit(new Vec2(0, 3000), BotBoss.Away), Walk, place: Camp1);
            foreach (var boss in new[] { BotBoss.Sealed, BotBoss.Kneeling })
            {
                Is(Pit(default, boss, Hero(4, 9000, 0)), Attack, 4);
                Is(Pit(new Vec2(3000, 0), boss, Hero(4, 9001, 0)), boss == BotBoss.Sealed ? Stand : Claim);
                Is(Pit(default, boss, Hero(2, 1000, 0), Minion(200, Team.Red, 1000, 0)), boss == BotBoss.Sealed ? Stand : Claim);
                Is(Pit(default, boss, Hero(4, 2001, 0), Hero(5, 0, 2000), Hero(6, 2000, 0)), Attack, 5);
            }

            // It needs its three camps, in order.
            var camps = Camps(Up, Up, Up);
            Assert.Throws<ArgumentException>(() => Fresh(View(0, 0)));
            Assert.Throws<ArgumentException>(() => Fresh(Jungle(Home, camps.Take(2).ToArray())));
            Assert.Throws<ArgumentException>(() => Fresh(Jungle(Home, camps.Append(camps[2]).ToArray())));
            Assert.Throws<ArgumentException>(() => Fresh(Jungle(Home, new[] { camps[0], camps[2], camps[1] })));
        }

        [Fact]
        public void Mirror_and_state()
        {
            var random = new Random(44);
            var kinds = new HashSet<(BotRole, BotWishKind, BotStep)>();
            var roles = new[] { BotRole.UpperLane, BotRole.Jungle, BotRole.LowerLane };
            for (int match = 0; match < 60; match++)
            {
                var crew = new BotCrew(Enumerable.Range(0, 6).Select(s => (s, roles[s % 3])).ToArray());
                var mirrored = crew;
                for (int tick = 0; tick < 600; tick += 3)
                {
                    var views = Views(random);
                    var swapped = views.Select(Swap).OrderBy(v => v.Seat).ToArray();
                    var saved = crew;
                    string before = Dump(saved);
                    ulong sum = Checksum(saved);

                    crew = crew.Think(tick, views);
                    mirrored = mirrored.Think(tick, swapped);

                    // The save is untouched and goes on the same way.
                    Assert.Equal((before, sum), (Dump(saved), Checksum(saved)));
                    var again = saved.Think(tick, views);
                    Assert.Equal((Dump(crew), Checksum(crew)), (Dump(again), Checksum(again)));

                    foreach (var bot in crew.Bots)
                    {
                        var other = mirrored.Bots[(bot.Seat + 3) % 6];
                        Is(other.Wish, bot.Wish.Kind, SwapId(bot.Wish.TargetId), Swap(bot.Wish.Place), bot.Wish.Slot, Swap(bot.Wish.Aim));
                        Assert.Equal((bot.Role, bot.IsRetreating, bot.Step, bot.HelpUntil), (other.Role, other.IsRetreating, other.Step, other.HelpUntil));
                        kinds.Add((bot.Role, bot.Wish.Kind, bot.Step));
                    }
                }
            }
            Assert.Contains((BotRole.UpperLane, Attack, BotStep.Camp1), kinds);
            Assert.Contains((BotRole.Jungle, Claim, BotStep.Boss), kinds);
            Assert.Contains((BotRole.Jungle, Attack, BotStep.Boss), kinds);
            Assert.Contains((BotRole.Jungle, Attack, BotStep.Lane), kinds);

            // Change any one field, private ones too: another checksum. So none is left out.
            var targets = new BotCrew(new[] { (0, BotRole.TrainingTarget), (3, BotRole.Jungle) }).Order(0, new BotAttack(AbilitySlot.W, new Vec2(3, 4)));
            var changed = Changes(targets, typeof(BotCrew)).Select(c => Checksum((BotCrew)c!)).ToArray();
            // 13 in a bot: 7 of them are its wish. 3 more in the order of the first one. And the length of the list.
            Assert.Equal(13 + 3 + 13 + 1, changed.Length);
            Assert.Equal(changed.Length + 1, changed.Append(Checksum(targets)).Distinct().Count());

            // The order of the fields by hand, with the length of the list and whether there is an order.
            var byHand = new StateHasher();
            byHand.AddLength(2);
            foreach (int number in new[] { 0, 1, 0, 0, 0, 0, 0, 0, 0 }) byHand.Add(number); // seat, role, the seven of the wish
            byHand.Add(true);
            foreach (int number in new[] { 1, 3, 4 }) byHand.Add(number);
            byHand.Add(false);
            foreach (int number in new[] { 0, 0 }) byHand.Add(number); // step, end of the help
            foreach (int number in new[] { 3, 4, 0, 0, 0, 0, 0, 0, 0 }) byHand.Add(number);
            byHand.Add(false);
            byHand.Add(false);
            foreach (int number in new[] { 0, 0 }) byHand.Add(number);
            Assert.Equal(byHand.Checksum, Checksum(targets));

            // Nobody can tell a bot about something hidden, dead or impossible.
            Assert.DoesNotContain(typeof(BotUnit).GetProperties().Concat(typeof(BotView).GetProperties()), p => p.PropertyType == typeof(bool));
            Assert.Equal(typeof(BotView), typeof(BotCrew).GetMethod(nameof(BotCrew.Think))!.GetParameters()[1].ParameterType.GetGenericArguments().Single());
            Assert.Throws<ArgumentOutOfRangeException>(() => Minion(200, Team.Red, 0, 0, hp: 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => new BotUnit(0, UnitKind.Hero, Team.Red, default, 1));
            Assert.Throws<ArgumentOutOfRangeException>(() => new BotUnit(1, UnitKind.Boss, Team.Red, default, 1));
            Assert.Throws<ArgumentOutOfRangeException>(() => new BotUnit(1, UnitKind.Camp, Team.Red, default, 1));
            Assert.Throws<ArgumentOutOfRangeException>(() => new BotUnit(1, UnitKind.Hero, (Team)2, default, 1));
            Assert.Throws<ArgumentException>(() => new BotUnit(1, UnitKind.Hero, Team.Red, default, 1, SmithLane.Upper));
            Assert.Throws<ArgumentException>(() => new BotUnit(1, UnitKind.SiegeRam, Team.Red, default, 1));
            Assert.Throws<ArgumentException>(() => View(0, 0, Hero(1, 0, 0)));
            Assert.Throws<ArgumentException>(() => View(0, 0, Hero(3, 0, 0), Hero(2, 0, 0)));
            Assert.Throws<ArgumentException>(() => View(0, 0, Hero(3, 0, 0), Hero(3, 0, 0)));
            Assert.Throws<ArgumentOutOfRangeException>(() => Hurt(-1, 0, 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => Hurt(1001, 0, 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => new BotCamp((CampKind)4, default, Up));
            Assert.Throws<ArgumentOutOfRangeException>(() => new BotCamp(CampKind.Fang, default, (CampTimerKind)0));
            Assert.Throws<ArgumentOutOfRangeException>(() => new BotCamp(CampKind.Fang, default, (CampTimerKind)5));
            Assert.Throws<ArgumentOutOfRangeException>(() => new BotCamp(CampKind.Fang, default, Up, -1));
        }

        // ---- a random moment of a match, and its mirror image ----

        /// <summary>Places are whole metres and close together, so that ties and full pits happen often.</summary>
        private static BotView[] Views(Random random)
        {
            Vec2 Spot(int size) => new Vec2(random.Next(-size, size + 1) * 1000, random.Next(-size, size + 1) * 1000);
            var units = new List<BotUnit>();
            var places = Enumerable.Range(0, 6).Select(_ => Spot(12)).ToArray();
            for (int i = 0; i < 6; i++) units.Add(Hero(i + 1, places[i].X, places[i].Y));
            foreach (var team in new[] { Team.Blue, Team.Red })
            {
                int first = team == Team.Blue ? 100 : 200;
                for (int i = 0; i < 4; i++)
                {
                    var place = Spot(15);
                    units.Add(Minion(first + i, team, place.X, place.Y, random.Next(1, 200), (SmithLane)random.Next(1, 3)));
                }
                var gate = Spot(40);
                units.Add(Gate(first + 50, team, gate.X, gate.Y));
            }
            var boss = (BotBoss)random.Next(3);
            // Mostly nothing to clear, or a jungle bot never gets past the camps.
            BotCamp[] ForTeam(int first, int side) => Camps(Any(), Any(), Any(), Seen(first), Seen(first + 1), Seen(first + 2))
                .Select(c => new BotCamp(c.Kind, new Vec2(c.Home.X * side, c.Home.Y), c.Timer, c.SeenId)).ToArray();
            CampTimerKind Any() => random.Next(4) == 0 ? (CampTimerKind)random.Next(1, 5) : Back;
            int Seen(int id) => random.Next(8) == 0 ? id : 0;
            var camps = new[] { ForTeam(110, 1), ForTeam(210, -1) };

            units.RemoveAll(u => u.Id > 6 && random.Next(4) == 0);
            return Enumerable.Range(0, 6).Select(s => new BotView(s, s < 3 ? Team.Blue : Team.Red, places[s],
                random.Next(5) == 0 ? random.Next(0, 1001) : 1000, 1000, new Vec2(s < 3 ? -68_000 : 68_000, 0), 60,
                units.Where(u => u.Id != s + 1).OrderBy(u => u.Id).ToArray(), camps[s / 3], boss)).ToArray();
        }

        private static Vec2 Swap(Vec2 place) => new Vec2(-place.X, place.Y);

        private static int SwapId(int id) => id == 0 ? 0 : id <= 6 ? (id + 2) % 6 + 1 : id < 200 ? id + 100 : id - 100;

        private static Team Swap(Team team) => team == Team.Blue ? Team.Red : Team.Blue;

        private static BotView Swap(BotView v) => new BotView((v.Seat + 3) % 6, Swap(v.Team), Swap(v.Place), v.Hp, v.MaxHp, Swap(v.Home), v.BasicDamage,
            v.Units.Select(u => new BotUnit(SwapId(u.Id), u.Kind, Swap(u.Team), Swap(u.Place), u.Hp, u.Lane)).OrderBy(u => u.Id).ToArray(),
            v.Camps.Select(c => new BotCamp(c.Kind, Swap(c.Home), c.Timer, SwapId(c.SeenId))).ToArray(), v.Boss);

        // ---- looking inside ----

        private static ulong Checksum(BotCrew crew)
        {
            var hasher = new StateHasher();
            crew.WriteTo(hasher);
            return hasher.Checksum;
        }

        private static FieldInfo[] Fields(Type type) => type.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);

        private static string Dump(object? value) =>
            value == null ? "-"
            : value is Array list ? "[" + string.Join(" ", list.Cast<object>().Select(Dump)) + "]"
            : value.GetType().IsPrimitive || value.GetType().IsEnum ? value.ToString()!
            : "(" + string.Join(",", Fields(value.GetType()).Select(f => Dump(f.GetValue(value)))) + ")";

        /// <summary>Copies of a value that differ from it in one single number, one optional value, or the length of one list.</summary>
        private static IEnumerable<object?> Changes(object? value, Type type)
        {
            if (Nullable.GetUnderlyingType(type) is Type inner)
            {
                if (value == null) return new[] { Activator.CreateInstance(inner) };
                return Changes(value, inner).Prepend(null);
            }
            if (type == typeof(int)) return new object[] { (int)value! + 1 };
            if (type == typeof(bool)) return new object[] { !(bool)value! };
            if (type.IsEnum) return new[] { Enum.ToObject(type, Convert.ToInt32(value) + 1) };
            if (value is Array list)
            {
                var item = type.GetElementType()!;
                var shorter = Array.CreateInstance(item, list.Length - 1);
                Array.Copy(list, shorter, shorter.Length);
                return Enumerable.Range(0, list.Length).SelectMany(i => Changes(list.GetValue(i), item).Select(changed =>
                {
                    var copy = (Array)list.Clone();
                    copy.SetValue(changed, i);
                    return (object?)copy;
                })).Append(shorter);
            }
            Assert.True(type.IsValueType && !type.IsPrimitive, $"Teach this test about {type}.");
            return Fields(type).SelectMany(field => Changes(field.GetValue(value), field.FieldType).Select(changed =>
            {
                object copy = System.Runtime.CompilerServices.RuntimeHelpers.GetObjectValue(value)!;
                field.SetValue(copy, changed);
                return (object?)copy;
            })).ToArray();
        }
    }
}
