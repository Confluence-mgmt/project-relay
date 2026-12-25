using Relay.Sim.Tests.Camps;
using Relay.Sim.Tests.Heroes.Jinwoo;
using Relay.Sim.Tests.World;

namespace Relay.Sim.Tests.Casting
{
    /// <summary>The settings that came with Sable, on other heroes. Any ability may use them.</summary>
    public class AreaAndShieldSettingsTests
    {
        private static readonly BasicAttackDef Punch = new BasicAttackDef(100, 2_000, 30, 6, 0);
        private static readonly HeroDef Tough = new HeroDef(100_000, 5_500, 500, Punch);

        private static Vec2 At(int x, int y) => new Vec2(x, y);

        [Fact]
        public void They_survive_the_replay_file()
        {
            // Every number is different, so a mixed-up field cannot hide.
            var circle = new AbilityDef(301, 90, guard: new GuardDef(8, 60, shield: new ShieldDef(91, 61, AmountId.SableShield)),
                area: new AreaDef(5, 11, 3, 13, 0, 2_501, 7_001, 163, new HitStatus(StatusKind.Slow, 3_001, 17), 9_003, AmountId.SableR));
            var strip = new AbilityDef(302, 91, area: new AreaDef(6, 12, 4, 14, 8_001, 801, 0, status: new HitStatus(StatusKind.Stun, 0, 18)));
            var hero = new HeroDef(1_000, 5_000, 500, Punch, circle, strip, circle, strip);
            var replay = new MatchReplay("r", 1, Enumerable.Repeat(hero, 6).ToArray(), 0, Array.Empty<ReplayCommand>(), new[] { 1UL });
            Assert.True(MatchReplay.TryRead(replay.ToBytes(), out var read, out var problem) == ReplayReadStatus.Ok, problem);
            Assert.Empty(StateDiff.Fields(replay.NewWorld(), read!.NewWorld()));
            Assert.Equal(TestWorlds.Checksum(replay.NewWorld()), TestWorlds.Checksum(read.NewWorld()));
        }

        [Fact]
        public void Every_number_of_the_shield_is_in_the_checksum()
        {
            static ulong Of(ShieldDef? shield) => TestWorlds.Checksum(new WorldState(1, Enumerable.Repeat(
                new HeroDef(1_000, 5_000, 500, Punch, w: new AbilityDef(360, 0, guard: new GuardDef(6, 60, shield: shield))), 6).ToArray()));
            var seen = new[] { Of(null), Of(new ShieldDef(90, 60, AmountId.SableShield)), Of(new ShieldDef(91, 60, AmountId.SableShield)), Of(new ShieldDef(90, 61, AmountId.SableShield)), Of(new ShieldDef(90, 60)) };
            Assert.Equal(5, seen.Distinct().Count());
        }

