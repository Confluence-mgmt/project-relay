using Relay.Sim;
using Relay.Sim.Tests.World;

namespace Relay.Sim.Tests.Loop
{
    public class LoopOrderTests
    {
        private sealed class Recorder : ICommandIntake, IMovementStage, ICombatStage, ICastingStage, IProjectileStage,
            IRecallStage, ILaneStage, ICampStage, ISmithStage, IEconomyStage, IEndingStage
        {
            public List<string> Calls { get; } = new List<string>();
            public HashSet<TickData> Ticks { get; } = new HashSet<TickData>();
            public Action<string, WorldState, TickData> On { get; set; } = (_, _, _) => { };

            public StageSet Stages => new StageSet
            {
                Intake = this, Movement = this, Combat = this, Casting = this, Projectiles = this, Recall = this, Lanes = this, Camps = this, Smith = this, Economy = this, Ending = this,
            };

            private void Note(string call, WorldState world, TickData tick)
            {
                Calls.Add(call);
                Ticks.Add(tick);
                On(call, world, tick);
            }

            void ICommandIntake.Accept(WorldState w, IReadOnlyList<StampedCommand> arrived, TickData t) => Note("Accept", w, t);
            void IEconomyStage.ReturnHeroes(WorldState w, TickData t) => Note("ReturnHeroes", w, t);
            void IRecallStage.Arrive(WorldState w, TickData t) => Note("Recall.Arrive", w, t);
            void IRecallStage.Start(WorldState w, TickData t) => Note("Recall.Start", w, t);
            void IRecallStage.AfterHits(WorldState w, TickData t) => Note("Recall.AfterHits", w, t);
            void ILaneStage.SpawnWaves(WorldState w, TickData t) => Note("SpawnWaves", w, t);
            void IMovementStage.ApplyOrders(WorldState w, TickData t) => Note("ApplyOrders", w, t);
            void ICastingStage.StartCasts(WorldState w, TickData t) => Note("StartCasts", w, t);
            void ICombatStage.UpdateAttacks(WorldState w, TickData t) => Note("UpdateAttacks", w, t);
            void ICastingStage.MoveDashes(WorldState w, TickData t) => Note("MoveDashes", w, t);
            void IMovementStage.Move(WorldState w, TickData t) => Note("Move", w, t);
            void ILaneStage.Act(WorldState w, TickData t) => Note("Lanes.Act", w, t);
            void ICampStage.Act(WorldState w, TickData t) => Note("Camps.Act", w, t);
            void ICombatStage.ReleaseAttacks(WorldState w, TickData t) => Note("ReleaseAttacks", w, t);
            void ICastingStage.ReleaseCasts(WorldState w, TickData t) => Note("ReleaseCasts", w, t);
            void IProjectileStage.FlyShots(WorldState w, TickData t) => Note("FlyShots", w, t);
            void IEconomyStage.Trade(WorldState w, TickData t) => Note("Trade", w, t);
            void IEconomyStage.RunFountains(WorldState w, TickData t) => Note("RunFountains", w, t);
            void ICombatStage.ResolveHits(WorldState w, TickData t) => Note("ResolveHits", w, t);
            void ILaneStage.AfterHits(WorldState w, TickData t) => Note("Lanes.AfterHits", w, t);
            void ICampStage.AfterHits(WorldState w, TickData t) => Note("Camps.AfterHits", w, t);
            void ISmithStage.Halt(WorldState w, TickData t) => Note("Smith.Halt", w, t);
            void ISmithStage.Strike(WorldState w, TickData t) => Note("Smith.Strike", w, t);
            void ISmithStage.Claim(WorldState w, TickData t) => Note("Smith.Claim", w, t);
            void IEconomyStage.Settle(WorldState w, TickData t) => Note("Settle", w, t);
            void IEndingStage.Judge(WorldState w, TickData t) => Note("Judge", w, t);
        }

        private static readonly string[] WithHeroesOnly =
        {
            "Accept", "ApplyOrders", "StartCasts", "UpdateAttacks", "MoveDashes", "Move", "ReleaseAttacks", "ReleaseCasts", "FlyShots", "ResolveHits",
        };

        private static TickData Step(Simulation simulation) => simulation.Step(Array.Empty<StampedCommand>());

        [Fact]
        public void Stages_run_in_order()
        {
            var stages = new Recorder();
            var simulation = new Simulation(TestWorlds.New(), stages.Stages, field: TestField.Crossroads);
            var tick = Step(simulation);
            Assert.Equal(new[]
            {
                "Accept", "ReturnHeroes", "Trade", "Recall.Arrive", "SpawnWaves",
                "ApplyOrders", "StartCasts", "Recall.Start", "Smith.Halt", "UpdateAttacks", "MoveDashes", "Move", "Lanes.Act", "Camps.Act", "Smith.Strike", "ReleaseAttacks", "ReleaseCasts",
                "FlyShots", "RunFountains", "ResolveHits",
                "Recall.AfterHits", "Lanes.AfterHits", "Camps.AfterHits", "Smith.Claim", "Settle", "Judge",
            }, stages.Calls);
            Assert.Same(tick, Assert.Single(stages.Ticks));
            Assert.Same(TestField.Crossroads, tick.Field);

            // Without a field there are no units, and none of the new stages is ever asked.
            stages = new Recorder();
            simulation = new Simulation(TestWorlds.New(), stages.Stages);
            Assert.Null(Step(simulation).Field);
            Assert.Equal(WithHeroesOnly, stages.Calls);
            Assert.Equal(WorldState.SeatCount, simulation.World.UnitCount);
        }

