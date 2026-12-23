using Relay.Sim;

namespace Relay.Sim.Tests.World
{
    public class AbilityDefTests
    {
        private static readonly StrikeDef Jabs = new StrikeDef(5, 4, 9, 55, 2_800, 40);
        private static readonly StrikeDef Cross = new StrikeDef(48, 1, 0, 200, 3_200, 40);
        private static readonly ShotDef Shot = new ShotDef(27, 300, 2_500, 15_000, 18_000, false, 1_500);
        private static readonly GuardDef Guard = new GuardDef(6, 60, 75, 1_000, 4_000, 210);

        [Fact]
        public void Slots_find_their_ability()
        {
            var jinwoo = TestWorlds.Fighter();
            Assert.Equal(new[] { jinwoo.Q, jinwoo.W, jinwoo.E, jinwoo.R }, Enum.GetValues<AbilitySlot>().Select(jinwoo.Ability));
            Assert.All(Enum.GetValues<AbilitySlot>(), slot => Assert.Null(HeroDef.Jinwoo.Ability(slot)));
            Assert.Throws<ArgumentOutOfRangeException>(() => jinwoo.Ability((AbilitySlot)4));
        }

        [Fact]
        public void Strikes_land_on_their_ticks()
        {
            var q = TestWorlds.Fighter().Q!;
            var hits = Enumerable.Range(-20, 100).Where(t => q.Strikes!.Value.LandsOn(t)).ToArray();
            Assert.Equal(new[] { 5, 14, 23, 32 }, hits);
            Assert.Equal(new[] { 48 }, Enumerable.Range(-20, 100).Where(t => q.Finisher!.Value.LandsOn(t)));
        }

        [Fact]
        public void Nothing_is_left_after_the_last_effect()
        {
            var jinwoo = TestWorlds.Fighter();
            Assert.Equal(new[] { 48, 0, 6, 27 }, Enum.GetValues<AbilitySlot>().Select(s => jinwoo.Ability(s)!.LastEffectTick));
        }

        [Theory]
        [InlineData(1, 0)]
        [InlineData(-3, 7)]
        [InlineData(-1, -1)]
        public void Dash_steps_add_up_to_the_whole_way(int x, int y)
        {
            var aim = Direction.From(new Vec2(x, y));
            foreach (var dash in new[] { new DashDef(0, 7, 4_500), new DashDef(6, 18, 2_000) })
            {
                var steps = Enumerable.Range(-5, 60).Select(t => (Tick: t, Step: dash.StepOn(t, aim))).ToArray();
                Assert.Equal(aim.Offset(dash.DistanceMm), steps.Aggregate(default(Vec2), (sum, s) => sum + s.Step));
                Assert.Equal(Enumerable.Range(dash.FirstTick, dash.Ticks), steps.Where(s => s.Step != default).Select(s => s.Tick));
                var lengths = steps.Where(s => s.Step != default).Select(s => s.Step.Length).ToArray();
                Assert.InRange(lengths.Max() - lengths.Min(), 0, 3);
            }
        }

