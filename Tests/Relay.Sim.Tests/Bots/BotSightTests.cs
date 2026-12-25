using System.Text.Json;
using Relay.Sim;
using Relay.Sim.Tests.World;
using Xunit.Abstractions;

namespace Relay.Sim.Tests.Bots
{
    // Bots that play a whole match are given a TeamView and nothing else, so what is not in it they cannot know.
    public class BotSightTests
    {
        private static readonly MatchMap Map = TestField.Map;

        private readonly ITestOutputHelper _output;

        public BotSightTests(ITestOutputHelper output) => _output = output;

        [Fact]
        public void Knows_only_what_it_sees()
        {
            var (simulation, bots) = Six(BotSkill.Exact);
            var world = simulation.World;
            int hiddenHeroes = 0, seenHeroes = 0, hiddenMinions = 0, hiddenCamps = 0, differentTimers = 0;
            while (world.Tick < 5_400)
            {
                if (world.Tick % 90 == 0)
                {
                    foreach (var team in new[] { Team.Blue, Team.Red })
                    {
                        string before = Written(world, team);
                        var other = Changed(world, team, ref hiddenHeroes, ref hiddenMinions);
                        Assert.Equal(before, Written(other, team));

                        // What it does see is all there, and right.
                        var view = TeamView.Of(world, Map, team);
                        var expected = world.Heroes.Where(h => h.IsAlive && h.Team != team && Sees(world, team, world.UnitAt(h.Seat))).ToArray();
                        seenHeroes += expected.Length;
                        Assert.Equal(expected.Select(h => (h.EntityId, h.Hp, Turned(team, h.Position))), view.Foes.Select(f => (f.Id, f.Hp, f.Place)));
                        Assert.All(view.Minions.Where(m => !m.IsOwn), m => Assert.True(world.TryFind(m.Id, out var unit) && Sees(world, team, unit)));
                        foreach (var camp in view.Camps)
                        {
                            world.TryFind(camp.Id, out var unit);
                            bool isSeen = unit.IsAlive && Sees(world, team, unit);
                            Assert.Equal(isSeen ? unit.Hp : 0, camp.Hp);
                            if (!isSeen && unit.IsAlive) hiddenCamps++;
                            // Each team has its own timers. Those of the other one would tell where it has been.
                            var state = world.Camps[camp.Id - EntityIds.FirstCamp].State;
                            Assert.Equal(state.TimerFor(team), camp.Timer);
                            if (!state.TimerFor(Team.Blue).Equals(state.TimerFor(Team.Red))) differentTimers++;
                        }
                    }
                }
                var tick = simulation.Step(bots.Think(world));
                // Nobody ever attacks someone the team does not see: the rules would answer "nobody there".
                Assert.Empty(tick.Rejections);
            }
            Assert.True(hiddenHeroes > 20 && seenHeroes > 20 && hiddenMinions > 20 && hiddenCamps > 20 && differentTimers > 20, $"{hiddenHeroes} {seenHeroes} {hiddenMinions} {hiddenCamps} {differentTimers}");
        }

        [Fact]
        public void A_red_bot_sees_the_same_map_as_a_blue_one()
        {
            var world = new WorldState(1, Enumerable.Repeat(JinwooKit.Hero, 6).ToArray());
            world.Place(TestField.Crossroads);
            Direction east = Direction.From(new Vec2(1, 0));
            for (int i = 0; i < 2; i++)
            {
                world.SpawnMinion(UnitKind.MeleeMinion, Team.Blue, SmithLane.Upper, new Vec2(-3_000 - i, 26_000), east);
                world.SpawnMinion(UnitKind.MeleeMinion, Team.Red, SmithLane.Upper, new Vec2(3_000 + i, 26_000), -east);
            }
            TeamView blue = TeamView.Of(world, Map, Team.Blue), red = TeamView.Of(world, Map, Team.Red);
            Assert.Equal(blue.Friends.Select(f => f.Place), red.Friends.Select(f => f.Place));
            Assert.Equal(blue.Minions.Where(m => m.IsOwn).Select(m => m.Place), red.Minions.Where(m => m.IsOwn).Select(m => m.Place));
            Assert.Equal(blue.Structures.Select(s => (s.IsOwn, s.Kind, s.Lane, s.Place)), red.Structures.Select(s => (s.IsOwn, s.Kind, s.Lane, s.Place)));
            Assert.Equal(blue.Camps.Select(c => (c.IsOwnHalf, c.Home)), red.Camps.Select(c => (c.IsOwnHalf, c.Home)));
            Assert.Equal(new Vec2(-68_000, 0), red.Ground.Fountain);
            Assert.Equal(blue.Ground.Road(SmithLane.Lower), red.Ground.Road(SmithLane.Lower));
        }

