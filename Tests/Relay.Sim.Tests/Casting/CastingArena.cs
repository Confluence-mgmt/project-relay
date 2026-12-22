using Relay.Sim;
using Relay.Sim.Tests.World;

namespace Relay.Sim.Tests.Casting
{
    /// <summary>
    /// A match with orders, casting, attacks and walking in it, in the order of Stages.cs, close included. Shots are fired but
    /// do not fly. T-026 and T-027 teach movement and combat about casts. Until then this keeps them off heroes that are held.
    /// </summary>
    internal sealed class CastingArena
    {
        private readonly ICastingStage _casting = new CastingStage();
        private readonly IMovementStage _movement = new MovementStage();
        private readonly ICombatStage _combat = new CombatStage();
        private readonly List<StampedCommand> _next = new List<StampedCommand>();
        private int _sequence;

        /// <summary>Blue, at zero, facing east. Everyone not named here is far away.</summary>
        public HeroState Hero => World.Heroes[0];

        /// <summary>Red, 1.5 metres east of <see cref="Hero"/>.</summary>
        public HeroState Enemy => World.Heroes[3];

        public WorldState World { get; }
        public ITerrain Terrain { get; set; } = OpenTerrain.Instance;

        // Everything of every tick so far. The number beside each is its tick.
        public List<SimEvent> Events { get; } = new List<SimEvent>();
        public List<(int Tick, CastRefusal Refusal)> Refusals { get; } = new List<(int, CastRefusal)>();
        public List<(int Tick, PendingHit Hit)> Hits { get; } = new List<(int, PendingHit)>();

        /// <summary>Tick and entity of every hero who had a buffered cast when the tick began.</summary>
        public HashSet<(int, int)> Buffered { get; } = new HashSet<(int, int)>();

        /// <summary>The first step is tick 100.</summary>
        public CastingArena()
        {
            World = TestWorlds.New();
            World.Tick = 100;
            for (int s = 0; s < WorldState.SeatCount; s++) World.Heroes[s].Position = new Vec2(-60_000 + 5_000 * s, 39_000);
            Hero.Position = new Vec2(0, 0);
            Enemy.Position = new Vec2(1_500, 0);
        }

        public CastingArena(WorldState world) => World = world;

        /// <summary>Gives a command to the next step. Several go in the order of the calls. Returns its sequence number.</summary>
        public int Order(Verb verb, int x = 0, int y = 0, int target = EntityIds.None, int seat = 0)
        {
            _next.Add(new StampedCommand(World.Tick, new Command(seat, ++_sequence, 0, verb, target, x, y)));
            return _sequence;
        }

        /// <summary>Works out one tick. <paramref name="hits"/> runs with the hits, so what it does is seen from the next tick on.</summary>
        public TickData Step(Action? hits = null)
        {
            var tick = new TickData(World, Terrain);
            var walking = new TickData(World, Terrain);
            tick.Commands.AddRange(_next);
            walking.Commands.AddRange(_next.Where(c => AbilitySlots.Of(c.Command.Verb) == null));
            _next.Clear();

            foreach (var hero in World.Heroes)
            {
                if (hero.BufferedCast.HasValue) Buffered.Add((World.Tick, hero.EntityId));
                hero.Expire(World.Tick);
            }
            _movement.ApplyOrders(World, walking);
            _casting.StartCasts(World, tick);
            WithoutOrders(h => h.Cast.HasValue || h.Has(StatusKind.Stun), () => _combat.UpdateAttacks(World, tick));
            _casting.MoveDashes(World, tick);
            WithoutOrders(h => !h.CanWalk, () => _movement.Move(World, tick));
            _combat.ReleaseAttacks(World, tick);
            _casting.ReleaseCasts(World, tick);
            Hits.AddRange(tick.Hits.Select(h => (World.Tick, h)));
            _combat.ResolveHits(World, tick);
            hits?.Invoke();

            foreach (var hero in World.Heroes)
            {
                Assert.False(hero.Cast.HasValue && hero.Windup.HasValue, "a cast and a windup at once");
                if (hero.IsAlive) continue;
                hero.Order = OrderKind.None;
                hero.OrderTargetId = EntityIds.None;
                hero.MoveGoal = null;
                hero.MoveRemainder = default;
                hero.Windup = null;
                hero.Cast = null;
                hero.BufferedCast = null;
                hero.Guard = null;
            }
            Events.AddRange(tick.Events);
            Refusals.AddRange(tick.CastRefusals.Select(r => (World.Tick, r)));
            World.Tick++;
            return tick;
        }

        /// <summary>Works out every tick before this one, so that the next step is this one.</summary>
        public void StepUntil(int tick)
        {
            while (World.Tick < tick) Step();
        }

        /// <summary>Goes to this tick and gives the command there. The tick itself is worked out too.</summary>
        public TickData Press(int tick, Verb verb, int x = 1_000, int y = 0)
        {
            StepUntil(tick);
            Order(verb, x, y);
            return Step();
        }

        public int[] TicksOf(SimEventKind kind) => Events.Where(e => e.Kind == kind).Select(e => e.Tick).ToArray();

        public (int, CastRefusalReason)[] RefusedOn => Refusals.Select(r => (r.Tick, r.Refusal.Reason)).ToArray();

        /// <summary>As if a hit on the tick before the next step had brought it.</summary>
        public static void Give(HeroState hero, StatusKind kind, int endTick) =>
            hero.Statuses = hero.Statuses.Append(new Status(kind, 4, 0, endTick)).ToArray();

        private void WithoutOrders(Func<HeroState, bool> held, Action run)
        {
            var kept = World.Heroes.Where(held).Select(h => (Hero: h, h.Order, h.OrderTargetId, h.MoveGoal)).ToArray();
            foreach (var k in kept)
            {
                k.Hero.Order = OrderKind.None;
                k.Hero.MoveGoal = null;
            }
            run();
            foreach (var k in kept) (k.Hero.Order, k.Hero.MoveGoal) = (k.Order, k.MoveGoal);
        }
    }
}