        [Fact]
        public void Impossible_values_are_refused()
        {
            static void Refused(Action make) => Assert.ThrowsAny<ArgumentException>(make);

            Refused(() => new AbilityDef(0, 0, guard: Guard));
            Refused(() => new AbilityDef(210, -1, guard: Guard));
            Refused(() => new AbilityDef(210, 57, charges: 0, strikes: Jabs));
            Refused(() => new AbilityDef(210, 57, ticksBetweenCasts: -1, strikes: Jabs));
            Refused(() => new AbilityDef(210, 57, strikes: Jabs, fromLevel: 0));
            Refused(() => new AbilityDef(210, 57, strikes: Jabs, fromLevel: 11));
            Refused(() => new AbilityDef(210, 57, strikes: Jabs, walkingBp: -1));
            Refused(() => new AbilityDef(210, 57, strikes: Jabs, walkingBp: 10_001));
            Refused(() => new AbilityDef(300, 0, guard: Guard, walkingBp: 10_000));
            Refused(() => new AbilityDef(210, 7, dash: new DashDef(0, 7, 4_500), walkingBp: 10_000));
            Refused(() => new AbilityDef(210, 57)); // does nothing
            // Everything comes out before control returns, or a second cast could overlap the first.
            Refused(() => new AbilityDef(210, 48, strikes: Jabs, finisher: Cross));
            Refused(() => new AbilityDef(210, 6, dash: new DashDef(0, 7, 4_500)));
            Refused(() => new AbilityDef(210, 27, shot: Shot));
            // One cast must not hit the same target twice on one tick.
            Refused(() => new AbilityDef(210, 57, finisher: Cross));
            Refused(() => new AbilityDef(210, 57, strikes: Jabs, finisher: new StrikeDef(32, 1, 0, 200, 3_200, 40)));

            // Nor a dash and a strike: here the way takes the ticks 6 to 13, 15 to 22, 33 to 47, and then one tick more at either end.
            foreach (var (first, ticks) in new[] { (6, 8), (15, 8), (33, 15) }) _ = Both(first, ticks, new DashHitDef(100));
            foreach (var (first, ticks) in new[] { (5, 1), (5, 9), (6, 9), (14, 9), (15, 9), (0, 40), (32, 16), (33, 16), (48, 1) })
            {
                Refused(() => Both(first, ticks, new DashHitDef(100)));
                _ = Both(first, ticks, null); // without a hit of its own it may
            }
            static AbilityDef Both(int first, int ticks, DashHitDef? hit) => new AbilityDef(210, 57, strikes: Jabs, finisher: Cross, dash: new DashDef(first, ticks, 4_000, hit));

            Refused(() => new StrikeDef(-1, 1, 0, 55, 2_800, 40));
            Refused(() => new StrikeDef(5, 0, 9, 55, 2_800, 40));
            Refused(() => new StrikeDef(5, 2, 0, 55, 2_800, 40));
            Refused(() => new StrikeDef(5, 1, 0, 0, 2_800, 40));
            Refused(() => new StrikeDef(5, 1, 0, 55, 0, 40));
            Refused(() => new StrikeDef(5, 1, 0, 55, 2_800, 0));
            Refused(() => new StrikeDef(5, 1, 0, 55, 2_800, 181));
            Refused(() => new DashDef(-1, 7, 4_500));
            Refused(() => new DashDef(0, 0, 4_500));
            Refused(() => new DashDef(0, 7, 0));
            Refused(() => new ShotDef(-1, 300, 2_500, 15_000, 18_000, false, 0));
            Refused(() => new ShotDef(27, 0, 2_500, 15_000, 18_000, false, 0));
            Refused(() => new ShotDef(27, 300, 0, 15_000, 18_000, false, 0));
            Refused(() => new ShotDef(27, 300, 2_500, 0, 18_000, false, 0));
            Refused(() => new ShotDef(27, 300, 2_500, 15_000, 0, false, 0));
            Refused(() => new ShotDef(27, 300, 2_500, 15_000, 18_000, false, -1));
            Refused(() => new ShotDef(27, 300, 2_500, 15_000, 18_000, false, 10_001));
            Refused(() => new GuardDef(0, 60, 75, 1_000, 4_000, 210));
            Refused(() => new GuardDef(6, 0, 75, 1_000, 4_000, 210));
            Refused(() => new GuardDef(6, 181, 75, 1_000, 4_000, 210));
            Refused(() => new GuardDef(6, 60, 0, 1_000, 4_000, 210));
            Refused(() => new GuardDef(6, 60, 75, -1, 4_000, 210));
            Refused(() => new GuardDef(6, 60, 75, 1_000, -1, 210));
            Refused(() => new GuardDef(6, 60, 75, 1_000, 4_000, 0));

            // A hit with a status, camps, a dash that hits, and a guard that goes on.
            var slow = new HitStatus(StatusKind.Slow, 2_500, 36);
            _ = new StrikeDef(6, 1, 0, 155, 3_200, 55, slow, 14_000);
            foreach (var bad in new[] { default, new HitStatus((StatusKind)4, 0, 10), new HitStatus(StatusKind.Slow, -1, 10), new HitStatus(StatusKind.Slow, 10_001, 10), new HitStatus(StatusKind.Stun, 0, 0) })
            {
                Refused(() => new StrikeDef(6, 1, 0, 155, 3_200, 55, bad));
                Refused(() => new DashHitDef(100, bad));
            }
            Refused(() => new StrikeDef(6, 1, 0, 155, 3_200, 55, campBp: 0));
            Refused(() => new StrikeDef(6, 1, 0, 155, 3_200, 55, campBp: StrikeDef.MostCampBp + 1));
            Refused(() => new DashHitDef(0));
            Refused(() => new GuardDef(60, 60, isHeld: true, laterTakenBp: -1));
            Refused(() => new GuardDef(60, 60, isHeld: true, laterTakenBp: 10_000));
            Refused(() => new GuardDef(60, 60, laterTakenBp: 5_000)); // it is gone after its first hit
            // A block that is held is the cast, so the cast lasts exactly as long.
            var held = new GuardDef(60, 60, isHeld: true, laterTakenBp: 5_000);
            _ = new AbilityDef(300, 60, guard: held);
            Refused(() => new AbilityDef(300, 59, guard: held));
            Refused(() => new AbilityDef(300, 0, guard: held));
        }

