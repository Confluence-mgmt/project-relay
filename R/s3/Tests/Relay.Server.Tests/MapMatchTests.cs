using Relay.Content;
using Relay.Protocol;
using Relay.Sim;

namespace Relay.Server.Tests
{
    /// <summary>What the server starts by default is a match on Crossroads.</summary>
    public class MapMatchTests
    {
        [Fact]
        public void Walls_are_real()
        {
            var rig = new HostRig();
            var player = rig.Seat(0);
            // From one side of the blue core to the other. It is 6 m wide and stands exactly in the way.
            var from = new Vec2(-66_500, 0);
            var to = new Vec2(-57_500, 0);
            var core = CrossroadsMap.Cores[0];
            var hero = rig.Host.World.Heroes[0];
            hero.Position = from;
            player.Order(1, Verb.Move, x: to.X, y: to.Y);

            long nearest = long.MaxValue, walked = 0;
            for (int i = 0; i < 150 && hero.Position != to; i++)
            {
                Vec2 before = hero.Position;
                rig.Run(35);
                walked += (hero.Position - before).Length;
                nearest = Math.Min(nearest, (hero.Position - core.Center).Length);
            }
            Assert.Equal(to, hero.Position);
            // Never inside, and not far around it either. Squares of 25 cm make the core a little uneven.
            Assert.InRange(nearest, core.RadiusMm + hero.Def.RadiusMm - 250, core.RadiusMm + hero.Def.RadiusMm + 250);
            Assert.InRange(walked, 9_500, 13_000);

            // The player is told so too.
            Assert.All(player.Snapshots, s => Assert.True((s.Find(1)!.Value.Position - core.Center).Length > core.RadiusMm));
        }

        [Fact]
        public void Built_once_and_shared()
        {
            var first = new HostRig();
            var second = new HostRig(new MatchSettings { MatchId = 7, Seed = 2, StartPlayers = 1 });
            // Finished before anyone joined, and the same object in both. It has no way to change.
            Assert.Equal((HostState.Waiting, 0), (first.Host.State, first.Host.World.Tick));
            var map = first.Host.Map;
            Assert.Equal("crossroads", map!.Name);
            Assert.Same(map, second.Host.Map);
            Assert.Same(map, MatchMaps.Find("crossroads"));

            // Two matches in turns on one map go like each of them alone.
            void Join(HostRig rig) => rig.Seat(0).Order(1, Verb.Move, x: 0, y: 26_000);
            Join(first);
            Join(second);
            for (int i = 0; i < 100; i++)
            {
                first.Run(35);
                second.Run(35);
            }
            var alone = new HostRig(new MatchSettings { MatchId = 7, StartPlayers = 1 });
            Join(alone);
            alone.Run(3500);
            Assert.Same(map, alone.Host.Map);
            Assert.NotEqual(CrossroadsMap.Spawns[0], alone.Host.World.Heroes[0].Position);
            Assert.All(new[] { first, second }, rig => Assert.Equal(alone.Host.World.Heroes[0].Position, rig.Host.World.Heroes[0].Position));
        }

        [Fact]
        public void The_replay_of_a_match_is_on_the_map()
        {
            var rig = new HostRig();
            rig.Seat(0).Order(1, Verb.Move, x: -50_000);
            rig.Run(4000);
            Assert.Equal(ReplayReadStatus.Ok, MatchReplay.TryRead(rig.Host.ToReplay().ToBytes(), out var replay, out _));
            Assert.Equal("crossroads", replay!.MapName);
            var verdict = ReplayVerifier.Verify(replay, RulesVersion.Current, MatchMaps.Find(replay.MapName));
            Assert.True(verdict.Outcome == ReplayOutcome.Match, verdict.Message);
            Assert.Null(MatchMaps.Find("another"));
        }
    }
}
