using Relay.Content;
using Relay.Sim;
using Relay.Tools.Playtest;

namespace Relay.Tools.Tests.Playtests
{
    // Each measurement once where it must say yes and once where it must say no. None depends on a rule that a ticket may change.
    public class MeasureTests
    {
        private static readonly MatchMap Map = MatchMaps.FullCrossroads.Map;

        [Fact]
        public void A_button_that_never_answers_is_dead_and_one_that_always_does_is_not()
        {
            var basic = new BasicAttackDef(100, 2_000, 30, 6, 0);
            var locked = new AbilityDef(200, 0, guard: new GuardDef(6, 60), unlockTick: 1_000_000);
            var open = new AbilityDef(200, 0, guard: new GuardDef(6, 60)); // a guard may always interrupt a blow
            var hero = new HeroDef(1_200, 5_500, 500, basic, q: locked, w: open);
            Assert.Equal(100, ButtonBench.DeadPresses(hero, AbilitySlot.Q, 1_700).Percent);
            Assert.Equal(0, ButtonBench.DeadPresses(hero, AbilitySlot.W, 1_700).Percent);
        }

        [Fact]
        public void A_body_looks_away_from_30_degrees_on()
        {
            var east = Direction.From(new Vec2(1, 0));
            Assert.False(ButtonBench.LooksAway(east, new Vec2(5_000, 0)));
            Assert.False(ButtonBench.LooksAway(east, new Vec2(5_000, 2_000)));
            Assert.True(ButtonBench.LooksAway(east, new Vec2(5_000, 5_000)));
            Assert.True(ButtonBench.LooksAway(east, new Vec2(-5_000, 0)));

            // A button that is still locked turns nobody, so he goes on looking where he walks: wrong for seven of eight cursors.
            var hero = new HeroDef(1_200, 5_500, 500, new BasicAttackDef(100, 2_000, 30, 6, 0), q: new AbilityDef(200, 0, guard: new GuardDef(6, 60), unlockTick: 1_000_000));
            Assert.Equal(87.5, ButtonBench.BodyOff(hero, AbilitySlot.Q, hero.Q!).Percent, 1);
        }

        [Fact]
        public void Hitting_back_is_seen_when_it_happens()
        {
            Assert.True(ButtonBench.HitsWhoStandsBesideHim(JinwooKit.Hero, Verb.AttackTarget));
            Assert.False(ButtonBench.HitsWhoStandsBesideHim(JinwooKit.Hero, Verb.Move)); // he walks off
        }

        [Fact]
        public void Nothing_to_do_is_counted_after_the_start_and_only_without_anything_near()
        {
            var alone = Watch(700, world => { });
            Assert.Equal(100, alone.Idle[0]); // from 0:20 on, at the fountain
            Assert.Equal(100, alone.LongestIdle[0]);
            Assert.Equal(600, alone.LongestIdleTick[0]);

            var together = Watch(700, world =>
            {
                world.Heroes[0].Position = new Vec2(-1_000, 26_000);
                world.Heroes[3].Position = new Vec2(8_000, 26_000);
            });
            Assert.Equal(0, together.Idle[0]);
            Assert.Equal(0, together.Idle[3]);
            Assert.Equal(100, together.Idle[1]);

            // The dead have nothing to do, whoever stands beside them. Whom he cannot see is nothing to do either.
            Assert.Equal(0, Still(new Vec2(-19_000, 16_000), 1_200).Idle[0]);
            Assert.Equal(100, Still(new Vec2(-19_000, 16_000), 0).Idle[0]);
            Assert.Equal(100, Still(new Vec2(-21_000, 13_750), 1_200).Idle[0]);

            static FeelRecord Still(Vec2 foe, int hp)
            {
                var world = Placed();
                (world.Heroes[0].Position, world.Heroes[0].Hp) = (new Vec2(-21_000, 20_750), hp);
                world.Heroes[3].Position = foe;
                var watcher = new FeelWatcher(new FeelRecord(), Map);
                while (world.Tick < 700)
                {
                    watcher.Before(world, Array.Empty<StampedCommand>());
                    world.Tick++;
                    watcher.After(world, new TickData());
                }
                return watcher.Record;
            }
        }

        [Fact]
        public void A_kill_belongs_to_the_killer_and_a_death_to_the_dead()
        {
            var record = Watch(40, world =>
            {
                world.Heroes[0].Position = new Vec2(-1_000, 26_000);
                world.Heroes[3].Position = new Vec2(500, 26_000);
                world.Heroes[3].Hp = 50;
            }, new Command(0, 1, 0, Verb.AttackTarget, 4, 0, 0));
            Assert.Equal(new[] { 1, 0, 0, 0, 0, 0 }, record.Kills);
            var death = Assert.Single(record.Deaths);
            Assert.Equal(3, death.Seat);
            Assert.Equal(0, death.OpenTicks);
            Assert.False(death.IsUnseen);
            Assert.True(record.Dead[3] > 0);
            Assert.Equal(0, record.Dead[0]);
        }

        [Fact]
        public void A_refused_press_is_counted_by_what_he_was_doing()
        {
            var world = Placed();
            var watcher = new FeelWatcher(new FeelRecord(), Map);
            world.Heroes[0].Windup = new AttackWindup(1, 4, 0);
            watcher.Before(world, Array.Empty<StampedCommand>());
            var tick = new TickData();
            tick.CastRefusals.Add(new CastRefusal(0, 1, CastRefusalReason.Busy));
            tick.CastRefusals.Add(new CastRefusal(1, 1, CastRefusalReason.Busy));
            tick.CastRefusals.Add(new CastRefusal(2, 1, CastRefusalReason.NotReady)); // his own fault
            world.Tick++;
            watcher.After(world, tick);
            Assert.Equal(new[] { 1, 0, 0, 0, 0, 0 }, watcher.Record.DeadPresses);
            Assert.Equal(new[] { 0, 1, 0, 0, 0, 0 }, watcher.Record.LockedPresses);
        }

