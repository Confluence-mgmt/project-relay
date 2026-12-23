using Relay.Sim;
using Relay.Sim.Tests.World;

namespace Relay.Sim.Tests.Combat
{
    /// <summary>
    /// A match on the real tick loop, with a script in place of casting and shots: <see cref="At"/> runs where casts start,
    /// so guards open there, and <see cref="HitAt"/> adds its hit where shots would. Nobody but the two heroes is near.
    /// </summary>
    internal sealed class Duel : ICastingStage, IProjectileStage
    {
        private readonly Simulation _simulation;
        private readonly List<(int Tick, Action Do)> _casts = new List<(int, Action)>();
        private readonly List<(int Tick, PendingHit Hit)> _hits = new List<(int, PendingHit)>();

        public Duel(int tick = 90)
        {
            _simulation = new Simulation(TestWorlds.New(), new CommandIntake(), new MovementStage(), new CombatStage(), this, this);
            World.Tick = tick;
            Hero.Position = new Vec2(0, 0);
            Enemy.Position = new Vec2(1500, 0);
        }

        public WorldState World => _simulation.World;

        /// <summary>Blue, at zero, facing east. 1200 HP, basics of 100 damage every 30 ticks with a windup of 6.</summary>
        public HeroState Hero => World.Heroes[0];

        /// <summary>Red, 1.5 metres east of <see cref="Hero"/>. The same hero.</summary>
        public HeroState Enemy => World.Heroes[3];

        public List<SimEvent> Events { get; } = new List<SimEvent>();

        /// <summary>The kinds and amounts of what happened to this hero, in order.</summary>
        public (SimEventKind, int)[] On(HeroState hero) =>
            Events.Where(e => e.TargetId == hero.EntityId && e.Kind != SimEventKind.AttackStarted).Select(e => (e.Kind, e.Amount)).ToArray();

        public void At(int tick, Action action) => _casts.Add((tick, action));
        public void HitAt(int tick, PendingHit hit) => _hits.Add((tick, hit));

        /// <summary>What an accepted W does.</summary>
        public void GuardAt(int tick, HeroState hero, Direction facing) =>
            At(tick, () => hero.Guard = new GuardWindow(tick + hero.Def.W!.Guard!.Value.WindowTicks, facing));

        /// <summary>Orders a basic attack so that it lands on this tick.</summary>
        public void BasicAt(int tick, HeroState attacker, HeroState target) =>
            At(tick - attacker.Def.Basic.WindupTicks, () => Attack(attacker, target));

        public static void Attack(HeroState attacker, HeroState target)
        {
            attacker.Order = OrderKind.Attack;
            attacker.OrderTargetId = target.EntityId;
        }

        public static void Cancel(HeroState hero)
        {
            hero.Order = OrderKind.None;
            hero.OrderTargetId = EntityIds.None;
        }

        /// <summary>A hit of the enemy on the hero, from the east unless told otherwise.</summary>
        public PendingHit Hit(int damage, int castId = 50, Vec2? toSource = null, ImpactTime time = default, int executeBelowBp = 0,
            HitStatus? status = null, HitPush? push = null, int attackerBp = DamageFormula.FullBp) =>
            new PendingHit(castId, Enemy.EntityId, Hero.EntityId, damage, attackerBp, toSource ?? new Vec2(1000, 0), time, executeBelowBp, status, push);

        /// <summary>Works out every tick before this one.</summary>
        public Duel Until(int tick)
        {
            while (World.Tick < tick) Events.AddRange(_simulation.Step(Array.Empty<StampedCommand>()).Events);
            return this;
        }

        /// <summary>A point this far away, counter-clockwise from east. Negative degrees go clockwise.</summary>
        public static Vec2 AtAngle(int degrees, int distanceMm)
        {
            int size = Math.Abs(degrees);
            int x = (int)IntMath.DivRound((long)Angles.Cos(size) * distanceMm, Direction.Scale);
            int y = (int)IntMath.DivRound((long)Angles.Sin(size) * distanceMm, Direction.Scale);
            return new Vec2(x, degrees < 0 ? -y : y);
        }

        /// <summary>When a shot that flies this far on the tick reaches a hero whose edge is this far away.</summary>
        public static ImpactTime TimeOf(int gapMm, int stepMm)
        {
            Assert.True(Sweep.TryHit(new Vec2(0, 0), new Vec2(stepMm, 0), new Vec2(gapMm + 1000, 0), 1000, out ImpactTime time));
            return time;
        }

        void ICastingStage.StartCasts(WorldState world, TickData tick)
        {
            foreach (var (when, action) in _casts)
                if (when == world.Tick) action();
        }

        void ICastingStage.MoveDashes(WorldState world, TickData tick) { }
        void ICastingStage.ReleaseCasts(WorldState world, TickData tick) { }

        void IProjectileStage.FlyShots(WorldState world, TickData tick)
        {
            foreach (var (when, hit) in _hits)
                if (when == world.Tick) tick.Hits.Add(hit);
        }
    }
}