        [Fact]
        public void Abilities_survive_the_replay_file()
        {
            // Every number is different, so a mixed-up field cannot hide. The slots differ in which parts they have.
            var full = new AbilityDef(301, 90, 3, 11, new StrikeDef(5, 4, 9, 55, 2_800, 40, new HitStatus(StatusKind.Slow, 2_501, 36), 14_001, AmountId.Jab),
                new StrikeDef(48, 2, 7, 200, 3_200, 41, campBp: 5_002),
                new DashDef(33, 13, 2_000, new DashHitDef(103, new HitStatus(StatusKind.Stun, 4, 15), AmountId.Shoulder)), new ShotDef(27, 302, 2_500, 15_000, 18_000, true, 1_500),
                new GuardDef(8, 60, 75, 1_000, 4_000, 210), fromLevel: 8);
            var plain = new BasicAttackDef(100, 2_000, 30, 6, 0);
            var heroes = Enumerable.Repeat(TestWorlds.Fighter(), 6).ToArray();
            heroes[1] = new HeroDef(1_000, 5_000, 500, plain, w: full);
            heroes[2] = new HeroDef(1_000, 5_000, 500, plain, q: full, r: full);
            heroes[3] = HeroDef.Jinwoo;
            heroes[4] = new HeroDef(1_000, 5_000, 500, plain, q: new AbilityDef(302, 91, 2, 12, new StrikeDef(6, 1, 0, 56, 2_900, 42), fromLevel: 9, walkingBp: 7_003),
                e: new AbilityDef(303, 92, dash: new DashDef(1, 2, 3, new DashHitDef(104))));
            var replay = new MatchReplay("r", 1, heroes, 0, Array.Empty<ReplayCommand>(), new[] { 1UL });

            Assert.True(MatchReplay.TryRead(replay.ToBytes(), out var read, out var problem) == ReplayReadStatus.Ok, problem);

            Assert.Empty(StateDiff.Fields(replay.NewWorld(), read!.NewWorld()));
            Assert.Equal(TestWorlds.Checksum(replay.NewWorld()), TestWorlds.Checksum(read.NewWorld()));
        }

        [Fact]
        public void Which_slot_holds_an_ability_changes_the_checksum()
        {
            var plain = new BasicAttackDef(100, 2_000, 30, 6, 0);
            var guard = new AbilityDef(300, 0, guard: Guard);
            ulong Of(HeroDef def) => TestWorlds.Checksum(new WorldState(1, Enumerable.Repeat(def, 6).ToArray()));
            var sums = new[]
            {
                Of(new HeroDef(1, 1, 1, plain)), Of(new HeroDef(1, 1, 1, plain, q: guard)), Of(new HeroDef(1, 1, 1, plain, w: guard)),
                Of(new HeroDef(1, 1, 1, plain, e: guard)), Of(new HeroDef(1, 1, 1, plain, r: guard)),
            };
            Assert.Equal(5, sums.Distinct().Count());
        }
    }
}
