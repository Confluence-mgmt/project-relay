using Relay.Sim;

namespace Relay.Sim.Tests.World
{
    /// <summary>The places of Crossroads (SPEC section 06), written down again so that these tests need no content.</summary>
    internal static class TestField
    {
        // The ids they get.
        public const int BlueCore = 11, BlueUpperGate = 12, BlueLowerGate = 13, RedCore = 14, RedUpperGate = 15, RedLowerGate = 16;
        public const int WestFang = 21, WestShell = 22, WestEmber = 23, EastFang = 24, EastShell = 25, EastEmber = 26;

        public static readonly MatchField Crossroads = Make();

        private static readonly Lazy<MatchMap> LazyMap = new Lazy<MatchMap>(() =>
        {
            NavGrid heroes = Movement.RealMap.Grid;
            var ground = Enumerable.Range(0, heroes.CellCount).Select(heroes.IsGround).ToArray();
            var minions = new NavGrid(heroes.Origin, heroes.Width, heroes.Height, ground, 350);
            return new MatchMap(Movement.RealMap.Sight, Enumerable.Repeat(heroes, 16).ToArray(), Enumerable.Repeat(minions, 16).ToArray()).With(Crossroads);
        });

        /// <summary>
        /// The real map with this field, for heroes, camps and minions. Gates can fall on it, but the ground stays as it was: making all 16
        /// takes too long for a test. <c>MatchMaps.FullCrossroads</c> has them.
        /// </summary>
        public static MatchMap Map => LazyMap.Value;

        private static MatchField Make()
        {
            var structures = new List<StructurePlace>();
            var camps = new List<CampPlace>();
            foreach (var (team, side) in new[] { (Team.Blue, -1), (Team.Red, 1) })
            {
                structures.Add(new StructurePlace(team, UnitKind.Core, new Vec2(side * 62_000, 0)));
                structures.Add(new StructurePlace(team, UnitKind.Gate, new Vec2(side * 46_000, 26_000), SmithLane.Upper, team == Team.Blue ? 1 : 4));
                structures.Add(new StructurePlace(team, UnitKind.Gate, new Vec2(side * 46_000, -26_000), SmithLane.Lower, team == Team.Blue ? 2 : 8));
                var inward = Direction.From(new Vec2(-side, 0));
                camps.Add(new CampPlace(CampKind.Fang, new Vec2(side * 27_000, 13_000), inward));
                camps.Add(new CampPlace(CampKind.Shell, new Vec2(side * 39_000, 0), inward));
                camps.Add(new CampPlace(CampKind.Ember, new Vec2(side * 27_000, -13_000), inward));
            }
            return new MatchField(structures, camps, Road(26_000), Road(-26_000), 8_000, new Vec2(-68_000, 0), new Vec2(68_000, 0), 11_000);

            static Vec2[] Road(int y) => new[] { new Vec2(-62_000, 0), new Vec2(-46_000, y), new Vec2(0, y), new Vec2(46_000, y), new Vec2(62_000, 0) };
        }
    }

    /// <summary>
    /// Stages that do nothing at all, not even keep the units up to date. A test that is not about a stage puts these in its place, or it
    /// would change with everything that is built into the real one.
    /// </summary>
    internal sealed class IdleStages : ILaneStage, ICampStage, ISmithStage, IEconomyStage, IEndingStage, ISpecStage
    {
        void ILaneStage.SpawnWaves(WorldState world, TickData tick) { }
        void ILaneStage.Act(WorldState world, TickData tick) { }
        void ILaneStage.AfterHits(WorldState world, TickData tick) { }
        void ICampStage.Act(WorldState world, TickData tick) { }
        void ICampStage.AfterHits(WorldState world, TickData tick) { }
        void ISmithStage.Halt(WorldState world, TickData tick) { }
        void ISmithStage.Strike(WorldState world, TickData tick) { }
        void ISmithStage.Claim(WorldState world, TickData tick) { }
        void IEconomyStage.ReturnHeroes(WorldState world, TickData tick) { }
        void IEconomyStage.Trade(WorldState world, TickData tick) { }
        void IEconomyStage.RunFountains(WorldState world, TickData tick) { }
        void IEconomyStage.Settle(WorldState world, TickData tick) { }
        void IEndingStage.Judge(WorldState world, TickData tick) { }
        void ISpecStage.Choose(WorldState world, TickData tick) { }
        void ISpecStage.Taunt(WorldState world, TickData tick) { }
        void ISpecStage.Run(WorldState world, TickData tick) { }
        void ISpecStage.Settle(WorldState world, TickData tick) { }
    }

    /// <summary>
    /// Stages in which every unit keeps up with the clock and does nothing else: nobody walks and nobody is hurt by them. For tests of
    /// hits, gold and the end, which need something to hit. A script can run after they have acted.
    /// </summary>
    internal sealed class StandingUnits : ILaneStage, ICampStage
    {
        private readonly List<LaneUnit> _workUnits = new List<LaneUnit>();
        private readonly List<CampHero> _workHeroes = new List<CampHero>();
        private readonly List<(int Tick, Action<TickData> Do)> _script = new List<(int, Action<TickData>)>();

        /// <summary>Runs after all units have acted on this tick, where they would strike and shoot.</summary>
        public void At(int tick, Action<TickData> action) => _script.Add((tick, action));

        void ILaneStage.SpawnWaves(WorldState world, TickData tick) { }

        void ILaneStage.Act(WorldState world, TickData tick)
        {
            _workUnits.Clear();
            for (int i = 0; i < world.UnitCount; i++)
            {
                var unit = world.UnitAt(i);
                if (unit.Team is Team team) _workUnits.Add(new LaneUnit(unit.Id, unit.Kind, team, unit.Place, unit.IsAlive));
            }
            foreach (var me in _workUnits)
            {
                int minion = world.IndexOfMinion(me.Id);
                if (minion >= 0) world.Minions[minion].State = world.Minions[minion].State.Act(world.Tick, me, false, _workUnits).Next;
                else if (EntityIds.IsStructure(me.Id))
                {
                    ref Structure structure = ref world.Structures[me.Id - EntityIds.FirstStructure];
                    structure.State = structure.State.Act(world.Tick, me, _workUnits).Next;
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
                camp.State = camp.State.Act(world.Tick, camp.Place, _workHeroes, default, default).Next;
            }
            foreach (var (when, action) in _script)
                if (when == world.Tick) action(tick);
        }

        void ILaneStage.AfterHits(WorldState world, TickData tick) { }
        void ICampStage.AfterHits(WorldState world, TickData tick) { }
    }
}