        [Fact]
        public void Impossible_values_are_refused()
        {
            static void Refused(Action make) => Assert.ThrowsAny<ArgumentException>(make);
            var slow = new HitStatus(StatusKind.Slow, 3_000, 2);

            _ = new AreaDef(6, 6, 90, 1, 0, 2_500, 7_000, status: slow);
            Refused(() => new AreaDef(-1, 17, 1, 0, 8_000, 800, 0, 165));
            Refused(() => new AreaDef(6, 5, 1, 0, 8_000, 800, 0, 165)); // it cannot work before she lets go
            Refused(() => new AreaDef(6, 17, 0, 0, 8_000, 800, 0, 165));
            Refused(() => new AreaDef(6, 17, 2, 0, 8_000, 800, 0, 165));
            Refused(() => new AreaDef(6, 17, 1, -1, 8_000, 800, 0, 165));
            Refused(() => new AreaDef(6, 17, 1, 0, -1, 800, 0, 165));
            Refused(() => new AreaDef(6, 17, 1, 0, AreaDef.MostMm + 1, 800, 0, 165));
            Refused(() => new AreaDef(6, 17, 1, 0, 8_000, 0, 0, 165));
            Refused(() => new AreaDef(6, 17, 1, 0, 8_000, AreaDef.MostMm + 1, 0, 165));
            Refused(() => new AreaDef(6, 17, 1, 0, 8_000, 800, 1, 165)); // a strip begins at the hero
            Refused(() => new AreaDef(6, 17, 1, 0, 0, 800, -1, 165));
            Refused(() => new AreaDef(6, 17, 1, 0, 0, 800, 0, -1, slow));
            Refused(() => new AreaDef(6, 17, 1, 0, 0, 800, 0)); // does nothing
            Refused(() => new AreaDef(6, 17, 1, 0, 0, 800, 0, 165, new HitStatus(StatusKind.Slow, 3_000, 0)));
            Refused(() => new AreaDef(6, 17, 1, 0, 0, 800, 0, 165, campBp: 0));
            Refused(() => new AreaDef(6, 17, 1, 0, 0, 800, 0, 165, campBp: StrikeDef.MostCampBp + 1));
            Refused(() => new ShieldDef(0, 60));
            Refused(() => new ShieldDef(90, 0));

            // Let go of before control returns, and never on a button that holds a block up.
            var area = new AreaDef(6, 17, 1, 0, 8_000, 800, 0, 165);
            _ = new AbilityDef(180, 7, area: area);
            Refused(() => new AbilityDef(180, 6, area: area));
            Refused(() => new AbilityDef(180, 60, guard: new GuardDef(60, 60, isHeld: true), area: area));

            // The kit and the stats have to say the same.
            Refused(() => HeroDef.With(StatTable.Sable, 500, 18_000, q: new AbilityDef(180, 12, area: new AreaDef(6, 17, 1, 0, 8_000, 800, 0, 166, amount: AmountId.SableQ))));
            Refused(() => HeroDef.With(StatTable.Sable, 500, 18_000, w: new AbilityDef(360, 0, guard: new GuardDef(6, 60, shield: new ShieldDef(91, 60, AmountId.SableShield)))));
            Refused(() => HeroDef.With(StatTable.Sable, 500, 18_000, w: new AbilityDef(360, 0, guard: new GuardDef(6, 60, shield: new ShieldDef(165, 60, AmountId.SableQ)))));
        }

        [Fact]
        public void One_that_works_several_times()
        {
            // As Mira's field will: each time everyone who stands in it then, and a slow for longer than from one time to the next.
            var hero = new HeroDef(1_200, 5_500, 500, Punch, q: new AbilityDef(300, 12,
                area: new AreaDef(6, 30, 3, 30, 0, 3_000, 7_000, 75, new HitStatus(StatusKind.Slow, 2_000, 10))));
            var match = new PracticeMatch(hero, Tough, At(5_000, 0), At(5_000, 2_000)).At(0, Verb.CastQ, 5_000).At(45, Verb.Move, 5_000, 9_000, seat: 4).Until(120);
            Assert.Equal(new[] { (30, 75), (60, 75), (90, 75) }, match.LossesOf(match.Enemy));
            Assert.Equal(new[] { (30, 75) }, match.LossesOf(match.World.Heroes[4]));
            Assert.Equal(4, match.TicksOf(SimEventKind.StatusApplied).Length);
        }

        [Fact]
        public void The_share_against_camps_counts_for_areas()
        {
            var hero = new HeroDef(1_200, 5_500, 500, Punch, q: new AbilityDef(300, 12, area: new AreaDef(6, 17, 1, 0, 8_000, 800, 0, 100, campBp: 5_000)));
            var camps = new CampMatch(hero);
            Vec2 home = camps.Of(CampMatch.Fang).State.Home;
            camps.Place(1, home.X - 4_000, home.Y).Until(301).Order(1, Verb.CastQ, x: 1_000).Until(330);
            Assert.Equal((CampMatch.Fang, 50), camps.Events.Where(e => e.Kind == SimEventKind.Damage && e.SourceId == 2).Select(e => (e.TargetId, e.Amount)).Single());
        }

        [Fact]
        public void Whoever_has_just_come_back_does_not_feel_it()
        {
            var hero = new HeroDef(1_200, 5_500, 500, Punch, q: new AbilityDef(300, 12, area: new AreaDef(6, 6, 60, 1, 0, 3_000, 7_000, status: new HitStatus(StatusKind.Slow, 2_000, 2))));
            var match = new PracticeMatch(hero, Tough, At(5_000, 0));
            match.Enemy.ImmuneEndTick = 30;
            match.At(0, Verb.CastQ, 5_000).Until(30);
            Assert.Empty(match.Enemy.Statuses);
            Assert.Single(match.Until(31).Enemy.Statuses);
        }
    }
}
