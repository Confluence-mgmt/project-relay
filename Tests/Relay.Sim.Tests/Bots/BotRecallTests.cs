using Relay.Sim;
using Relay.Sim.Tests.World;

namespace Relay.Sim.Tests.Bots
{
    // The way home of a bot that is nearly dead (T-081). The upper road runs along y = 26000, the own fountain is at x = -68000.
    public class BotRecallTests
    {
        private static readonly MatchMap Map = TestField.Map;

        [Fact]
        public void Recalls_when_it_is_worth_it_and_does_nothing_else_until_it_is_home()
        {
            foreach (var skill in new[] { BotSkill.Beginner, BotSkill.Regular, BotSkill.Strong, BotSkill.Exact })
            {
                var (simulation, bots) = Hurt(new Vec2(-10_000, 26_000), skill);
                var world = simulation.World;
                var orders = new List<Command>();
                for (int i = 0; i < 240; i++) orders.AddRange(Step(simulation, bots));
                Assert.Equal(new Command(0, 1, orders[0].ClientTick, Verb.Recall, EntityIds.None, 0, 0), orders[0]);
                Assert.Single(orders, o => o.Verb == Verb.Recall);
                Assert.True((world.Heroes[0].Position - new Vec2(-68_000, 0)).Length < 5_000, $"{world.Heroes[0].Position}");
                Assert.True(orders.Count == 1 || orders[1].ClientTick >= orders[0].ClientTick + RecallStage.ChannelTicks);
            }
        }

        [Fact]
        public void Walks_when_it_is_near_or_not_alone()
        {
            Assert.Equal(Verb.Move, First(new Vec2(-50_000, 8_000)));
            Assert.Equal(Verb.Recall, First(new Vec2(-10_000, 26_000)));
            // A foe in sight, or one who has just gone.
            Assert.Equal(Verb.Move, First(new Vec2(-10_000, 26_000), world => world.Heroes[3].Position = new Vec2(-1_000, 26_000)));
            // Minions that would shoot at it.
            Assert.Equal(Verb.Move, First(new Vec2(-10_000, 26_000), world => world.SpawnMinion(UnitKind.RangedMinion, Team.Red, SmithLane.Upper, new Vec2(-4_000, 26_000), Direction.From(new Vec2(-1, 0)))));
            // Stunned: the button would be refused.
            Assert.NotEqual(Verb.Recall, First(new Vec2(-10_000, 26_000), world => world.Heroes[0].Statuses = new[] { new Status(StatusKind.Root, 4, 0, 999) }));
        }

        [Fact]
        public void Walks_away_from_a_gate_of_theirs_first()
        {
            // Their upper gate stands at 46 m. Nobody else is near, and nobody was.
            int reach = LaneNumbers.Of(UnitKind.Gate).ReachMm;
            Assert.Equal(Verb.Move, First(new Vec2(46_000 - reach + 300, 26_000)));
            Assert.Equal(Verb.Move, First(new Vec2(46_000 - reach - 700, 26_000))); // it would not get out in time if it had to
            Assert.Equal(Verb.Recall, First(new Vec2(46_000 - reach - 2_000, 26_000)));
        }

        [Fact]
        public void Walks_away_from_a_camp_first()
        {
            // Once the camps are there: beside one of theirs, and as far from it as from home.
            foreach (var (away, expected) in new[] { (2_500, Verb.Move), (7_500, Verb.Move), (10_000, Verb.Recall) })
            {
                var (simulation, _) = Hurt(default, BotSkill.Exact);
                var world = simulation.World;
                while (world.Tick < CampNumbers.FirstSpawnTick + 6) simulation.Step(Array.Empty<StampedCommand>());
                Vec2 camp = world.Camps[3].Place;
                Assert.True(world.Camps[3].IsAlive && camp.X > 0);
                // Towards the middle of the map there is no other camp.
                Direction.TryFrom(new Vec2(-camp.X, 0), out var west);
                Assert.Equal(expected, First(camp + west.Offset(away), world));
            }
        }

