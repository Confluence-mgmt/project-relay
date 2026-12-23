using Relay.Sim;
using Relay.Sim.Tests.World;

namespace Relay.Sim.Tests.Bots
{
    // One scene for each thing a bot can be busy with. The upper road runs along y = 26000, their upper gate stands at x = 46000, ours at -46000.
    public class BotModeTests
    {
        private static readonly MatchMap Map = TestField.Map;

        [Fact]
        public void Assault_goes_in_with_the_wave()
        {
            // Three minions reach the gate, and a healthy foe stands beside it. He does not matter.
            var world = At(5 * 1_800);
            Put(world, 0, 40_000, 26_000);
            Put(world, 3, 46_000, 22_500);
            Wave(world, Team.Blue, 39_000);
            Is(world, 0, "AssaultMode", BotWishKind.Attack, TestField.RedUpperGate);

            // Without the wave there is nothing to win there.
            world = At(5 * 1_800);
            Put(world, 0, 34_000, 26_000);
            Put(world, 3, 46_000, 22_500);
            Assert.NotEqual("AssaultMode", Ask(world, 0).Mode);

            // Late, whoever would lose at 15:00 goes from anywhere. Whoever would win stays in his lane.
            foreach (var (hurt, isGoing) in new[] { (Team.Blue, true), (Team.Red, false) })
            {
                world = At(10 * 1_800);
                Put(world, 0, 0, 26_000);
                ref Structure gate = ref world.Structures[hurt == Team.Blue ? 1 : 4];
                gate.State = gate.State.Hit(gate.State.NextTick - 1, 1_000, 10_000).Next;
                Assert.Equal(isGoing, Ask(world, 0).Mode == "AssaultMode");
            }
        }

        [Fact]
        public void Siege_finishes_a_gate_among_foes()
        {
            // Alone against three alive, so no assault. But the gate falls to the next blows.
            var world = At(5 * 1_800);
            Kill(world, 1);
            Put(world, 0, 42_500, 26_000);
            Put(world, 3, 46_000, 21_000);
            Wave(world, Team.Blue, 40_000);
            for (int i = 0; i < 40 && world.Structures[4].State.Hp > 300; i++)
                world.Structures[4].State = world.Structures[4].State.Hit(world.Structures[4].State.NextTick - 1, 1_000, 10_000).Next;
            Is(world, 0, "SiegeMode", BotWishKind.Attack, TestField.RedUpperGate);
        }

        [Fact]
        public void Defend_comes_from_the_jungle()
        {
            var world = At(5 * 1_800);
            Put(world, 1, -39_000, 0);
            Put(world, 0, -44_000, 24_000);
            Put(world, 3, -38_000, 26_000);
            Wave(world, Team.Red, -37_000);
            var (mode, wish) = Ask(world, 1);
            Assert.Equal("DefendMode", mode);
            Assert.True(wish.Kind == BotWishKind.Walk && (wish.Place - new Vec2(-46_000, 26_000)).Length < 5_000 || EntityIds.IsMinion(wish.TargetId), $"{wish.Kind} {wish.Place}");
        }

        [Fact]
        public void Help_goes_where_a_hurt_foe_fights_a_friend()
        {
            var world = At(5 * 1_800);
            Put(world, 1, -27_000, 13_000);
            Put(world, 0, -14_000, 26_000);
            Put(world, 3, -8_000, 26_000);
            world.Heroes[3].Hp = 700;
            Is(world, 1, "HelpMode", BotWishKind.Walk, 0, world.Heroes[3].Position);
            world.Heroes[0].Hp = 0; // nobody is there to help
            Assert.NotEqual("HelpMode", Ask(world, 1).Mode);
        }

        [Fact]
        public void Group_goes_through_the_hole_together()
        {
            // Late, ahead, and their upper gate is down: the jungle bot joins the wave there instead of the next camp.
            var world = At(10 * 1_800);
            world.Structures[4].State = world.Structures[4].State.Hit(world.Structures[4].State.NextTick - 1, 1_000_000, 10_000).Next;
            Put(world, 1, 0, 0);
            Put(world, 0, 20_000, 26_000);
            Wave(world, Team.Blue, 22_000);
            var (mode, wish) = Ask(world, 1);
            Assert.Equal("GroupMode", mode);
            Assert.True(wish.Kind == BotWishKind.Walk && wish.Place.Y > 20_000 && wish.Place.X > 10_000, $"{wish.Kind} {wish.Place}");
        }

        private static WorldState At(int tick)
        {
            var world = new WorldState(1, Enumerable.Repeat(JinwooKit.Hero, 6).ToArray());
            world.Place(TestField.Crossroads);
            // So that hits belong to a tick, and gates know that a wave is near. Nobody stands anywhere yet.
            var units = Enumerable.Range(0, world.UnitCount).Select(world.UnitAt).Where(u => u.Team.HasValue).Select(u => new LaneUnit(u.Id, u.Kind, u.Team!.Value, u.Place, u.IsAlive)).ToList();
            units.Add(new LaneUnit(900, UnitKind.MeleeMinion, Team.Blue, new Vec2(46_000, 28_500), true));
            units.Add(new LaneUnit(901, UnitKind.MeleeMinion, Team.Red, new Vec2(-46_000, 28_500), true));
            for (int i = 0; i < world.Structures.Length; i++)
            {
                ref Structure structure = ref world.Structures[i];
                structure.State = structure.State.Act(0, units.Single(u => u.Id == TestField.BlueCore + i), units).Next;
            }
            world.Tick = tick;
            return world;
        }

        private static void Put(WorldState world, int seat, int x, int y) => world.Heroes[seat].Position = new Vec2(x, y);
        private static void Kill(WorldState world, int seat) => world.Heroes[seat].Hp = 0;

        /// <summary>Three on the upper road, the first one here.</summary>
        private static void Wave(WorldState world, Team team, int x)
        {
            for (int i = 0; i < 3; i++)
                world.SpawnMinion(UnitKind.MeleeMinion, team, SmithLane.Upper, new Vec2(x + (team == Team.Blue ? -800 : 800) * i, 26_000), Direction.From(new Vec2(1, 0)));
        }

        private static void Is(WorldState world, int seat, string mode, BotWishKind kind, int target = 0, Vec2 place = default)
        {
            var (won, wish) = Ask(world, seat);
            Assert.Equal((mode, kind, target, place), (won, wish.Kind, wish.TargetId, wish.Place));
        }

        /// <summary>Who has looked at the same scene for a second, so that he has noticed everybody.</summary>
        private static (string? Mode, BotWish Wish) Ask(WorldState world, int seat)
        {
            var bot = new BotPlayer(seat, MatchBots.RoleOf(seat), BotSkill.Regular, 1, "a");
            BotWish last = default;
            int start = world.Tick;
            for (; world.Tick <= start + 36; world.Tick += BotSkill.Regular.ThinkTicks)
                last = bot.Think(world.Tick, TeamView.Of(world, Map, world.Heroes[seat].Team)) ?? last;
            world.Tick = start;
            return (bot.Mode?.GetType().Name, last);
        }
    }
}