        [Fact]
        public void Orders_no_faster_than_a_person()
        {
            foreach (var skill in new[] { BotSkill.Beginner, BotSkill.Regular, BotSkill.Strong, BotSkill.Exact })
            {
                var (simulation, bots) = Six(skill);
                var last = Enumerable.Repeat(-1_000, 6).ToArray();
                int orders = 0;
                while (simulation.World.Tick < 2_700)
                {
                    var next = bots.Think(simulation.World);
                    foreach (var order in next)
                    {
                        Assert.Equal(simulation.World.Tick, order.AcceptedTick);
                        Assert.True(order.AcceptedTick - last[order.Command.Seat] >= skill.CommandGapTicks);
                        last[order.Command.Seat] = order.AcceptedTick;
                        orders++;
                    }
                    simulation.Step(next);
                }
                Assert.InRange(orders, 150, 6 * 90 * 6);
            }
            // The quickest: a quarter of a second to notice, six orders a second.
            Assert.True(BotSkill.Exact.ReactionTicks >= 8 && BotSkill.Exact.CommandGapTicks >= 5);
        }

        [Fact]
        public void Reacts_only_after_its_time()
        {
            // A dragon from 9 m away. The bot in seat 0 stands in its way, sees it coming and answers with W, a step or E, or not at all.
            foreach (var skill in new[] { BotSkill.Regular, BotSkill.Strong, BotSkill.Exact })
            {
                int answers = 0, blocks = 0;
                for (ulong seed = 0; seed < 30; seed++)
                {
                    var (simulation, _) = Six(skill, practice: true);
                    var world = simulation.World;
                    world.Heroes[0].Position = new Vec2(-4_500, 26_000);
                    world.Heroes[3].Position = new Vec2(4_500, 26_000);
                    var bots = new MatchBots(Map, new[] { new BotPlayer(0, BotRole.UpperLane, skill, seed, "a", new[] { new Statue() }) });
                    int cast = 12 + (int)(seed % 6);
                    // Without the guard he has to move, and that he would do at once.
                    if (seed >= 20) world.Heroes[0].Abilities[(int)AbilitySlot.W] = new AbilityState(0, 900, 900);
                    for (int tick = 0; tick < cast + 60; tick++)
                    {
                        var orders = bots.Think(world).ToList();
                        if (orders.Count > 0)
                        {
                            answers++;
                            Assert.True(tick >= cast + skill.ReactionTicks, $"{skill} answered {tick - cast} ticks after the cast.");
                        }
                        if (tick == cast) orders.Add(new StampedCommand(tick, new Command(3, 1, 0, Verb.CastR, 0, -1, 0)));
                        blocks += simulation.Step(orders).Events.Count(e => e.Kind == SimEventKind.Blocked && e.TargetId == 1);
                    }
                }
                Assert.InRange(answers, skill == BotSkill.Exact ? 15 : 1, 30);
                Assert.True(blocks >= (skill == BotSkill.Exact ? 8 : skill == BotSkill.Strong ? 1 : 0), $"{skill} blocked {blocks} of 20");
            }
        }

        [Fact]
        public void Needs_time_to_notice_someone()
        {
            // A foe he could kill comes out of nowhere, 4 m from him. He goes for him, but not before he can have seen him.
            foreach (var skill in new[] { BotSkill.Beginner, BotSkill.Regular, BotSkill.Strong, BotSkill.Exact })
            {
                for (int appears = 60; appears < 78; appears += 5)
                {
                    var (simulation, _) = Six(skill);
                    var world = simulation.World;
                    world.Heroes[0].Position = new Vec2(-2_000, 26_000);
                    var fight = BotPlayer.UsualModes().Where(m => m.GetType().Name == "FightMode").ToArray();
                    var bots = new MatchBots(Map, new[] { new BotPlayer(0, BotRole.UpperLane, skill, 1, "a", fight) });
                    int? first = null;
                    while (first == null)
                    {
                        Assert.True(world.Tick < appears + 240, $"{skill} never does anything.");
                        if (world.Tick == appears)
                        {
                            world.Heroes[3].Position = new Vec2(2_000, 26_000);
                            world.Heroes[3].Hp = 100;
                        }
                        var orders = bots.Think(world);
                        if (orders.Count > 0) first = world.Tick;
                        simulation.Step(orders);
                    }
                    Assert.InRange(first.Value, appears + skill.ReactionTicks + skill.HesitateTicks, appears + skill.ReactionTicks + skill.HesitateTicks + (skill == BotSkill.Exact ? 2 : 4) * skill.ThinkTicks);
                }
            }
        }

