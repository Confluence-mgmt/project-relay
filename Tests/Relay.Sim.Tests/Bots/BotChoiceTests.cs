using Relay.Sim;
using Relay.Sim.Tests.World;

namespace Relay.Sim.Tests.Bots
{
    /// <summary>Bots choose like people: with one press, in the 15 seconds in which it is offered, for the build they go for.</summary>
    public class BotChoiceTests
    {
        private const int SpecOpens = 3_600, SpecCounts = 4_050, UpgradeOpens = 10_800, UpgradeCounts = 11_250;

        private static readonly HeroDef[] Kits = { JinwooKit.Hero, BraumKit.Hero, KiteKit.Hero, JinwooKit.Hero, BraumKit.Hero, KiteKit.Hero };

        private static MatchBots Six(ulong seed, ChoiceNode? plan = null) =>
            new(TestField.Map, Enumerable.Range(0, 6).Select(seat => new BotPlayer(seat, MatchBots.RoleOf(seat), BotSkill.Regular, seed, "b" + seat, plan: plan)).ToArray());

        /// <summary>The units stand still, so that the clock can jump.</summary>
        private static Simulation Quiet()
        {
            var idle = new IdleStages();
            return new Simulation(new WorldState(3, Kits), new StageSet { Lanes = idle, Camps = idle, Smith = idle, Economy = idle, Ending = idle }, TestField.Map, TestField.Map.Field);
        }

        [Fact]
        public void Each_gets_what_it_goes_for()
        {
            var simulation = Quiet();
            var bots = Six(3);
            var world = simulation.World;
            foreach (var (opens, counts, isUpgrade) in new[] { (SpecOpens, SpecCounts, false), (UpgradeOpens, UpgradeCounts, true) })
            {
                world.Tick = opens - 5;
                world.Heroes[2].Hp = 0; // the dead choose too
                var pressed = new List<(int Tick, int Seat, int Choice)>();
                while (world.Tick <= counts)
                {
                    var orders = bots.Think(world);
                    pressed.AddRange(orders.Where(o => o.Command.Verb == Verb.Choose).Select(o => (world.Tick, o.Command.Seat, o.Command.TargetId)));
                    Assert.Empty(simulation.Step(orders).ChoiceRefusals);
                }
                Assert.Equal(new[] { 0, 1, 2, 3, 4, 5 }, pressed.Select(p => p.Seat).Order());
                Assert.All(pressed, p => Assert.InRange(p.Tick, opens + 30, counts - 200));
                Assert.True(pressed.Select(p => p.Tick).Distinct().Count() > 3);
                Assert.All(pressed, p => Assert.Equal(isUpgrade ? 2 + (int)bots.Bots[p.Seat].Plan.Upgrade!.Value : (int)bots.Bots[p.Seat].Plan.Branch, p.Choice));
                foreach (var hero in world.Heroes.Where(h => h.Cast == null))
                {
                    var plan = bots.Bots[hero.Seat].Plan;
                    Assert.Equal(SpecChoice.Of(hero.Kit.Stats!, isUpgrade ? plan : new ChoiceNode(plan.Branch)), hero.Spec);
                }
            }
        }

        [Fact]
        public void All_builds_are_played()
        {
            var plans = Enumerable.Range(1, 40).SelectMany(seed => Six((ulong)seed).Bots.Select(b => b.Plan)).ToArray();
            foreach (var group in new[] { ChoiceSide.Left, ChoiceSide.Right }.SelectMany(b => new[] { new ChoiceNode(b, ChoiceSide.Left), new ChoiceNode(b, ChoiceSide.Right) }))
                Assert.InRange(plans.Count(p => p.Equals(group)), 35, 85);
            // A beginner lets the clock choose.
            var slow = new BotPlayer(0, BotRole.Jungle, BotSkill.Beginner, 1, "b");
            Assert.All(new[] { SpecOpens, SpecCounts - 1 }, tick => Assert.Null(slow.Choose(tick, ChoiceTier.Branch)));
            Assert.Equal(Six(8).Bots.Select(b => b.Plan), Six(8).Bots.Select(b => b.Plan));
            var wanted = new ChoiceNode(ChoiceSide.Right, ChoiceSide.Left);
            Assert.All(Six(8, wanted).Bots, b => Assert.Equal(wanted, b.Plan));
        }

        /// <summary>The player has chosen the spec, then he is gone: the bot takes the upgrade of that one.</summary>
        [Fact]
        public void Who_takes_over_keeps_the_spec()
        {
            var simulation = Quiet();
            simulation.World.Choices = simulation.World.Choices.Pick(SpecOpens, 0, new ChoiceNode(ChoiceSide.Left)).Next;
            simulation.World.Tick = UpgradeOpens;
            var bots = Six(3, new ChoiceNode(ChoiceSide.Right, ChoiceSide.Right));
            while (simulation.World.Tick < UpgradeCounts) simulation.Step(bots.Think(simulation.World));
            Assert.Equal(new ChoiceNode(ChoiceSide.Left, ChoiceSide.Right), simulation.World.Choices.Of(0).Picked);
        }

