using System.Diagnostics;
using Relay.Sim;
using Relay.Sim.Tests.Movement;
using Relay.Sim.Tests.World;

namespace Relay.Sim.Tests.Camps
{
    /// <summary>
    /// A real match with only the camps alive, played twice at once: what one side does, the other does on the mirrored half in the same tick.
    /// After every tick both halves must still be the exact mirror of each other, and everyone must stand where a body fits.
    /// Give orders for blue and west. Red and east follow.
    /// </summary>
    internal sealed class CampMatch
    {
        public const int Fang = TestField.WestFang, Shell = TestField.WestShell, Ember = TestField.WestEmber;

        private static readonly Vec2[] Corners = { new Vec2(-66_000, 5_000), new Vec2(-66_000, 3_000), new Vec2(-66_000, -5_000) };

        private readonly Simulation _simulation;
        private readonly NavGrid _grid;
        private readonly MatchMap _map;
        private readonly TimedCamps _camps = new TimedCamps();
        private readonly List<StampedCommand> _next = new List<StampedCommand>();
        private int _sequence;

        /// <param name="hero">Jinwoo as he is in a match unless told otherwise.</param>
        public CampMatch(HeroDef? hero = null) : this(TestField.Map, RealMap.Grid, hero, Corners) { }

        private CampMatch(MatchMap map, NavGrid grid, HeroDef? hero, Vec2[] places)
        {
            var world = new WorldState(7, Enumerable.Repeat(hero ?? JinwooKit.Hero, 6).ToArray());
            for (int seat = 0; seat < 3; seat++)
            {
                world.Heroes[seat].Position = places[seat];
                world.Heroes[seat + 3].Position = Flip(places[seat]);
            }
            _grid = grid;
            var idle = new IdleStages(); // no waves, gold or end gets in the way
            _simulation = new Simulation(world, new StageSet { Lanes = idle, Camps = _camps, Economy = idle, Ending = idle }, map);
            _map = map;
        }

        /// <summary>Another match that goes on from this state, on the same map and with a stage of its own.</summary>
        public Simulation Continue(WorldState from)
        {
            var idle = new IdleStages();
            return new Simulation(from, new StageSet { Lanes = idle, Economy = idle, Ending = idle }, _map);
        }

        /// <summary>What the heroes were told on each tick so far.</summary>
        public List<StampedCommand[]> Script { get; } = new List<StampedCommand[]>();

        /// <summary>One camp of each of these kinds on each half of a room of 40 by 24 metres.</summary>
        /// <param name="home">Of all the western ones.</param>
        /// <param name="isWall">What is solid on the west side, by the middle of each square. The east side is the mirror of it.</param>
        public static CampMatch InRoom(Vec2 home, Func<Vec2, bool> isWall, HeroDef? hero = null, params CampKind[] kinds)
        {
            const int width = 160, height = 96;
            var ground = new bool[width * height];
            for (int cell = 0; cell < ground.Length; cell++)
                ground[cell] = !isWall(new Vec2(-Math.Abs(cell % width * 250 - 19_875), cell / width * 250 - 11_875));
            var grid = new NavGrid(new Vec2(-20_000, -12_000), width, height, ground, Camp.RadiusMm);
            Vec2[] road = { new Vec2(-15_000, 11_000), new Vec2(15_000, 11_000) };
            var field = new MatchField(
                new[] { new StructurePlace(Team.Blue, UnitKind.Core, road[0]), new StructurePlace(Team.Red, UnitKind.Core, road[1]) },
                kinds.Select(k => new CampPlace(k, home, Direction.From(new Vec2(1, 0))))
                    .Concat(kinds.Select(k => new CampPlace(k, Flip(home), Direction.From(new Vec2(-1, 0))))).ToArray(),
                road, road, 1_000, road[0], road[1], 1_000);
            var map = new MatchMap(new SightMap(Array.Empty<MapRect>(), Array.Empty<MapRect>()), new[] { grid }).With(field);
            return new CampMatch(map, grid, hero, new[] { new Vec2(-19_000, 10_000), new Vec2(-17_500, 10_000), new Vec2(-16_000, 10_000) });
        }

        public Simulation Simulation => _simulation;
        public WorldState World => _simulation.World;
        public int Tick => World.Tick;
        public HeroState this[int seat] => World.Heroes[seat];

