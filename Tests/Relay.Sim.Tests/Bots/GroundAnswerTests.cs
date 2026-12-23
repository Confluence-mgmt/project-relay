using Relay.Sim.Tests.World;

namespace Relay.Sim.Tests.Bots
{
    /// <summary>What bots do about the ground (SPEC section 15, Sable): the one she drew on, and the one who draws.</summary>
    public class GroundAnswerTests
    {
        private static readonly HeroDef Jinwoo = JinwooKit.Practice, Sable = SableKit.Practice;

        /// <summary>A bot of red in the upper lane against one hero of blue who does nothing. Everybody else is dead.</summary>
        private static (Simulation Match, MatchBots Bots) Lane(HeroDef blue, HeroDef red, BotSkill skill, ulong seed)
        {
            var world = new WorldState(1, new[] { blue, blue, blue, red, red, red });
            var match = new Simulation(world, new StageSet(), TestField.Map);
            for (int i = 0; i < 6; i++)
                if (i % 3 != 0) world.Heroes[i].Hp = 0;
            var bots = new MatchBots(TestField.Map, new[] { new BotPlayer(3, BotRole.UpperLane, skill, seed, "a") });
            while (world.Tick < 450) match.Step(bots.Think(world));
            return (match, bots);
        }

        [Fact]
        public void They_walk_off_the_ground_that_will_hurt_them()
        {
            // Near the edge of an Eclipse there is time to get out, and in its middle hardly any. Beginners stand in it more often.
            int Hurt(BotSkill skill, int asideMm)
            {
                int hurt = 0;
                for (ulong seed = 1; seed <= 20; seed++)
                {
                    var (match, bots) = Lane(Sable, Jinwoo, skill, seed);
                    var (sable, bot) = (match.World.Heroes[0], match.World.Heroes[3]);
                    bot.Position = new Vec2(4_000, 26_000);
                    sable.Position = bot.Position - new Vec2(9_000 + asideMm, 0);
                    for (int i = 0; i < 40; i++)
                    {
                        var orders = bots.Think(match.World).ToList();
                        if (i == 5) orders.Add(new StampedCommand(match.World.Tick, new Command(0, 1, 0, Verb.CastR, EntityIds.None, 9_000, 0)));
                        if (match.Step(orders).Events.Any(e => e.Kind == SimEventKind.Damage && e.SourceId == 1 && e.TargetId == 4 && e.Amount > 100)) hurt++;
                    }
                }
                return hurt;
            }
            int good = Hurt(BotSkill.Exact, 2_500), weak = Hurt(BotSkill.Beginner, 2_500);
            System.IO.File.AppendAllText("/tmp/T-136-build/dbg.txt", $"good {good} weak {weak}\n");
            Assert.InRange(good, 0, 12);
            Assert.True(weak > good, $"{weak} of 20 beginners were hurt, and {good} of the best.");
        }

        [Fact]
        public void Sable_uses_all_her_buttons()
        {
            var used = new HashSet<int>();
            int hits = 0;
            for (ulong seed = 1; seed <= 6; seed++)
            {
                var (match, bots) = Lane(Jinwoo, Sable, BotSkill.Strong, seed);
                var (foe, sable) = (match.World.Heroes[0], match.World.Heroes[3]);
                foe.Position = sable.Position - new Vec2(5_000, 0);
                var dbg = new List<string>();
                for (int i = 0; i < 900 && foe.IsAlive && sable.IsAlive; i++)
                {
                    var orders = bots.Think(match.World).ToList();
                    if (i % 30 == 0) orders.Add(new StampedCommand(match.World.Tick, new Command(0, i + 1, 0, i % 90 == 0 ? Verb.CastQ : Verb.AttackTarget, i % 90 == 0 ? EntityIds.None : 4, sable.Position.X - foe.Position.X, sable.Position.Y - foe.Position.Y)));
                    foreach (var e in match.Step(orders).Events)
                    {
                        if (e.Kind == SimEventKind.CastStarted && e.SourceId == 4) { used.Add(e.Amount); dbg.Add($"{i}:{(AbilitySlot)e.Amount}"); }
                        if (e.Kind == SimEventKind.Damage && e.SourceId == 4 && e.TargetId == 1) hits++;
                    }
                }
                System.IO.File.AppendAllText("/tmp/T-136-build/dbg.txt", $"{match.World.Tick} foe {foe.Hp} {foe.Position} sable {sable.Hp} {sable.Position} {string.Join(" ", dbg)}\n");
            }
            Assert.Equal(new[] { 0, 1, 2, 3 }, used.OrderBy(s => s));
            Assert.True(hits > 10);
        }

        [Fact]
        public void A_team_is_told_of_the_ground_and_not_of_who_drew_on_it()
        {
            var world = new WorldState(1, new[] { Sable, Sable, Sable, Jinwoo, Jinwoo, Jinwoo });
            _ = new Simulation(world, new StageSet(), TestField.Map);
            world.Heroes[3].Position = new Vec2(0, 26_000);
            world.SetGroundAreas(new[] { new GroundArea(Team.Blue, 1, 7, SableKit.Practice.Q!.Area!.Value, new Vec2(-3_000, 26_000), Direction.From(new Vec2(4, 3)), 0) });
            var red = Assert.Single(Relay.Sim.TeamView.Of(world, TestField.Map, Team.Red).Areas);
            Assert.Equal((new Vec2(3_000, 26_000), EntityIds.None, Team.Blue), (red.Place, red.OwnerId, red.Team)); // turned, as everything is for red
            Assert.True(red.Aim.X < 0 && red.Aim.Y > 0);
            Assert.Equal(new Vec2(-3_000, 26_000), Assert.Single(Relay.Sim.TeamView.Of(world, TestField.Map, Team.Blue).Areas).Place);
            world.Heroes[3].Position = new Vec2(40_000, 26_000);
            Assert.Empty(Relay.Sim.TeamView.Of(world, TestField.Map, Team.Red).Areas);
        }
    }
}
