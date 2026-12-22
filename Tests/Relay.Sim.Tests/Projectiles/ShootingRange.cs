using Relay.Sim;
using Relay.Sim.Tests.World;

namespace Relay.Sim.Tests.Projectiles
{
    /// <summary>
    /// A match with only the projectile stage in it. Heroes are moved by hand, the way the movement stage would.
    /// Everyone starts far away from the middle, where the tests shoot.
    /// </summary>
    internal sealed class ShootingRange
    {
        private readonly IProjectileStage _stage = new ProjectileStage();
        private readonly ITerrain _terrain;

        /// <param name="terrain">The open map unless told otherwise.</param>
        /// <param name="world">Heroes with contact basics unless told otherwise.</param>
        public ShootingRange(ITerrain? terrain = null, WorldState? world = null)
        {
            World = world ?? TestWorlds.New();
            _terrain = terrain ?? OpenTerrain.Instance;
            World.Tick = 100;
            foreach (var hero in World.Heroes)
                hero.Position = new Vec2(hero.Team == Team.Blue ? -70_000 : 70_000, -30_000 + 2_000 * (hero.Seat % 3));
        }

        public WorldState World { get; }

        /// <summary>Every hit so far, with the tick it landed on.</summary>
        public List<(int Tick, PendingHit Hit)> Hits { get; } = new List<(int, PendingHit)>();

        public List<SimEvent> Events { get; } = new List<SimEvent>();

        /// <summary>18 m/s is 600 mm per tick, and it touches a hero at 1000 + 500 mm.</summary>
        public static ShotDef Shot(int speed = 18_000, int width = 2_000, int range = 15_000, bool pierces = false) =>
            new ShotDef(0, 300, width, range, speed, pierces, 1_500);

        public Projectile Fire(int seat, Vec2 from, Vec2 aim, ShotDef shot, int castId = 1)
        {
            var hero = World.Heroes[seat];
            var place = hero.Position;
            hero.Position = from;
            hero.Facing = Direction.From(aim);
            var fired = World.FireShot(hero, castId, shot);
            hero.Position = place;
            return fired;
        }

        public void Place(int seat, int x, int y) => World.Heroes[seat].Position = new Vec2(x, y);

        /// <summary>Works out one tick. <paramref name="move"/> runs where movement would.</summary>
        public List<PendingHit> Step(Action? move = null)
        {
            Assert.True(World.Tick < 1_000, "The shot never ended.");
            var tick = new TickData(World, _terrain);
            move?.Invoke();
            _stage.FlyShots(World, tick);
            Events.AddRange(tick.Events);
            Hits.AddRange(tick.Hits.Select(h => (World.Tick, h)));
            World.Tick++;
            return tick.Hits;
        }

        /// <summary>Steps until nothing is in the air.</summary>
        public void Finish(Action? move = null)
        {
            while (World.Projectiles.Length + World.FollowingShots.Length > 0) Step(move);
        }
    }

    /// <summary>Walls along y, from edge to edge of the map, at the given places on x.</summary>
    internal sealed class Walls : ITerrain
    {
        private readonly int[] _xs;

        public Walls(params int[] xs) => _xs = xs;

        public Vec2 StopOf(Vec2 from, Vec2 to, int bodyRadiusMm) => throw new NotSupportedException();
        public Vec2 SlideTo(Vec2 from, Vec2 to, int bodyRadiusMm) => throw new NotSupportedException();
        public bool FitsAlong(Vec2 from, Vec2 to, int bodyRadiusMm) => throw new NotSupportedException();
        public bool FindRoute(MapSide side, Vec2 from, Vec2 to, int bodyRadiusMm, List<Vec2> waypoints) => throw new NotSupportedException();

        public bool StopsShot(Vec2 from, Vec2 to, out ImpactTime time)
        {
            time = default;
            foreach (int x in _xs)
                if (Sweep.TryHit(new Vec2(from.X, 0), new Vec2(to.X, 0), new Vec2(x, 0), 0, out time)) return true;
            return false;
        }
    }
}
