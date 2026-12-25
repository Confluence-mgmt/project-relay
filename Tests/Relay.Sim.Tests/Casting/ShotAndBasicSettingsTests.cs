using Relay.Sim;
using Relay.Sim.Tests.Heroes.Jinwoo;
using Relay.Sim.Tests.World;

namespace Relay.Sim.Tests.Casting
{
    /// <summary>The settings that came with Kite, on other heroes. Any ability may use them.</summary>
    public class ShotAndBasicSettingsTests
    {
        private static readonly BasicAttackDef Punch = new BasicAttackDef(100, 2_000, 30, 6, 0);
        private static readonly HeroDef Tough = new HeroDef(100_000, 5_500, 500, Punch, w: JinwooKit.Hero.W);

        private static Vec2 At(int x, int y) => new Vec2(x, y);

        [Fact]
        public void They_survive_the_replay_file()
        {
            // Every number is different, so a mixed-up field cannot hide.
            var full = new AbilityDef(301, 90, shot: new ShotDef(27, 302, 2_500, 15_000, 18_000, true, 1_500, laterDamage: 203, hitsMinionsAndCamps: true, campBp: 9_001, amount: AmountId.ThreadFirst, laterAmount: AmountId.Rail),
                guard: new GuardDef(8, 60, 75, 1_000, 4_000, 210, new HasteDef(2_502, 31)), fromLevel: 7, walkingBp: 7_003,
                nextBasic: new NextBasicDef(66, 1_004));
            var partly = new AbilityDef(302, 91, shot: new ShotDef(28, 303, 2_501, 15_001, 18_001, false, 1_501, campBp: 9_002),
                guard: new GuardDef(9, 61, haste: new HasteDef(2_503, 32)));
            var held = new AbilityDef(303, 63, guard: new GuardDef(63, 62, isHeld: true, laterTakenBp: 4_001));
            var hero = new HeroDef(1_000, 5_000, 500, Punch, full, partly, held, partly);
            var replay = new MatchReplay("r", 1, Enumerable.Repeat(hero, 6).ToArray(), 0, Array.Empty<ReplayCommand>(), new[] { 1UL });
            Assert.True(MatchReplay.TryRead(replay.ToBytes(), out var read, out var problem) == ReplayReadStatus.Ok, problem);
            Assert.Empty(StateDiff.Fields(replay.NewWorld(), read!.NewWorld()));
            Assert.Equal(TestWorlds.Checksum(replay.NewWorld()), TestWorlds.Checksum(read.NewWorld()));
        }

        [Fact]
        public void Impossible_values_are_refused()
        {
            static void Refused(Action make) => Assert.ThrowsAny<ArgumentException>(make);

            Refused(() => new ShotDef(6, 145, 1_000, 10_000, 20_000, true, 0, laterDamage: 0));
            Refused(() => new ShotDef(6, 145, 1_000, 10_000, 20_000, false, 0, laterDamage: 95)); // there is no later one
            Refused(() => new ShotDef(6, 145, 1_000, 10_000, 20_000, true, 0, campBp: 0));
            Refused(() => new ShotDef(6, 145, 1_000, 10_000, 20_000, true, 0, campBp: StrikeDef.MostCampBp + 1));
            Refused(() => new HasteDef(0, 30));
            Refused(() => new HasteDef(10_001, 30));
            Refused(() => new HasteDef(2_500, 0));
            Refused(() => new NextBasicDef(0, 1_000));
            Refused(() => new NextBasicDef(60, 0));
            Assert.Equal(145, new ShotDef(6, 145, 1_000, 10_000, 20_000, true, 0).LaterDamage);
        }

