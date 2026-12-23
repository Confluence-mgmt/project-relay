using Relay.Sim;
using Relay.Sim.Tests.Heroes.Jinwoo;
using static Relay.Sim.Tests.World.TestField;

namespace Relay.Sim.Tests.Combat
{
    /// <summary>
    /// Who is caught in reach is hit, even if he walks on. As in League and Dota: only a target that gets much too far away escapes a blow
    /// that has begun. For heroes that is 2 m past the reach. Everything else keeps the 250 mm of SPEC section 11.
    /// </summary>
    public class AttackReachTests
    {
        private static readonly HeroDef[] Everyone = { JinwooKit.Practice, BraumKit.Hero, KiteKit.Practice };
        private static readonly Vec2 FarAway = new Vec2(12_000, 0);

        [Fact]
        public void Nobody_walks_out_of_a_fist()
        {
            // From the very end of the reach, walking straight away from the tick of the press on.
            foreach (var hero in Everyone)
                foreach (var enemy in Everyone)
                {
                    var match = new PracticeMatch(hero, enemy, new Vec2(hero.Basic.RangeMm, 0));
                    match.At(0, Verb.AttackTarget, target: 4).At(0, Verb.Move, FarAway.X, seat: 3).Until(25);
                    Assert.Equal(new[] { 0 }, match.TicksOf(SimEventKind.AttackStarted));
                    Assert.Equal(hero.Basic.Damage, Assert.Single(match.LossesOf(match.Enemy)).Amount);
                    Assert.True(match.Enemy.Position.X > hero.Basic.RangeMm + 1_000);
                }
        }

        [Fact]
        public void Two_metres_past_the_reach_and_no_further()
        {
            foreach (var hero in new[] { JinwooKit.Practice, BraumKit.Hero })
                foreach (var (past, lands) in new[] { (2_000, true), (2_001, false) })
                {
                    var match = new PracticeMatch(hero, KiteKit.Practice, new Vec2(1_500, 0)).At(0, Verb.AttackTarget, target: 4).Until(hero.Basic.WindupTicks);
                    match.Enemy.Position = new Vec2(hero.Basic.RangeMm + past, 0);
                    match.Until(hero.Basic.WindupTicks + 1);
                    Assert.Equal(new[] { hero.Basic.WindupTicks }, match.TicksOf(lands ? SimEventKind.Damage : SimEventKind.Miss));
                    Assert.Equal(hero.Basic.PeriodTicks, match.Hero.AttackReadyTick); // spent either way
                }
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
