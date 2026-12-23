using System.Reflection;
using Relay.Sim;
using Relay.Sim.Tests.World;

namespace Relay.Sim.Tests.Match
{
    /// <summary>
    /// A match on the real loop with the real economy. Units stand still, and the test says who hits whom. Every test plays it twice,
    /// the second time with the teams and east and west swapped (<see cref="BothWays"/>): the test talks about the same seats and ids both times,
    /// and this class turns them round.
    /// </summary>
    internal sealed class EconomyMatch
    {
        private readonly Simulation _simulation;
        private readonly StandingUnits _units = new StandingUnits();
        private readonly List<StampedCommand> _next = new List<StampedCommand>();
        private readonly Dictionary<int, List<(int Source, int Target, int Damage, HitStatus? Status)>> _hits = new Dictionary<int, List<(int, int, int, HitStatus?)>>();
        private int _sequence;

        public EconomyMatch(bool isSwapped = false, IEndingStage? ending = null, HeroDef? hero = null, WorldState? world = null, bool onMap = false)
        {
            IsSwapped = isSwapped;
            world ??= new WorldState(7, Enumerable.Repeat(hero ?? TestWorlds.JinwooWithAbilities(), 6).ToArray());
            _simulation = new Simulation(world, new StageSet { Lanes = _units, Camps = new BesideCamps(_units), Ending = ending ?? new IdleStages() }, onMap ? TestField.Map : null, field: TestField.Crossroads);
        }

        public static void BothWays(Action<EconomyMatch> play)
        {
            play(new EconomyMatch());
            play(new EconomyMatch(isSwapped: true));
        }

        public bool IsSwapped { get; }
        public WorldState World => _simulation.World;
        public List<TickData> Ticks { get; } = new List<TickData>();
        public TickData Last => Ticks[^1];

        public HeroState Hero(int seat) => World.Heroes[Seat(seat)];
        public int Gold(int seat) => World.EconomyMemory.GoldOf(Seat(seat));
        public int[] Golds => Enumerable.Range(0, 6).Select(Gold).ToArray();
        public int ReturnTick(int seat) => World.EconomyMemory.ReturnTickOf(Seat(seat));
        public int HpOf(int id) => World.TryFind(Id(id), out var unit) ? unit.Hp : 0;
        public Vec2 PlaceOf(int seat) => Turned(Hero(seat).Position);

        /// <summary>What was announced of this kind: about whom, with whom, and how much. In the order of ids, because nobody may rely on another.</summary>
        public (int Tick, int Unit, int Other, int Amount)[] Announced(MatchEventKind kind, bool lastOnly = false) => (lastOnly ? Last.Announcements : Ticks.SelectMany(t => t.Announcements))
            .Where(e => e.Kind == kind).Select(e => (e.Tick, Id(e.UnitId), Id(e.OtherId), e.Amount)).Order().ToArray();

        /// <summary>The gold that was paid for something.</summary>
        public (int Tick, int Unit, int Other, int Amount)[] Paid => Announced(MatchEventKind.GoldEarned).Where(e => e.Other != EntityIds.None).ToArray();

        public EconomyMatch Place(int seat, int x, int y)
        {
            Hero(seat).Position = Turned(new Vec2(x, y));
            return this;
        }

        /// <summary>Gold out of nowhere, by seat. Its ranks come with the next tick.</summary>
        public EconomyMatch Give(params int[] gold)
        {
            for (int seat = 0; seat < gold.Length; seat++) Call("AddGold", Seat(seat), gold[seat]);
            return this;
        }

        public HeroBounty Bounty(int seat) => World.EconomyMemory.BountyOf(Seat(seat));

        /// <summary>Its bounty from now on, in gold and in 1/420 gold on top. Everything else about it stays.</summary>
        public EconomyMatch SetBounty(int seat, int gold, int units = 0)
        {
            object bounty = Bounty(seat);
            typeof(HeroBounty).GetProperty(nameof(HeroBounty.Units))!.SetValue(bounty, gold * BountyRules.UnitsPerGold + units);
            Call("SetBounty", Seat(seat), bounty);
            return this;
        }

        /// <summary>A dead hero comes back sooner than the rules let him.</summary>
        public EconomyMatch ReturnEarly(int seat, int tick)
        {
            Call("SetReturnTick", Seat(seat), tick);
            return this;
        }

