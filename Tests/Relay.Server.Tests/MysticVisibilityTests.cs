using Relay.Content;
using Relay.Protocol;
using Relay.Server;
using Relay.Sim;
using TeamView = Relay.Server.TeamView; // the bots have one too

namespace Relay.Server.Tests
{
    /// <summary>Who is told of a beacon and a field, and of a heal.</summary>
    public class MysticVisibilityTests
    {
        private static readonly Vec2 Mira = new(-9_000, 26_000), Near = new(3_000, 26_000), Far = new(20_000, 26_000);

        [Fact]
        public void Only_who_sees_the_place_is_told()
        {
            foreach (bool isNear in new[] { false, true })
            {
                var world = new WorldState(1, Enumerable.Repeat(MiraKit.Practice, 6).ToArray());
                (world.Heroes[0].Position, world.Heroes[3].Position) = (Mira, isNear ? Near : Far);
                var sight = MatchMaps.Crossroads.Map.Sight;
                var simulation = new Simulation(world, MatchMaps.Crossroads.Map);
                var views = new[] { Team.Blue, Team.Red }.Select(t => new TeamView(t, sight, new UnitAttacks())).ToArray();
                for (int i = 0; i < 30; i++)
                {
                    var alive = world.Heroes.Select(h => h.IsAlive).ToArray();
                    simulation.Step(i == 0 || i == 12 ? new[] { new StampedCommand(i, new Command(0, i + 1, 0, i == 0 ? Verb.CastE : Verb.CastR, EntityIds.None, 7_000, 0)) } : Array.Empty<StampedCommand>());
                    foreach (var view in views) view.Look(world, alive);
                }
                var (hers, friend, foe) = (views[0].Show(world, 0, 0, false).Mystic, views[0].Show(world, 1, 0, false).Mystic, views[1].Show(world, 3, 0, false).Mystic);
                Assert.Equal((true, new Vec2(-4_000, 26_000)), (Assert.Single(hers.Beacons).IsMine, hers.Beacons[0].Place));
                Assert.False(Assert.Single(friend.Beacons).IsMine);
                Assert.Single(friend.Resonances);
                Assert.Equal(isNear ? (1, 1) : (0, 0), (foe.Beacons.Count, foe.Resonances.Count));
                if (isNear) Assert.False(foe.Beacons[0].IsMine);
            }
        }

        [Fact]
        public void A_field_is_seen_by_its_edge()
        {
            // Its middle is 2 m too far away for him, and its edge is not.
            var world = new WorldState(1, Enumerable.Repeat(MiraKit.Practice, 6).ToArray());
            world.Heroes[3].Position = Near;
            Vec2 middle = Near - new Vec2(Vision.HeroRadiusMm + 2_000, 0);
            world.SetResonances(new[] { new Resonance(Team.Blue, 1, 1, middle, 0, 30, 3, 3_000, 10_000, (75, HitKind.Magic), 45) });
            world.SetBeacons(new[] { new Beacon(Team.Blue, 1, 2, middle, 0, 100) });
            var view = new TeamView(Team.Red, MatchMaps.Crossroads.Map.Sight, new UnitAttacks());
            view.Look(world, Enumerable.Repeat(true, 6).ToArray());
            var seen = view.Show(world, 3, 0, false).Mystic;
            Assert.Equal((0, 1), (seen.Beacons.Count, seen.Resonances.Count));
        }

        /// <summary>In brush a beacon hides as a hero does, until one of the others stands in it too. A field in the same place hurts, so he is told of it (ruling R138).</summary>
        [Fact]
        public void In_brush_a_beacon_hides_and_a_field_does_not()
        {
            Vec2 inBrush = new(-21_000, 13_750), open = new(-15_000, 13_000);
            foreach (var (watcher, seesBeacon) in new[] { (open, false), (inBrush, true) })
            {
                var world = new WorldState(1, Enumerable.Repeat(MiraKit.Practice, 6).ToArray());
                world.Heroes[3].Position = watcher;
                world.SetBeacons(new[] { new Beacon(Team.Blue, 1, 2, inBrush, 0, 100) });
                // So small that its edge is in the brush too.
                world.SetResonances(new[] { new Resonance(Team.Blue, 1, 1, inBrush, 0, 30, 3, 100, 10_000, (75, HitKind.Magic), 45) });
                var view = new TeamView(Team.Red, MatchMaps.Crossroads.Map.Sight, new UnitAttacks());
                view.Look(world, Enumerable.Repeat(true, 6).ToArray());
                var seen = view.Show(world, 3, 0, false).Mystic;
                Assert.Equal((seesBeacon ? 1 : 0, 1), (seen.Beacons.Count, seen.Resonances.Count));
            }
        }

        /// <summary>A heal of someone in sight by someone who is not: how much, and not by whom.</summary>
        [Fact]
        public void A_heal_does_not_betray_the_healer()
        {
            var world = new WorldState(1, Enumerable.Repeat(MiraKit.Practice, 6).ToArray());
            (world.Heroes[0].Position, world.Heroes[1].Position, world.Heroes[3].Position) = (Far, Mira, new Vec2(-3_000, 26_000));
            var view = new TeamView(Team.Red, MatchMaps.Crossroads.Map.Sight, new UnitAttacks());
            view.Look(world, Enumerable.Repeat(true, 6).ToArray());
            var tick = new TickData();
            tick.AddEvent(world, SimEventKind.HealthGained, 5, 1, 2, 45);
            var told = view.Tell(tick.Events[0])!;
            Assert.Equal((EntityIds.None, 2, 45), (told.SourceId, told.TargetId, told.Amount));
            world.Heroes[1].Position = new Vec2(-40_000, 26_000);
            view.Look(world, Enumerable.Repeat(true, 6).ToArray());
            Assert.Null(view.Tell(tick.Events[0]));
        }
    }
}