        public Camp Of(int id) => World.Camps[id - EntityIds.FirstCamp];

        /// <summary>
        /// Off for a match in which both teams hit the same camp on the same tick. One of the two hits has to come first, and blue's does, so
        /// the lethal one is blue's on both halves. The rewards do not care (ruling R41), and all else is still compared.
        /// </summary>
        public bool ComparesEvents { get; init; } = true;

        /// <summary>What the camp stage alone took on the last tick.</summary>
        public double LastMs => _camps.LastMs;

        // Only what happened to blue heroes and western camps, or because of them. The other half is the same.
        public List<SimEvent> Events { get; } = new List<SimEvent>();
        public List<MatchEvent> Announcements { get; } = new List<MatchEvent>();
        public List<UnitDeath> Deaths { get; } = new List<UnitDeath>();

        /// <summary>What reached this seat: the tick, the kind and how much.</summary>
        public (int Tick, SimEventKind Kind, int Amount)[] HitsOn(int seat) => Events
            .Where(e => e.TargetId == seat + 1 && e.Kind is SimEventKind.Damage or SimEventKind.Blocked)
            .Select(e => (e.Tick, e.Kind, e.Amount)).ToArray();

        public (int Tick, MatchEventKind Kind)[] Told(int camp) => Announcements.Where(a => a.UnitId == camp).Select(a => (a.Tick, a.Kind)).ToArray();

        public CampMatch Place(int seat, int x, int y)
        {
            Assert.True(_grid.Fits(new Vec2(x, y)), $"No room at {x}, {y}");
            this[seat].Position = new Vec2(x, y);
            this[seat + 3].Position = new Vec2(-x, y);
            return this;
        }

        /// <summary>For blue seats as well as red ones. The mirrored seat gets the mirrored order.</summary>
        public CampMatch Order(int seat, Verb verb, int target = EntityIds.None, int x = 0, int y = 0)
        {
            _sequence++;
            _next.Add(new StampedCommand(Tick, new Command(seat, _sequence, 0, verb, target, x, y)));
            _next.Add(new StampedCommand(Tick, new Command((seat + 3) % 6, _sequence, 0, verb, FlipId(target), -x, y)));
            return this;
        }

        public bool CanStand(Vec2 place) => _grid.Fits(place);

        /// <summary>For this seat and the mirrored one.</summary>
        public CampMatch SetHp(int seat, int hp)
        {
            this[seat].Hp = this[(seat + 3) % 6].Hp = hp;
            return this;
        }

        public CampMatch Attack(int seat, int target) => Order(seat, Verb.AttackTarget, target);
        public CampMatch Walk(int seat, int x, int y) => Order(seat, Verb.Move, x: x, y: y);

        /// <summary>Works out every tick before this one.</summary>
        public CampMatch Until(int tick)
        {
            while (Tick < tick) Step();
            return this;
        }

        public TickData Step()
        {
            // Red is often listed first. That must not matter.
            if (Tick % 2 == 0) _next.Reverse();
            Script.Add(_next.ToArray());
            _next.Clear();
            var tick = _simulation.Step(Script[^1]);
            CheckMirror(tick);
            foreach (var hero in World.Heroes)
                if (!_grid.Fits(hero.Position)) Assert.Fail($"Tick {Tick - 1}: seat {hero.Seat} is in a wall at {hero.Position}");
            foreach (var camp in World.Camps)
                if (camp.State.IsHere && !_grid.Fits(camp.Place)) Assert.Fail($"Tick {Tick - 1}: camp {camp.Id} is in a wall at {camp.Place}");
            Events.AddRange(tick.Events.Where(e => IsWest(e.SourceId) || IsWest(e.TargetId)));
            Announcements.AddRange(tick.Announcements.Where(a => IsWest(a.UnitId)));
            Deaths.AddRange(tick.Deaths.Where(d => IsWest(d.VictimId)));
            return tick;
        }