        [Fact]
        public void The_close_removes_the_dead_and_opens_the_gates()
        {
            var stages = new Recorder();
            var world = TestWorlds.New();
            var simulation = new Simulation(world, stages.Stages, field: TestField.Crossroads);
            int first = Spawn(), second = Spawn(), third = Spawn();
            List<Vec2> places = new(), camps = new();
            stages.On = (call, w, _) =>
            {
                if (call == "Accept")
                {
                    places.Add(w.Minions[0].StartPlace);
                    camps.Add(w.Camps[5].StartPlace - TestField.Crossroads.Camps[5].Home);
                }
                if (call == "Move")
                {
                    w.Minions[0].Place += new Vec2(133, 0);
                    w.Camps[5].Place += new Vec2(0, 100);
                }
                if (call == "ResolveHits" && w.Tick == 1)
                {
                    var units = new[] { new LaneUnit(11, UnitKind.Core, Team.Blue, default) };
                    w.Minions[1].State = w.Minions[1].State.Act(0, new LaneUnit(second, UnitKind.MeleeMinion, Team.Blue, default), false, units).Next.Hit(0, 360).Next;
                    w.Structures[4].State = w.Structures[4].State.Act(0, new LaneUnit(15, UnitKind.Gate, Team.Red, default), units).Next.Hit(0, 20_000, 10_000).Next;
                }
                // Until the end of the tick everyone can still read them.
                if (call == "Judge" && w.Tick == 1)
                {
                    Assert.Equal((3, 0), (w.Minions.Length, w.FallenGates));
                    Assert.True(w.TryFind(second, out var dead) && !dead.IsAlive);
                }
            };
            Step(simulation);
            Step(simulation);
            Assert.Equal(new[] { first, third }, world.Minions.Select(m => m.Id));
            Assert.Equal((6, 4), (world.Structures.Length, world.FallenGates));
            Assert.False(world.TryFind(second, out _));
            Assert.Equal(new[] { new Vec2(0, 0), new Vec2(133, 0) }, places);
            Assert.Equal(new[] { new Vec2(0, 0), new Vec2(0, 100) }, camps);

            int Spawn() => world.SpawnMinion(UnitKind.MeleeMinion, Team.Blue, SmithLane.Upper, default, Direction.From(new Vec2(1, 0)));
        }

        [Fact]
        public void Each_gate_that_falls_opens_its_own_way()
        {
            foreach (int id in new[] { TestField.BlueUpperGate, TestField.BlueLowerGate, TestField.RedUpperGate, TestField.RedLowerGate, TestField.BlueCore, TestField.RedCore })
            {
                var world = TestWorlds.New();
                var stages = new Recorder();
                stages.On = (call, w, _) =>
                {
                    if (call != "ResolveHits") return;
                    ref Structure falls = ref w.Structures[id - EntityIds.FirstStructure];
                    // A core only falls once a gate has, so one is in the list, already down.
                    var units = new[]
                    {
                        new LaneUnit(901, UnitKind.Gate, falls.Team, default, isAlive: false), new LaneUnit(902, UnitKind.Gate, falls.Team, default),
                    };
                    falls.State = falls.State.Act(0, new LaneUnit(id, falls.Kind, falls.Team, falls.Place), units).Next.Hit(0, 40_000, 10_000).Next;
                };
                Step(new Simulation(world, stages.Stages, field: TestField.Crossroads));
                Assert.False(world.Structures[id - EntityIds.FirstStructure].IsAlive);
                int bit = id switch { TestField.BlueUpperGate => 1, TestField.BlueLowerGate => 2, TestField.RedUpperGate => 4, TestField.RedLowerGate => 8, _ => 0 };
                Assert.Equal(bit, world.FallenGates);
            }
        }

        [Fact]
        public void After_the_end_only_the_clock_goes_on()
        {
            foreach (var (status, isOver) in new[] { (MatchStatus.Overtime, false), (MatchStatus.BlueWins, true), (MatchStatus.RedWins, true), (MatchStatus.Draw, true) })
            {
                var stages = new Recorder { On = (call, w, _) => { if (call == "Judge") w.Status = status; } };
                var simulation = new Simulation(TestWorlds.New(), stages.Stages, field: TestField.Crossroads);
                Step(simulation);
                int calls = stages.Calls.Count;
                Step(simulation);
                Assert.Equal(isOver, simulation.World.IsOver);
                Assert.Equal(isOver ? calls : 2 * calls, stages.Calls.Count);
                Assert.Equal(2, simulation.World.Tick);
            }
        }

        [Fact]
        public void Who_teleports_is_not_swept_and_forgets_where_he_went()
        {
            // Only 1 m, which would look like a walk.
            var world = TestWorlds.New();
            var hero = world.Heroes[2];
            (hero.MoveGoal, hero.MoveRemainder, hero.Route) = (new Vec2(9, 9), new Vec2(1, 1), new Vec2[1]);
            var tick = new TickData(world, OpenTerrain.Instance);
            Vec2 there = hero.Position + new Vec2(1_000, 0);
            tick.Teleport(hero, there);
            Assert.Equal((there, there, (Vec2?)null, default(Vec2)), (hero.Position, tick.SweptFrom(hero), hero.MoveGoal, hero.MoveRemainder));
            Assert.Empty(hero.Route);
        }
    }
}