        /// <summary>A wall stands across the whole way home. The bot moves in front of it.</summary>
        [Fact]
        public void Nobody_stands_before_a_closed_wall()
        {
            var simulation = new Simulation(3, Kits, TestField.Map);
            var world = simulation.World;
            simulation.Step(Array.Empty<StampedCommand>());
            var place = new Vec2(-45_321, -20_634); // where it happened, in a real match
            world.Heroes[2].Position = place;
            world.Heroes[2].Hp = world.Heroes[2].MaxHp / 10;
            world.SetRamparts(new[] { new Rampart(Team.Red, 5, 1, new Vec2(-46_302, -22_643), Direction.From(new Vec2(-993_743, 111_688)), 5_000, 500, 0, 1_000) });
            var bots = new MatchBots(TestField.Map, new[] { new BotPlayer(2, BotRole.LowerLane, BotSkill.Regular, 1, "a") });
            int stands = 0, longest = 0;
            for (int i = 0; i < 300; i++)
            {
                var before = world.Heroes[2].Position;
                simulation.Step(bots.Think(world));
                stands = world.Heroes[2].Position == before && world.Heroes[2].MoveGoal.HasValue ? stands + 1 : 0;
                longest = Math.Max(longest, stands);
            }
            Assert.InRange(longest, 0, 45);
        }

        /// <summary>The foe has stepped behind him. The shield is no use against him now, but the shout is.</summary>
        [Theory]
        [InlineData(SpecId.Vanguard, true)]
        [InlineData(SpecId.Warrior, false)]
        public void He_holds_the_shield_until_he_has_shouted(SpecId spec, bool holds)
        {
            var simulation = new Simulation(3, Enumerable.Repeat(BraumKit.Hero, 6).ToArray(), TestField.Map);
            var world = simulation.World;
            simulation.Step(Array.Empty<StampedCommand>());
            world.Heroes[0].Take(new HeroSpec(spec), world.Tick);
            var bots = new MatchBots(TestField.Map, new[] { new BotPlayer(0, BotRole.UpperLane, BotSkill.Exact, 1, "a") });
            void Stand() => (world.Heroes[0].Position, world.Heroes[3].Position) = (new Vec2(0, 26_000), new Vec2(2_000, 26_000));
            Stand();
            for (int i = 0; i < 20; i++, Stand()) { bots.Think(world); simulation.Step(Array.Empty<StampedCommand>()); } // he has noticed the foe
            simulation.Step(new[] { new StampedCommand(world.Tick, new Command(0, 1, 0, Verb.CastW, 0, -1_000, 0)) });
            Assert.True(world.Heroes[0].IsBlocking);
            int up = 0;
            for (; up < 11 && world.Heroes[0].IsBlocking; up++, Stand()) simulation.Step(bots.Think(world));
            Assert.Equal(holds, up == 11);
        }

        /// <summary>A Vanguard shouts at who is near, and holds his shield until he has. A Warrior does not raise it for that.</summary>
        [Theory]
        [InlineData(SpecId.Vanguard, 2_000, true)]
        [InlineData(SpecId.Vanguard, 6_000, false)]
        [InlineData(SpecId.Warrior, 2_000, false)]
        public void A_Vanguard_shouts(SpecId spec, int distance, bool shouts)
        {
            var simulation = new Simulation(3, Enumerable.Repeat(BraumKit.Hero, 6).ToArray(), TestField.Map);
            var world = simulation.World;
            simulation.Step(Array.Empty<StampedCommand>());
            world.Heroes[0].Take(new HeroSpec(spec, UpgradeId.None), world.Tick);
            var bots = new MatchBots(TestField.Map, new[] { new BotPlayer(0, BotRole.UpperLane, BotSkill.Exact, 1, "a") });
            var taunted = new List<int>();
            for (int i = 0; i < 60; i++)
            {
                (world.Heroes[0].Position, world.Heroes[3].Position) = (new Vec2(0, 26_000), new Vec2(distance, 26_000));
                var tick = simulation.Step(bots.Think(world));
                taunted.AddRange(tick.Events.Where(e => e.Kind == SimEventKind.StatusApplied && e.Amount == (int)StatusKind.Taunt).Select(e => e.TargetId));
            }
            Assert.Equal(shouts, taunted.Count > 0);
            Assert.All(taunted, t => Assert.Equal(4, t));
        }
    }
}