        [Fact]
        public void A_blow_keeps_its_longer_reach_until_it_lands()
        {
            // The dash is over on 5, and the longer reach on 8. 2 m and 1 m more, the 440 mm that every blow on a hero has at its release, and the two steps of 183 and 184 mm that he makes after him.
            var hero = new HeroDef(1_200, 5_500, 500, Punch, e: new AbilityDef(300, 5, dash: new DashDef(0, 5, 500), nextBasic: new NextBasicDef(8, 1_000)));
            foreach (var (away, lands) in new[] { (3_807, true), (3_808, false) })
            {
                var match = new PracticeMatch(hero, Tough, At(3_500, 0)).At(0, Verb.CastE, 1_000).At(7, Verb.AttackTarget, target: 4).Until(12);
                Assert.Equal(new[] { 7 }, match.TicksOf(SimEventKind.AttackStarted));
                match.Enemy.Position = At(500 + away, 0);
                match.Until(14);
                Assert.Equal(new[] { 13 }, match.TicksOf(lands ? SimEventKind.Damage : SimEventKind.Miss));
                Assert.Null(match.Hero.NextBasic); // hit or miss
            }

            // A windup on someone else is another attack, and too late for the reach of this one.
            var turns = new PracticeMatch(hero, Tough, At(3_500, 0), At(500, 3_000)).At(0, Verb.CastE, 1_000).At(7, Verb.AttackTarget, target: 4)
                .At(9, Verb.AttackTarget, target: 5).Until(11);
            Assert.Equal(new[] { 7 }, turns.TicksOf(SimEventKind.AttackStarted));
            Assert.Null(turns.Hero.NextBasic);
        }

        [Theory]
        [InlineData(2_500, 0, 6_875)]
        [InlineData(2_500, 2_500, 5_157)] // the bonus first, then the slow of what that makes, which is rounded down
        [InlineData(2_500, 5_000, 3_438)]
        [InlineData(2_500, 9_000, 2_750)] // half of his own speed is always left
        [InlineData(0, 9_000, 2_750)]
        [InlineData(0, 0, 5_500)]
        public void Speed_and_slow(int bonusBp, int slowBp, int speed)
        {
            var hero = new WorldState(1, Enumerable.Repeat(JinwooKit.Hero, 6).ToArray()).Heroes[0];
            if (bonusBp > 0) hero.SpeedBuff = new SpeedBuff(bonusBp, 99);
            if (slowBp > 0) hero.Statuses = new[] { new Status(StatusKind.Slow, 4, slowBp, 99) };
            Assert.Equal(speed, HeroEffects.WalkingSpeed(hero));

            // A cast in which he walks as always changes nothing.
            hero.Cast = new ActiveCast(1, AbilitySlot.Q, 0, hero.Facing);
            Assert.Equal(speed, HeroEffects.WalkingSpeed(hero));
            hero.Statuses = new[] { new Status(StatusKind.Root, 4, 0, 99) };
            Assert.Equal(0, HeroEffects.WalkingSpeed(hero));
        }

        [Fact]
        public void A_cast_with_a_limit_is_no_faster_with_a_bonus()
        {
            var hero = new WorldState(1, Enumerable.Repeat(BraumKit.Hero, 6).ToArray()).Heroes[0];
            hero.SpeedBuff = new SpeedBuff(2_500, 99);
            hero.Cast = new ActiveCast(1, AbilitySlot.W, 0, hero.Facing);
            Assert.Equal(2_500, HeroEffects.WalkingSpeed(hero));
        }

        [Fact]
        public void Only_the_hit_of_a_hero_makes_a_guard_fast()
        {
            var def = new HeroDef(1_000, 5_000, 500, Punch, w: new AbilityDef(330, 0, guard: new GuardDef(6, 60, haste: new HasteDef(2_500, 30))));
            foreach (int source in new[] { 4, EntityIds.FirstCamp, EntityIds.FirstMinion })
            {
                var world = new WorldState(1, Enumerable.Repeat(def, 6).ToArray()) { Tick = 100 };
                HeroState hero = world.Heroes[0];
                hero.Guard = new GuardWindow(103, hero.Facing);
                var tick = new TickData();
                tick.Hits.Add(new PendingHit(1, source, 1, 50));
                new CombatStage().ResolveHits(world, tick);
                Assert.Equal(SimEventKind.Blocked, Assert.Single(tick.Events).Kind);
                Assert.Equal(source == 4 ? new SpeedBuff(2_500, 130) : (SpeedBuff?)null, hero.SpeedBuff);
                Assert.Null(hero.Guard);
            }
        }
    }
}
