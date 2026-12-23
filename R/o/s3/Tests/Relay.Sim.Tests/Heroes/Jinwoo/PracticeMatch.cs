using Relay.Sim;

namespace Relay.Sim.Tests.Heroes.Jinwoo
{
    /// <summary>
    /// A match on the real tick loop from tick 0. After the start everything happens through commands, as for a player.
    /// </summary>
    internal sealed class PracticeMatch
    {
        private readonly Simulation _simulation;
        private readonly List<StampedCommand> _next = new List<StampedCommand>();
        private int _sequence;

        /// <summary>The hero stands at zero. The other two of its team stay at their spawns, far from everything.</summary>
        /// <param name="hero">Seat 0.</param>
        /// <param name="enemy">Seats 3 to 5.</param>
        /// <param name="places">Where the enemies stand, from seat 3 on. The others stay at their spawns.</param>
        public PracticeMatch(HeroDef hero, HeroDef enemy, params Vec2[] places)
        {
            _simulation = new Simulation(1, new[] { hero, hero, hero, enemy, enemy, enemy });
            Hero.Position = new Vec2(0, 0);
            for (int i = 0; i < places.Length; i++) World.Heroes[3 + i].Position = places[i];
        }

        public WorldState World => _simulation.World;
        public HeroState Hero => World.Heroes[0];
        public HeroState Enemy => World.Heroes[3];
        public AbilityState this[AbilitySlot slot] => Hero.Abilities[(int)slot];

        public List<SimEvent> Events { get; } = new List<SimEvent>();
        public List<(int Tick, CastRefusalReason Reason)> Refusals { get; } = new List<(int, CastRefusalReason)>();

        /// <summary>Works out every tick before this one.</summary>
        public PracticeMatch Until(int tick)
        {
            while (World.Tick < tick)
            {
                var done = _simulation.Step(_next.ToArray());
                _next.Clear();
                Assert.Empty(done.Rejections);
                Events.AddRange(done.Events);
                Refusals.AddRange(done.CastRefusals.Select(r => (World.Tick - 1, r.Reason)));
            }
            return this;
        }

        /// <summary>Gives a command on this tick, which is not worked out yet. Several go in the order of the calls.</summary>
        public PracticeMatch At(int tick, Verb verb, int x = 0, int y = 0, int target = EntityIds.None, int seat = 0)
        {
            Until(tick);
            _next.Add(new StampedCommand(tick, new Command(seat, ++_sequence, 0, verb, target, x, y)));
            return this;
        }

        public int[] TicksOf(SimEventKind kind, int sourceId = 1) =>
            Events.Where(e => e.Kind == kind && e.SourceId == sourceId).Select(e => e.Tick).ToArray();

        /// <summary>Tick and amount of all HP this hero lost, a finishing blow included.</summary>
        public (int Tick, int Amount)[] LossesOf(HeroState hero) =>
            Events.Where(e => e.TargetId == hero.EntityId && (e.Kind == SimEventKind.Damage || e.Kind == SimEventKind.Executed))
                .Select(e => (e.Tick, e.Amount)).ToArray();
    }
}
