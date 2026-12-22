using Relay.Content;
using Relay.Protocol;
using Relay.Sim;

namespace Relay.Server.Tests
{
    /// <summary>
    /// A match on the full map in which the units do only what the test says. Everyone keeps up with the clock, and camps come, die and are
    /// remembered by the real rules. So a test can compare two matches that differ in one thing.
    /// </summary>
    internal sealed class ScriptedUnits : ILaneStage, ICampStage, IEconomyStage, IEndingStage
    {
        private static readonly Direction West = Direction.From(new Vec2(-1, 0));
        private readonly List<LaneUnit> _workUnits = new();
        private readonly List<CampHero> _workHeroes = new();

        /// <summary>Runs on every tick, after the units have acted and before anyone is hit.</summary>
        public Action<WorldState, TickData>? EachTick { get; set; }

        /// <summary>Runs on every tick, before anyone acts.</summary>
        public Action? AtTheStart { get; set; }

        /// <summary>Runs at the end of every tick.</summary>
        public Action<WorldState, TickData>? AtTheEnd { get; set; }

        public static HostRig Rig(ScriptedUnits units, int players = 6, HeroDef? hero = null, bool hasWalls = true)
        {
            var world = new WorldState(1, Enumerable.Repeat(hero ?? JinwooKit.Practice, WorldState.SeatCount).ToArray());
            var stages = new StageSet { Lanes = units, Camps = units, Economy = units, Ending = units };
            var map = MatchMaps.FullCrossroads;
            var simulation = new Simulation(world, stages, hasWalls ? map.Map : null, map.Map.Field);
            return new HostRig(new MatchSettings { MatchId = 7, StartPlayers = players, Map = hasWalls ? map : null }, simulation);
        }

        public static int Spawn(WorldState world, Team team, int x, int y, UnitKind kind = UnitKind.MeleeMinion) =>
            world.SpawnMinion(kind, team, SmithLane.Upper, new Vec2(x, y), West);

        /// <summary>A hit out of nowhere, by the real rules. It lands on this tick.</summary>
        public static void Hit(WorldState world, TickData tick, int source, int target, int damage) =>
            tick.Hits.Add(new PendingHit(world.TakeCastId(), source, target, damage));

        void ILaneStage.SpawnWaves(WorldState world, TickData tick) => AtTheStart?.Invoke();

        void ILaneStage.Act(WorldState world, TickData tick)
        {
            _workUnits.Clear();
            for (int i = 0; i < world.UnitCount; i++)
            {
                var unit = world.UnitAt(i);
                if (unit.Team is Team team) _workUnits.Add(new LaneUnit(unit.Id, unit.Kind, team, unit.Place, unit.IsAlive, isSeen: false));
            }
            foreach (var me in _workUnits)
            {
                int minion = world.IndexOfMinion(me.Id);
                if (minion >= 0) world.Minions[minion].State = world.Minions[minion].State.Act(world.Tick, me, false, Array.Empty<LaneUnit>()).Next;
                else if (EntityIds.IsStructure(me.Id))
                {
                    ref Structure structure = ref world.Structures[me.Id - EntityIds.FirstStructure];
                    structure.State = structure.State.Act(world.Tick, me, Array.Empty<LaneUnit>()).Next;
                }
            }
        }

        void ICampStage.Act(WorldState world, TickData tick)
        {
            _workHeroes.Clear();
            foreach (var hero in world.Heroes) _workHeroes.Add(new CampHero(hero.EntityId, hero.Position, hero.IsAlive));
            for (int i = 0; i < world.Camps.Length; i++)
            {
                ref Camp camp = ref world.Camps[i];
                Vec2 place = camp.State.IsHere ? camp.Place : camp.State.Home;
                camp.State = camp.State.Act(world.Tick, place, _workHeroes,
                    TeamSight.Sees(world, tick.Sight, Team.Blue, place), TeamSight.Sees(world, tick.Sight, Team.Red, place)).Next;
            }
            EachTick?.Invoke(world, tick);
        }

        void IEndingStage.Judge(WorldState world, TickData tick) => AtTheEnd?.Invoke(world, tick);

        void ILaneStage.AfterHits(WorldState world, TickData tick) { }
        void ICampStage.AfterHits(WorldState world, TickData tick) { }
        void IEconomyStage.ReturnHeroes(WorldState world, TickData tick) { }
        void IEconomyStage.RunFountains(WorldState world, TickData tick) { }
        void IEconomyStage.Settle(WorldState world, TickData tick) { }
    }
}