        private void Call(string method, params object[] with) =>
            typeof(EconomyState).GetMethod(method, BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(World.EconomyMemory, with);

        public int Minion(Team team, UnitKind kind = UnitKind.MeleeMinion, int x = 0, int y = 0) =>
            World.SpawnMinion(kind, IsSwapped ? 1 - team : team, SmithLane.Upper, Turned(new Vec2(x, y)), Direction.From(new Vec2(1, 0)));

        /// <summary>A slow or stun that does no damage. No hit in the game is like that yet, so only its event is here.</summary>
        public EconomyMatch Control(int tick, int source, int target)
        {
            _units.At(tick, t => t.AddEvent(World, SimEventKind.StatusApplied, 0, Id(source), Id(target)));
            return this;
        }

        public EconomyMatch Kill(int tick, int source, Team team, int x, int y, out int minion)
        {
            minion = Minion(team, UnitKind.MeleeMinion, x, y);
            return Hit(tick, source, minion);
        }

        /// <summary>One hit on this tick, by a hero (1 to 6) or anything else. All hits of a tick land at the same moment.</summary>
        public EconomyMatch Hit(int tick, int source, int target, int damage = 5_000, HitStatus? status = null)
        {
            if (!_hits.TryGetValue(tick, out var list))
            {
                _hits[tick] = list = new List<(int, int, int, HitStatus?)>();
                _units.At(tick, Land);
            }
            list.Add((source, target, damage, status));
            return this;
        }

        public EconomyMatch Send(int seat, Verb verb, int target = EntityIds.None, int x = 0, int y = 0)
        {
            Vec2 aim = Turned(new Vec2(x, y));
            _next.Add(new StampedCommand(World.Tick, new Command(Seat(seat), ++_sequence, 0, verb, Id(target), aim.X, aim.Y)));
            return this;
        }

        /// <summary>Works out every tick before this one.</summary>
        public EconomyMatch Until(int tick)
        {
            while (World.Tick < tick) Step();
            return this;
        }

        public EconomyMatch Step()
        {
            Ticks.Add(_simulation.Step(_next.ToArray()));
            _next.Clear();
            return this;
        }

        /// <summary>Real attacks get their ids in seat order, so blue is first in both ways of playing. That is what may not matter.</summary>
        private void Land(TickData tick)
        {
            foreach (var hit in _hits[World.Tick].OrderBy(h => Id(h.Source)))
                tick.Hits.Add(new PendingHit(World.TakeCastId(), Id(hit.Source), Id(hit.Target), hit.Damage, status: hit.Status));
        }

        private int Seat(int seat) => IsSwapped ? (seat + 3) % 6 : seat;
        private Vec2 Turned(Vec2 place) => IsSwapped ? new Vec2(-place.X, place.Y) : place;

        /// <summary>Whoever hits a camp stands in its ring for that moment, or nothing would happen (ruling R89). The tests only care who it was.</summary>
        private sealed class BesideCamps : ICampStage
        {
            private readonly ICampStage _units;
            private readonly List<(HeroState Hero, Vec2 Place)> _away = new List<(HeroState, Vec2)>();
            public BesideCamps(ICampStage units) => _units = units;

            public void Act(WorldState world, TickData tick)
            {
                _units.Act(world, tick);
                foreach (var hit in tick.Hits)
                {
                    if (!EntityIds.IsCamp(hit.TargetId) || world.FindHero(hit.SourceId) is not HeroState hero) continue;
                    _away.Add((hero, hero.Position));
                    hero.Position = world.Camps[hit.TargetId - EntityIds.FirstCamp].State.Home;
                }
            }

            public void AfterHits(WorldState world, TickData tick)
            {
                for (int i = _away.Count - 1; i >= 0; i--) _away[i].Hero.Position = _away[i].Place;
                _away.Clear();
                _units.AfterHits(world, tick);
            }
        }

        /// <summary>Its own reverse. Minions have the same ids both times.</summary>
        private int Id(int id)
        {
            if (!IsSwapped || id == EntityIds.None || EntityIds.IsMinion(id)) return id;
            int first = EntityIds.IsHero(id) ? EntityIds.FirstHero : EntityIds.IsStructure(id) ? EntityIds.FirstStructure : EntityIds.FirstCamp;
            return first + (id - first + 3) % 6;
        }
    }
}