        private void CheckMirror(TickData tick)
        {
            for (int seat = 0; seat < 3; seat++)
            {
                HeroState blue = World.Heroes[seat], red = World.Heroes[seat + 3];
                if ((Flip(blue.Position), blue.Hp, blue.Order, FlipId(blue.OrderTargetId)) != (red.Position, red.Hp, red.Order, red.OrderTargetId))
                    Assert.Fail($"Tick {Tick - 1}, seat {seat}: {blue.Position} {blue.Hp} {blue.Order} against {red.Position} {red.Hp} {red.Order}");
            }
            int half = World.Camps.Length / 2;
            for (int i = 0; i < half; i++)
            {
                string west = Describe(World.Camps[i], false), east = Describe(World.Camps[i + half], true);
                if (west != east) Assert.Fail($"Tick {Tick - 1}\n{west}\n{east}");
            }
            if (ComparesEvents && tick.Events.Count > 0)
                Assert.Equal(Sorted(tick.Events.Select(e => (e.Kind, e.SourceId, e.TargetId, e.Amount, e.Flags).ToString())),
                    Sorted(tick.Events.Select(e => (e.Kind, FlipId(e.SourceId), FlipId(e.TargetId), e.Amount, e.Flags).ToString())));
            if (tick.Announcements.Count > 0)
                Assert.Equal(Sorted(tick.Announcements.Select(a => (a.Kind, a.UnitId, a.OtherId, a.Place, a.Amount).ToString())),
                    Sorted(tick.Announcements.Select(a => (a.Kind, FlipId(a.UnitId), FlipId(a.OtherId), Flip(a.Place), a.Amount).ToString())));
            if (World.Projectiles.Length > 0)
                Assert.Equal(Sorted(World.Projectiles.Select(p => (p.OwnerId, p.Origin, p.Direction.X, p.Direction.Y).ToString())),
                    Sorted(World.Projectiles.Select(p => (FlipId(p.OwnerId), Flip(p.Origin), -p.Direction.X, p.Direction.Y).ToString())));

            static string[] Sorted(IEnumerable<string> lines) => lines.OrderBy(x => x, StringComparer.Ordinal).ToArray();
        }

        /// <summary>Everything about a camp that anyone can notice, as it looks from the west.</summary>
        private string Describe(in Camp camp, bool flip)
        {
            var state = camp.State;
            CampTimer own = state.TimerFor(flip ? Team.Red : Team.Blue), other = state.TimerFor(flip ? Team.Blue : Team.Red);
            Vec2 See(Vec2 v) => flip ? Flip(v) : v;
            return $"{state.Kind} {state.Mode} hp {state.Hp} at {See(camp.Place)} rest {See(camp.MoveRemainder)} looks {(flip ? -camp.Facing.X : camp.Facing.X)} {camp.Facing.Y}"
                + $" target {(flip ? FlipId(state.TargetId) : state.TargetId)} ready {state.ReadyTick} patience {state.Patience} held {state.HeldTicks} up {state.UpTick} tell {(state.Tell is CampTell tell ? (flip ? FlipId(tell.HeroId) : tell.HeroId, See(tell.Place), tell.LandTick) : null)}"
                + $" own {own.Kind} {own.ReturnTick} other {other.Kind} {other.ReturnTick}";
        }

        private bool IsWest(int id) => EntityIds.IsHero(id) ? id <= 3 : EntityIds.IsCamp(id) && id - EntityIds.FirstCamp < World.Camps.Length / 2;

        private int FlipId(int id)
        {
            if (EntityIds.IsHero(id)) return id > 3 ? id - 3 : id + 3;
            if (!EntityIds.IsCamp(id)) return id;
            int half = World.Camps.Length / 2;
            return id - EntityIds.FirstCamp < half ? id + half : id - half;
        }

        public static Vec2 Flip(Vec2 v) => new Vec2(-v.X, v.Y);

        /// <summary>The real stage with a clock around it.</summary>
        private sealed class TimedCamps : ICampStage
        {
            private readonly CampStage _stage = new CampStage();

            public double LastMs { get; private set; }

            public void Act(WorldState world, TickData tick)
            {
                long start = Stopwatch.GetTimestamp();
                _stage.Act(world, tick);
                LastMs = (Stopwatch.GetTimestamp() - start) * 1000.0 / Stopwatch.Frequency;
            }

            public void AfterHits(WorldState world, TickData tick)
            {
                long start = Stopwatch.GetTimestamp();
                _stage.AfterHits(world, tick);
                LastMs += (Stopwatch.GetTimestamp() - start) * 1000.0 / Stopwatch.Frequency;
            }
        }
    }
}