        [Fact]
        public void Knows_when_it_can_do_nothing()
        {
            // Dead: the guard it was about to press is forgotten.
            for (ulong seed = 0; seed < 20; seed++)
            {
                var (simulation, _) = Six(BotSkill.Exact, practice: true);
                var world = simulation.World;
                world.Heroes[0].Position = new Vec2(-4_500, 26_000);
                world.Heroes[3].Position = new Vec2(4_500, 26_000);
                world.Heroes[0].Trade(bag => bag.Buy(ItemId.IronSpike, 0, isOpen: true)); // or he would buy while he is dead
                var bots = new MatchBots(Map, new[] { new BotPlayer(0, BotRole.UpperLane, BotSkill.Exact, seed, "a", new[] { new Statue() }) });
                for (int tick = 0; tick < 80; tick++)
                {
                    if (tick == 12 + 20) world.Heroes[0].Hp = 0;
                    var orders = bots.Think(world).ToList();
                    if (tick >= 32) Assert.Empty(orders);
                    if (tick == 12) orders.Add(new StampedCommand(tick, new Command(3, 1, 0, Verb.CastR, 0, -1, 0)));
                    simulation.Step(orders);
                }
            }

            // Stunned or rooted: it knows, so it does not press what would be refused.
            var still = Six(BotSkill.Exact).Item1.World;
            Assert.Equal((false, false), Hands());
            still.Heroes[0].Statuses = new[] { new Status(StatusKind.Stun, 4, 0, 30) };
            Assert.Equal((true, false), Hands());
            still.Heroes[0].Statuses = new[] { new Status(StatusKind.Root, 4, 0, 30) };
            Assert.Equal((false, true), Hands());

            (bool, bool) Hands()
            {
                var own = TeamView.Of(still, Map, Team.Blue).Own[0];
                return (own.IsBusy, own.IsRooted);
            }
        }

        [Fact]
        public void Plays_any_kit_by_its_numbers()
        {
            // Kite, who is nothing but numbers to them: 7 m, shots, a dash and a guard. She stays away from fighters and kills minions from afar.
            HeroDef kite = KiteKit.Hero;
            var world = new WorldState(5, new[] { kite, kite, kite, JinwooKit.Hero, JinwooKit.Hero, JinwooKit.Hero });
            var simulation = new Simulation(world, Map);
            var bots = new MatchBots(Map, Enumerable.Range(0, 6).Select(s => new BotPlayer(s, MatchBots.RoleOf(s), BotSkill.Exact, 5, $"p{s}")).ToArray());
            int farHits = 0, hits = 0, shots = 0, camps = 0;
            // To 4:30, because from 2:20 to 3:15 they are busy with the Smith.
            while (world.Tick < 8_100)
            {
                var tick = simulation.Step(bots.Think(world));
                shots += tick.Events.Count(e => e.Kind == SimEventKind.CastStarted && e.SourceId <= 3 && e.Amount == (int)AbilitySlot.Q);
                camps += tick.Deaths.Count(d => d.Kind == UnitKind.Camp && d.KillerId == 2);
                foreach (var started in tick.Events.Where(e => e.Kind == SimEventKind.AttackStarted && e.SourceId <= 3 && EntityIds.IsMinion(e.TargetId)))
                {
                    if (!world.TryFind(started.TargetId, out var target)) continue;
                    hits++;
                    if ((target.Place - world.Heroes[started.SourceId - 1].Position).Length > 4_000) farHits++;
                }
            }
            // Far from the real numbers on purpose: this is about being able to, not about how well.
            string said = $"{farHits} of {hits} attacks from afar, {shots} shots, {camps} camps";
            _output.WriteLine(said);
            Assert.True(hits > 38 && farHits * 2 > hits && shots >= 1 && camps >= 1, said);
        }