        [Fact]
        public void Blue_wins_are_the_wins_of_the_people()
        {
            var table = Table.All(HeroSheet.All).Single(t => t.Name == "team-beginner");
            FeelRecord Won(Team? by)
            {
                var record = new FeelRecord { Winner = by, Ticks = 18_000 };
                record.Kills[0] = 3;  // a person
                record.Kills[3] = 60; // a bot
                record.Deaths.Add(new FeelDeath(1, 500, 0, 100, false));
                record.Deaths.Add(new FeelDeath(4, 500, 0, 100, false));
                return record;
            }
            var sheet = new Sheet();
            MatchBench.Write(sheet, HeroSheet.All, new[] { (table, Won(Team.Blue)), (table, Won(Team.Blue)), (table, Won(Team.Blue)), (table, Won(Team.Red)) });
            Assert.Equal(75, sheet.Of("team.beginner.win_percent"));
            Assert.Equal(1, sheet.Of("team.beginner.kills"));             // three a match among three people
            Assert.Equal(3, sheet.Of("team.beginner.kills_per_death"), 6); // twelve to four
        }

        [Fact]
        public void He_acts_on_what_he_sees_only_after_his_reaction()
        {
            const int appears = 60;
            int First(double seconds)
            {
                var foe = new Vec2(-19_000, 26_000);
                return FirstOrderOn(4, new PersonProfile { ReactionSeconds = seconds, ReactionSpread = 0 }, (world, t) => world.Heroes[3].Position = t < appears ? new Vec2(60_000, 0) : foe);
            }
            int quick = First(0.2), slow = First(1.0);
            Assert.InRange(quick, appears + 8, appears + 45); // eye, hand and line
            Assert.InRange(slow, appears + 32, appears + 90);
        }

        [Fact]
        public void He_does_not_know_who_sits_in_brush()
        {
            // With a weak enemy hidden in the patch he does exactly what he does with nobody there. Beside the patch he goes for him.
            var brush = new Vec2(-21_000, 13_750); // 7 m from him
            Assert.Contains(CrossroadsMap.Brush, b => b.Contains(brush));
            Assert.Equal(Orders(new Vec2(60_000, 0)), Orders(brush));
            Assert.NotEqual(Orders(new Vec2(60_000, 0)), Orders(new Vec2(-19_000, 16_000)));

            static List<string> Orders(Vec2 foe)
            {
                var world = Placed();
                (world.Heroes[3].Position, world.Heroes[3].Hp) = (foe, 400);
                world.Heroes[0].Position = new Vec2(-21_000, 20_750);
                var person = new Person(0, 3);
                var orders = new List<string>();
                for (; world.Tick < 300; world.Tick++)
                    if (person.Play(world, Map) is Command o) orders.Add($"{world.Tick} {o.Verb} {o.TargetId} {o.AimXMm} {o.AimYMm}");
                Assert.True(orders.Count > 5);
                return orders;
            }
        }

        [Fact]
        public void He_does_not_press_twice_while_the_first_press_is_on_its_way()
        {
            var world = Placed();
            var person = new Person(0, 3, PersonProfile.Machine);
            world.Heroes[3].Position = new Vec2(-19_500, 26_000);
            int last = -1_000, presses = 0;
            for (; world.Tick < 400; world.Tick++)
            {
                if (!(person.Play(world, Map) is Command order) || order.Verb != Verb.CastQ) continue; // nobody carries it out, so it stays ready
                Assert.True(world.Tick - last >= 9, $"{world.Tick - last} ticks after the last one");
                last = world.Tick;
                presses++;
            }
            Assert.True(presses > 3);
        }

        /// <summary>The person of seat 0 stands on the upper road, the others are far away. No order is carried out.</summary>
        private static WorldState Placed()
        {
            var world = new WorldState(1, Enumerable.Repeat(JinwooKit.Hero, 6).ToArray());
            _ = new Simulation(world, Map);
            world.Heroes[0].Position = new Vec2(-21_000, 26_000);
            return world;
        }

        private static int FirstOrderOn(int id, PersonProfile profile, Action<WorldState, int> stage)
        {
            var world = Placed();
            world.Heroes[3].Hp = 400; // worth a fight for anyone
            var person = new Person(0, 3, profile);
            for (; world.Tick < 300; world.Tick++)
            {
                stage(world, world.Tick);
                if (person.Play(world, Map) is Command order && order.TargetId == id) return world.Tick;
            }
            return int.MaxValue;
        }

        private static FeelRecord Watch(int ticks, Action<WorldState> stage, params Command[] orders)
        {
            var simulation = new Simulation(1, Enumerable.Repeat(JinwooKit.Hero, 6).ToArray(), Map);
            var watcher = new FeelWatcher(new FeelRecord(), Map);
            stage(simulation.World);
            for (int t = 0; t < ticks; t++)
            {
                var now = t == 0 ? orders.Select(o => new StampedCommand(0, o)).ToArray() : Array.Empty<StampedCommand>();
                watcher.Before(simulation.World, now);
                watcher.After(simulation.World, simulation.Step(now));
            }
            return watcher.Close(simulation.World);
        }
    }
}