        [Fact]
        public void A_press_from_before_the_recall_is_forgotten()
        {
            // A dragon comes, and it makes up its mind to press its guard. Then it recalls, and somebody stops that much later: the old press is worth nothing.
            int planned = 0;
            for (ulong seed = 0; seed < 20; seed++)
            {
                planned += Presses(seed, recalls: false);
                Assert.Equal(0, Presses(seed, recalls: true));
            }
            Assert.True(planned >= 8, $"{planned}");

            static int Presses(ulong seed, bool recalls)
            {
                var world = new WorldState(1, Enumerable.Repeat(JinwooKit.Practice, 6).ToArray());
                world.Place(TestField.Crossroads);
                world.Heroes[0].Position = new Vec2(-4_500, 26_000);
                world.Heroes[3].Position = new Vec2(4_500, 26_000);
                var bots = new MatchBots(Map, new[] { new BotPlayer(0, BotRole.UpperLane, BotSkill.Exact, seed, "a", new[] { new Asks() }) });
                int presses = 0;
                for (world.Tick = 1; world.Tick < 120; world.Tick++)
                {
                    if (world.Tick == 13) world.Heroes[3].Cast = new ActiveCast(5, AbilitySlot.R, 12, Direction.From(new Vec2(-1, 0)));
                    // It has noticed by now, and the moment to press is still to come.
                    if (world.Tick == 25 && recalls) (world.Heroes[0].RecallStartTick, world.Heroes[3].Cast) = (25, null);
                    if (world.Tick == 90) world.Heroes[0].RecallStartTick = null;
                    presses += bots.Think(world).Count(o => o.Command.Verb == Verb.CastW);
                }
                return presses;
            }
        }

        [Fact]
        public void Walks_on_for_a_while_when_somebody_stops_it()
        {
            var (simulation, bots) = Hurt(new Vec2(24_000, 26_000), BotSkill.Exact);
            var world = simulation.World;
            for (int i = 0; i < 60 && !world.Heroes[0].RecallStartTick.HasValue; i++) Step(simulation, bots);
            Assert.True(world.Heroes[0].RecallStartTick.HasValue);
            int began = world.Tick;
            for (int i = 0; i < 30; i++) Assert.Empty(Step(simulation, bots));
            // Pushed out of it by something it never saw.
            world.Heroes[0].RecallStartTick = null;
            var orders = new List<Command>();
            while (world.Tick < began + 160) orders.AddRange(Step(simulation, bots));
            Assert.NotEmpty(orders);
            Assert.All(orders, o => Assert.Equal(Verb.Move, o.Verb));
            Assert.True(world.Heroes[0].Position.X < 14_000);
            while (world.Tick < began + 260) orders.AddRange(Step(simulation, bots));
            Assert.Contains(orders, o => o.Verb == Verb.Recall); // still far, and still alone
        }

        [Fact]
        public void Never_breaks_its_own_recall()
        {
            // Six of them for ten minutes. Whatever ends a recall early, it is no order of the bot.
            var simulation = new Simulation(new WorldState(4, new[] { JinwooKit.Hero, BraumKit.Hero, KiteKit.Hero, JinwooKit.Hero, BraumKit.Hero, KiteKit.Hero }), Map);
            var world = simulation.World;
            var bots = new MatchBots(Map, Enumerable.Range(0, 6).Select(s => new BotPlayer(s, MatchBots.RoleOf(s), BotSkill.Exact, 4, $"p{s}")).ToArray());
            int begun = 0, home = 0;
            while (world.Tick < 18_000 && !world.IsOver)
            {
                var orders = bots.Think(world);
                Assert.All(orders, o => Assert.False(world.Heroes[o.Command.Seat].RecallStartTick.HasValue));
                var tick = simulation.Step(orders);
                begun += tick.Announcements.Count(a => a.Kind == MatchEventKind.RecallStarted);
                home += tick.Announcements.Count(a => a.Kind == MatchEventKind.RecallEnded && a.Amount == 1);
                Assert.DoesNotContain(tick.CastRefusals, r => orders.Any(o => o.Command.Seat == r.Seat && o.Command.Sequence == r.Sequence && o.Command.Verb == Verb.Recall));
            }
            Assert.True(begun >= 5 && home * 10 >= begun * 7, $"{home} of {begun} got home");
        }

