using System;
using System.Collections.Generic;
using System.Linq;
using Relay.Content;
using Relay.Sim;

namespace Relay.Tools
{
    /// <summary>
    /// A match to look at before real ones exist. Six simple computer players go to their lanes and camps, fight who they
    /// meet, run away once when they are hurt, and later gather in the pit. The same seed gives the same match.
    /// </summary>
    public static class SampleMatch
    {
        private const int Second = Simulation.TicksPerSecond, LongestTicks = 180 * Second;
        private const int LaneFightFrom = 24 * Second, PitFrom = 42 * Second, FleeTicks = 5 * Second;
        private const int SightMm = 9_000, NearMm = 300;

        private sealed class Player
        {
            public int Sequence, Stop, FleeUntil;
            public bool HasFled;
            public readonly List<Vec2> Route = new List<Vec2>();
        }

        public static MatchReplay Play(ulong seed)
        {
            var simulation = new Simulation(seed, Enumerable.Repeat(HeroDef.Jinwoo, WorldState.SeatCount).ToArray());
            var recorder = new ReplayRecorder(simulation, RulesVersion.Current);
            var random = new RandomStream(seed, "sample-players");
            // This match is on open ground, where heroes walk through forest, so the players keep to the paths by themselves.
            var finder = new PathFinder(CrossroadsMap.Grid(HeroDef.Jinwoo.RadiusMm, FallenGates.None));
            var players = Enumerable.Range(0, WorldState.SeatCount).Select(_ => new Player()).ToArray();
            var world = simulation.World;

            while (world.Tick < LongestTicks && world.Heroes.Take(3).Any(h => h.IsAlive) && world.Heroes.Skip(3).Any(h => h.IsAlive))
            {
                var arrived = new List<StampedCommand>();
                foreach (var hero in world.Heroes.Where(h => h.IsAlive))
                {
                    if (Decide(world, hero, players[hero.Seat], random, finder) is Command command)
                        arrived.Add(new StampedCommand(world.Tick, command));
                }
                recorder.Step(arrived);
            }
            for (int i = 0; i < 3 * Second; i++) recorder.Step(Array.Empty<StampedCommand>());
            return recorder.ToReplay();
        }

        private static Command? Decide(WorldState world, HeroState hero, Player player, RandomStream random, PathFinder finder)
        {
            Command Order(Verb verb, int target, Vec2 aim) => new Command(hero.Seat, ++player.Sequence, world.Tick, verb, target, aim.X, aim.Y);
            bool thinks = (world.Tick + hero.Seat * 3) % 15 == 0;

            if (!player.HasFled && hero.Hp * 5 < hero.Def.MaxHp * 2)
            {
                player.HasFled = true;
                player.FleeUntil = world.Tick + FleeTicks;
                Head(CrossroadsMap.Spawns[hero.Seat]);
            }
            else if (world.Tick >= player.FleeUntil && (world.Tick >= LaneFightFrom || hero.Hp < hero.Def.MaxHp))
            {
                var enemy = world.Heroes.Where(h => h.IsAlive && h.Team != hero.Team && (h.Position - hero.Position).Length < SightMm)
                    .OrderBy(h => (h.Position - hero.Position).LengthSquared).FirstOrDefault();
                if (enemy != null)
                {
                    player.Route.Clear();
                    if (!thinks) return null;
                    // A step to the side now and then, so a fight is not two statues.
                    if (hero.Windup == null && random.Next(4) == 0) return Order(Verb.Move, EntityIds.None, hero.Position + Around(random, 2_500));
                    bool isAtIt = hero.Order == OrderKind.Attack && hero.OrderTargetId == enemy.EntityId;
                    return isAtIt ? (Command?)null : Order(Verb.AttackTarget, enemy.EntityId, default);
                }
            }

            if (player.Route.Count == 0)
            {
                if (!thinks || world.Tick < player.FleeUntil) return null;
                Head(NextStop(world.Tick, hero, player, random));
            }
            if ((player.Route[0] - hero.Position).Length < NearMm) player.Route.RemoveAt(0);
            else if (hero.MoveGoal == player.Route[0]) return null;
            return player.Route.Count == 0 ? (Command?)null : Order(Verb.Move, EntityIds.None, player.Route[0]);

            void Head(Vec2 goal)
            {
                finder.Find(MapSides.Of(hero.Team), hero.Position, goal, player.Route);
                if (player.Route.Count == 0) player.Route.Add(hero.Position);
            }
        }

        private static Vec2 NextStop(int tick, HeroState hero, Player player, RandomStream random)
        {
            if (tick >= PitFrom) return Around(random, 3_000);
            int side = hero.Team == Team.Blue ? -1 : 1, lane = hero.Seat % 3;
            if (lane == 1) return CrossroadsMap.Camps[(side < 0 ? 0 : 3) + player.Stop++ % 3].Home + Around(random, 1_500);
            return new Vec2(side * 5_000, lane == 0 ? 26_000 : -26_000) + Around(random, 2_000);
        }

        private static Vec2 Around(RandomStream random, int mm) => new Vec2(random.Next(2 * mm + 1) - mm, random.Next(2 * mm + 1) - mm);
    }
}
