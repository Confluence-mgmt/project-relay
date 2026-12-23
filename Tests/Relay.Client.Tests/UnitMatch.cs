using System.Reflection;
using Relay.Content;
using Relay.DevNet;
using Relay.Protocol;
using Relay.Server;
using Relay.Sim;

namespace Relay.Client.Tests
{
    /// <summary>
    /// One player in seat 0 on the full map, with the real server on the other end of a line with a delay. The test may change the world
    /// between two frames. With a script the units do only what it says, otherwise the lanes and camps are the real ones.
    /// </summary>
    internal sealed class UnitMatch
    {
        private const int FrameMs = 5;

        private readonly MatchHost _host;

        public UnitMatch(int roundTripMs, Action<WorldState> setUp, UnitScript? script = null, bool isBadLine = false, ulong seed = 1, HeroDef? hero = null)
        {
            var heroes = Enumerable.Repeat(hero ?? JinwooKit.Practice, WorldState.SeatCount).ToArray();
            var map = MatchMaps.FullCrossroads;
            var world = new WorldState(seed, heroes);
            var stages = script == null ? new StageSet() : new StageSet { Lanes = script, Camps = script, Economy = script, Ending = script };
            var settings = new MatchSettings { MatchId = 7, StartPlayers = 1, Map = map, Heroes = heroes };
            _host = new MatchHost(settings, Log.Add, new Simulation(world, stages, map.Map));
            setUp(world); // only now, because the host wants a match at its start
            // As in the duel report: 2% are lost.
            var link = isBadLine ? new LinkConditions(roundTripMs / 2, jitterMs: 5, lossPerThousand: 20) : new LinkConditions(roundTripMs / 2);
            var (near, far) = MemoryChannel.CreatePair(link, seed);
            _host.Add(far);
            Client = new MatchClient(near, 7, 0, new OwnHeroRules(heroes, map.Map));
            Client.Own!.Corrected += Corrections.Add;
        }

        public MatchClient Client { get; }
        public OwnHero Own => Client.Own!;
        public WorldState World => _host.World;
        public HeroState Me => World.Heroes[0];
        public SnapshotMessage Newest => Client.State.Newest!;
        public List<OwnCorrection> Corrections { get; } = new();
        public List<string> Log { get; } = new();
        public long Now { get; private set; }

        /// <summary>The server does nothing while this is true, so nothing new is known here.</summary>
        public bool IsServerAsleep { get; set; }

        /// <summary>The own world of the client, that nobody else can look into.</summary>
        public WorldState Small => (WorldState)typeof(OwnHero).GetField("_world", BindingFlags.NonPublic | BindingFlags.Instance)!.GetValue(Own)!;

        public string About => $"{Own.Snaps} snaps, corrections of {string.Join(' ', Corrections.Select(c => $"{c.Tick}:{c.SizeMm}"))}\n{string.Join('\n', Log)}\n{Own.LastFault}";

        public void Run(int ms, Action? everyFrame = null)
        {
            for (long end = Now + ms; Now < end;)
            {
                Now += FrameMs;
                Client.Update(Now);
                everyFrame?.Invoke();
                if (!IsServerAsleep) _host.Advance(Now);
            }
        }

        /// <summary>Goes on until this is true, or for this long. It says whether it was true.</summary>
        public bool RunUntil(Func<bool> isThere, int mostMs)
        {
            for (long end = Now + mostMs; Now < end && !isThere();) Run(FrameMs);
            return isThere();
        }

        /// <summary>What the player calls the one who stands here, or nearest to it.</summary>
        public UnitSnapshot Shown(Vec2 place) => Newest.Match!.Units.OrderBy(u => (u.Position - place).LengthSquared).First();
    }

    /// <summary>Everyone keeps up with the clock and does nothing by himself. Camps come, wake and die by the real rules.</summary>
    internal sealed class UnitScript : ILaneStage, ICampStage, IEconomyStage, IEndingStage
    {
        private static readonly Direction West = Direction.From(new Vec2(-1, 0));
        private readonly List<LaneUnit> _structures = new();
        private readonly List<CampHero> _heroes = new();
        private readonly List<(int Target, int Damage)> _hits = new();

        /// <summary>Runs on every tick, after the heroes have walked and before anyone is hit.</summary>
        public Action<WorldState>? EachTick { get; set; }

        /// <summary>Only from <see cref="EachTick"/>.</summary>
        public static int Spawn(WorldState world, Team team, Vec2 place, UnitKind kind = UnitKind.MeleeMinion)
        {
            int id = world.SpawnMinion(kind, team, SmithLane.Upper, place, West);
            Act(world, ref world.Minions[^1]);
            return id;
        }

        /// <summary>A hit of the hero in seat 2, out of nowhere. It lands on the next tick that is played. For a camp he steps into its ring first.</summary>
        public void Hit(int targetId, int damage) => _hits.Add((targetId, damage));

        private static void Act(WorldState world, ref Minion minion) => minion.State =
            minion.State.Act(world.Tick, new LaneUnit(minion.Id, minion.Kind, minion.Team, minion.Place, minion.IsAlive), false, Array.Empty<LaneUnit>()).Next;

        void ILaneStage.Act(WorldState world, TickData tick)
        {
            _structures.Clear();
            foreach (var structure in world.Structures) _structures.Add(new LaneUnit(structure.Id, structure.Kind, structure.Team, structure.Place, structure.IsAlive));
            for (int i = 0; i < world.Structures.Length; i++) world.Structures[i].State = world.Structures[i].State.Act(world.Tick, _structures[i], _structures).Next;
            for (int i = 0; i < world.Minions.Length; i++) Act(world, ref world.Minions[i]);
        }

        void ICampStage.Act(WorldState world, TickData tick)
        {
            _heroes.Clear();
            foreach (var hero in world.Heroes) _heroes.Add(new CampHero(hero.EntityId, hero.Position, hero.IsAlive));
            for (int i = 0; i < world.Camps.Length; i++)
            {
                ref Camp camp = ref world.Camps[i];
                camp.State = camp.State.Act(world.Tick, camp.State.IsHere ? camp.Place : camp.State.Home, _heroes, new CampSight(true, true), new CampSight(true, true)).Next;
            }
            EachTick?.Invoke(world);
            foreach (var (target, _) in _hits)
                if (EntityIds.IsCamp(target)) world.Heroes[2].Position = world.Camps[target - EntityIds.FirstCamp].State.Home + new Vec2(0, 3_000);
            foreach (var (target, damage) in _hits) tick.Hits.Add(new PendingHit(world.TakeCastId(), 3, target, damage));
            _hits.Clear();
        }

        void ILaneStage.SpawnWaves(WorldState world, TickData tick) { }
        void ILaneStage.AfterHits(WorldState world, TickData tick) { }
        void ICampStage.AfterHits(WorldState world, TickData tick) { }
        void IEconomyStage.ReturnHeroes(WorldState world, TickData tick) { }
        void IEconomyStage.Trade(WorldState world, TickData tick) { }
        void IEconomyStage.RunFountains(WorldState world, TickData tick) { }
        void IEconomyStage.Settle(WorldState world, TickData tick) { }
        void IEndingStage.Judge(WorldState world, TickData tick) { }
    }
}