        [Fact]
        public void Does_not_know_the_cooldowns_of_its_friends()
        {
            // No player is told them. What a friend casts anybody can watch, so from then on it counts.
            int fresh = Odds(world => { }), spent = Odds(world =>
            {
                for (int slot = 0; slot < 4; slot++) world.Heroes[1].Abilities[slot] = new AbilityState(0, 9_999, 9_999);
            });
            int watched = Odds(world => world.Heroes[1].Cast = new ActiveCast(5, AbilitySlot.Q, world.Tick, Direction.From(new Vec2(1, 0))));
            Assert.Equal(fresh, spent);
            Assert.True(watched < fresh, $"{watched} {fresh}");

            static int Odds(Action<WorldState> change)
            {
                var (simulation, _) = Hurt(new Vec2(-2_000, 26_000), BotSkill.Exact);
                var world = simulation.World;
                world.Heroes[0].Hp = world.Heroes[0].MaxHp;
                world.Heroes[1].Position = new Vec2(-3_000, 26_000);
                world.Heroes[3].Position = new Vec2(2_000, 26_000);
                world.Tick = 6;
                change(world);
                var asks = new Asks();
                var bot = new BotPlayer(0, BotRole.UpperLane, BotSkill.Exact, 1, "a", new[] { asks });
                for (int i = 0; i < 6; i++, world.Tick += 6) bot.Think(world.Tick, TeamView.Of(world, Map, Team.Blue));
                return asks.Last;
            }
        }

        [Fact]
        public void Knows_only_a_cast_that_it_saw_begin()
        {
            // A foe casts, and only then steps out from behind something. A player is told nothing of that cast.
            Assert.True(IsSeen(from: 0, cast: 40));
            Assert.True(IsSeen(from: 36, cast: 40));
            Assert.False(IsSeen(from: 48, cast: 40));

            static bool IsSeen(int from, int cast)
            {
                var (simulation, _) = Hurt(new Vec2(-2_000, 26_000), BotSkill.Exact);
                var world = simulation.World;
                var asks = new Asks();
                var bot = new BotPlayer(0, BotRole.UpperLane, BotSkill.Exact, 1, "a", new[] { asks });
                for (world.Tick = 6; world.Tick <= 66; world.Tick += 6)
                {
                    world.Heroes[3].Position = world.Tick >= from ? new Vec2(2_000, 26_000) : new Vec2(60_000, 0);
                    if (world.Tick > cast) world.Heroes[3].Cast = new ActiveCast(5, AbilitySlot.Q, cast, Direction.From(new Vec2(-1, 0)));
                    bot.Think(world.Tick, TeamView.Of(world, Map, Team.Blue));
                }
                Assert.Equal(1, asks.Foes);
                return asks.SeesCast;
            }
        }

        private sealed class Asks : IBotMode
        {
            public int Last { get; private set; }
            public int Foes { get; private set; }
            public bool SeesCast { get; private set; }

            public int Desire(BotScene scene)
            {
                Last = scene.Odds(scene.Me.Place);
                Foes = scene.Foes.Count;
                SeesCast = Foes > 0 && scene.Foes[0].Cast.HasValue;
                return 0;
            }

            public BotWish Act(BotScene scene) => default;
        }

        private static Verb? First(Vec2 place, WorldState match)
        {
            match.Heroes[0].Position = place;
            return First(match);
        }

        private static Verb? First(Vec2 place, Action<WorldState>? change = null)
        {
            var (simulation, _) = Hurt(place, BotSkill.Exact);
            change?.Invoke(simulation.World);
            return First(simulation.World);
        }

        private static Verb? First(WorldState world)
        {
            // Not hurt yet, so that it has a second to look around.
            world.Heroes[0].Hp = JinwooKit.Hero.MaxHp;
            var statue = Bot(BotSkill.Exact);
            for (int i = 0; i < 60; i++)
            {
                if (i == 36) world.Heroes[0].Hp = 146; // a sixth
                var orders = statue.Think(world);
                if (i >= 36 && orders.Count > 0) return orders[0].Command.Verb;
                world.Tick++; // the match stands still
            }
            return null;
        }

        private static IReadOnlyList<Command> Step(Simulation simulation, MatchBots bots)
        {
            var orders = bots.Think(simulation.World);
            simulation.Step(orders);
            return orders.Select(o => o.Command).ToArray();
        }

        private static MatchBots Bot(BotSkill skill) =>
            new(Map, new[] { new BotPlayer(0, BotRole.UpperLane, skill, 1, "a", BotPlayer.UsualModes().Where(m => m.GetType().Name == "RetreatMode").ToArray()) });

        /// <summary>Two minutes before the first camp and wave would matter: only the hero in seat 0 is on the map, with little HP.</summary>
        private static (Simulation, MatchBots) Hurt(Vec2 place, BotSkill skill)
        {
            var simulation = new Simulation(new WorldState(1, Enumerable.Repeat(JinwooKit.Hero, 6).ToArray()), Map);
            simulation.Step(Array.Empty<StampedCommand>());
            simulation.World.Heroes[0].Position = place;
            simulation.World.Heroes[0].Hp = 146; // a sixth
            return (simulation, Bot(skill));
        }
    }
}
