using Relay.Sim;
using Relay.Sim.Tests.Movement;
using Relay.Sim.Tests.World;

namespace Relay.Sim.Tests.Loop
{
    /// <summary>
    /// Ruling R39. The brush reaches from 17.5 to 20.5 m to the north. A wall stands on its east side, for sight only.
    /// </summary>
    public class BrushRevealTests
    {
        private static readonly SightMap Sight = new SightMap(
            new[] { new MapRect(At(-11_500, 17_000), At(-11_000, 21_000)) },
            new[] { new MapRect(At(-18_000, 17_500), At(-12_000, 20_500)) });

        private static Vec2 At(int x, int y) => new Vec2(x, y);

        private static MapMatch Match(WorldState? world = null) =>
            new MapMatch(new MatchMap(Sight, new[] { RealMap.Grid }), RealMap.Grid, world);

        [Fact]
        public void Each_hit_reveals()
        {
            // From the open he walks south into the brush. The hits on 5, 14 and 23 come outside, those on 32 and 48 inside.
            var match = Match().Place(0, -15_000, 25_000).Order(0, Verb.CastQ, 0, 1_000).Move(0, At(-15_000, 19_000));
            for (int tick = 0; tick < 100; tick++)
            {
                match.Step();
                Assert.Equal((tick, tick < 32 ? 0 : tick + 45), (tick, match[0].BrushRevealEndTick)); // and as long as he stays
                if (tick < 33) continue;

                // Someone 4.5 m away in the open sees him all the time. Behind the wall nobody does.
                bool isRevealed = Vision.IsRevealed(match[0].BrushRevealEndTick, tick);
                Assert.True(isRevealed);
                Assert.Equal(isRevealed, Sight.CanSee(new Viewer(At(-15_000, 14_500), Vision.HeroRadiusMm), match[0].Position, isRevealed));
                Assert.False(Sight.CanSee(new Viewer(At(-10_000, 19_000), Vision.HeroRadiusMm), match[0].Position, isRevealed));
            }

            // Out of it for 45 ticks, and he is hidden again when he comes back.
            match.Move(0, At(-15_000, 24_000));
            int left = 0;
            for (int tick = 100; tick < 200; tick++)
            {
                match.Step();
                bool isInside = match[0].Position.Y <= 20_500;
                if (isInside && left == 0) Assert.Equal(tick + 45, match[0].BrushRevealEndTick);
                else if (left == 0) left = tick;
                if (left > 0) Assert.Equal(left - 1 + 45, match[0].BrushRevealEndTick);
                if (left > 0 && tick == left + 50) match.Move(0, At(-15_000, 19_000));
            }
            Assert.True(match[0].Position.Y < 20_500 && !Vision.IsRevealed(match[0].BrushRevealEndTick, 199));

            // The other way round: the start and the hits inside count, those outside do not. He is outside on 8.
            var leaves = Match().Place(0, -15_000, 19_000).Order(0, Verb.CastQ, 1_000).Move(0, At(-15_000, 25_000));
            for (int tick = 0; tick < 57; tick++)
            {
                leaves.Step();
                Assert.Equal((tick, Math.Min(tick, 7) + 45), (tick, leaves[0].BrushRevealEndTick));
            }
        }

        [Fact]
        public void A_leaving_shot_reveals()
        {
            // The kick slides 2 m, from the open into the brush, and the dragon leaves there on 27.
            var match = Match().Place(0, -15_000, 21_000).Order(0, Verb.CastR, 0, -1_000);
            for (int tick = 0; tick < 45; tick++)
            {
                match.Step();
                Assert.Equal((tick, tick < 27 ? 0 : tick + 45), (tick, match[0].BrushRevealEndTick));
            }

            // An arrow, from an archer who is pushed into the brush while he draws. The other archer shoots from the open.
            var archer = new HeroDef(1_000, 5_000, 500, new BasicAttackDef(76, 7_000, 30, 6, 22_000));
            var hunt = Match(new WorldState(1, Enumerable.Repeat(archer, 6).ToArray()))
                .Place(0, -15_000, 21_000).Place(3, -15_000, 25_000).Order(0, Verb.AttackTarget, target: 4).Order(3, Verb.AttackTarget, target: 1);
            hunt.Steps(3).Place(0, -15_000, 20_000).Steps(3);
            Assert.Equal((0, 0), (hunt[0].BrushRevealEndTick, hunt[3].BrushRevealEndTick));
            hunt.Step();
            Assert.Equal((6 + 45, 0), (hunt[0].BrushRevealEndTick, hunt[3].BrushRevealEndTick));
            Assert.Equal((11 + 45, 0), (hunt.Steps(5)[0].BrushRevealEndTick, hunt[3].BrushRevealEndTick)); // he stays in it
        }

        [Fact]
        public void It_counts_before_the_shots_of_that_tick_fly()
        {
            // So a shot that follows him does not lose him on the tick on which he shows himself.
            var spy = new Spy();
            var world = TestWorlds.New();
            world.Heroes[0].Position = At(-15_000, 21_000);
            var simulation = new Simulation(world, new CommandIntake(), new MovementStage(), new CombatStage(), new CastingStage(), spy,
                new MatchMap(Sight, new[] { RealMap.Grid }));
            simulation.Step(new[] { new StampedCommand(0, new Command(0, 1, 0, Verb.CastR, 0, 0, -1_000)) });
            while (world.Tick < 30) simulation.Step(Array.Empty<StampedCommand>());
            Assert.Equal(Enumerable.Repeat(0, 27).Concat(new[] { 72, 73, 74 }), spy.Seen);
        }

        private sealed class Spy : IProjectileStage
        {
            public List<int> Seen { get; } = new List<int>();
            public void FlyShots(WorldState world, TickData tick) => Seen.Add(world.Heroes[0].BrushRevealEndTick);
        }
    }
}