        [Fact]
        public void Braum_charges_blocks_and_strikes_back()
        {
            // Six of them for five minutes. He charges at people, and he may act out of his block at any time (ruling R116).
            var world = new WorldState(9, Enumerable.Repeat(BraumKit.Hero, 6).ToArray());
            var simulation = new Simulation(world, Map);
            var bots = new MatchBots(Map, Enumerable.Range(0, 6).Select(s => new BotPlayer(s, MatchBots.RoleOf(s), BotSkill.Exact, 9, $"p{s}")).ToArray());
            int stuns = 0, sweeps = 0;
            while (world.Tick < 9_000)
            {
                var tick = simulation.Step(bots.Think(world));
                stuns += tick.Events.Count(e => e.Kind == SimEventKind.StatusApplied && e.Amount == (int)StatusKind.Stun);
                sweeps += tick.Events.Count(e => e.Kind == SimEventKind.CastStarted && e.Amount == (int)AbilitySlot.Q);
            }
            Assert.True(stuns >= 3 && sweeps >= 30, $"{stuns} stuns, {sweeps} sweeps");

            Assert.True(TeamView.Of(In(AbilitySlot.Q), Map, Team.Blue).Own[0].IsBusy);
            Assert.False(TeamView.Of(In(AbilitySlot.W), Map, Team.Blue).Own[0].IsBusy);

            WorldState In(AbilitySlot slot)
            {
                var one = new WorldState(9, Enumerable.Repeat(BraumKit.Hero, 6).ToArray());
                one.Place(TestField.Crossroads);
                one.Heroes[0].Cast = new ActiveCast(1, slot, 0, Direction.From(new Vec2(1, 0)));
                return one;
            }
        }

        private sealed class Statue : IBotMode
        {
            public int Desire(BotScene scene) => 1;
            public BotWish Act(BotScene scene) => default;
        }

        private static (Simulation, MatchBots) Six(BotSkill skill, bool practice = false)
        {
            var world = new WorldState(66, Enumerable.Repeat(practice ? JinwooKit.Practice : JinwooKit.Hero, 6).ToArray());
            var simulation = new Simulation(world, Map);
            return (simulation, new MatchBots(Map, Enumerable.Range(0, 6).Select(s => new BotPlayer(s, MatchBots.RoleOf(s), skill, 66, $"p{s}")).ToArray()));
        }

        private static bool Sees(WorldState world, Team team, in UnitInfo unit) => TeamSight.Sees(world, Map.Sight, team, unit);

        private static Vec2 Turned(Team team, Vec2 place) => team == Team.Blue ? place : new Vec2(-place.X, place.Y);

        /// <summary>Every public thing in the view, so a new one is in this test by itself.</summary>
        private static string Written(WorldState world, Team team) =>
            JsonSerializer.Serialize(TeamView.Of(world, Map, team), new JsonSerializerOptions { IncludeFields = true });

        /// <summary>The same match, but everything this team cannot know is different.</summary>
        private static WorldState Changed(WorldState world, Team team, ref int heroes, ref int minions)
        {
            var other = world.Clone();
            foreach (var hero in other.Heroes)
            {
                if (hero.Team == team) continue;
                // No player sees the cooldowns and orders of a foe, not even of one in front of him.
                for (int slot = 0; slot < 4; slot++) hero.Abilities[slot] = new AbilityState(0, world.Tick + 77, world.Tick + 77);
                hero.Order = OrderKind.Hold;
                hero.OrderTargetId = 21;
                hero.AttackReadyTick = world.Tick + 99;
                if (!hero.IsAlive || Sees(world, team, world.UnitAt(hero.Seat))) continue;
                heroes++;
                hero.RaiseTo(6);
                hero.Hp = 1;
                hero.Position += new Vec2(0, 1);
                if (Sees(other, team, other.UnitAt(hero.Seat))) hero.Position -= new Vec2(0, 1);
                hero.Cast = new ActiveCast(999, AbilitySlot.R, world.Tick, Direction.From(new Vec2(0, 1)));
            }
            int first = world.UnitCount - world.Minions.Length;
            for (int i = 0; i < world.Minions.Length; i++)
            {
                if (world.Minions[i].Team == team || Sees(world, team, world.UnitAt(first + i))) continue;
                minions++;
                Vec2 place = other.Minions[i].Place;
                other.Minions[i].Place = place + new Vec2(1, 0);
                if (Sees(other, team, other.UnitAt(first + i))) other.Minions[i].Place = place;
                other.Minions[i].State = MinionState.Spawn(UnitKind.SiegeRam, world.Tick);
            }
            return other;
        }
    }
}
