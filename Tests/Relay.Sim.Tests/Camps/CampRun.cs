using Relay.Sim;

namespace Relay.Sim.Tests.Camps
{
    /// <summary>Plays one camp tick by tick on open ground, in the order the rules ask for, and remembers what happened when.</summary>
    internal sealed class CampRun
    {
        public CampRun(CampKind kind, Vec2 home = default)
        {
            State = new CampState(kind, home);
            Place = home;
        }

        /// <summary>The next tick to play.</summary>
        public int Tick { get; private set; }

        public CampState State { get; private set; }

        /// <summary>Where the camp stands. A test may drag it.</summary>
        public Vec2 Place { get; set; }

        public CampWalk? Walk { get; private set; }
        public bool BlueSees { get; set; }
        public bool RedSees { get; set; }

        /// <summary>The same as for the camp unless a test says otherwise.</summary>
        public bool? BlueSeesHome { get; set; }
        public SortedDictionary<int, CampHero> Heroes { get; } = new();
        public List<(int Tick, CampEvent Event)> Log { get; } = new();

        public CampRun Put(int hero, int x, int y, bool alive = true)
        {
            Heroes[hero] = new CampHero(hero, new Vec2(x, y), alive);
            return this;
        }

        /// <summary>Plays up to that tick, not the tick itself.</summary>
        public CampRun Until(int tick)
        {
            while (Tick < tick) Step();
            return this;
        }

        public CampRun Step(params (int Hero, int Damage)[] hits)
        {
            var turn = State.Act(Tick, Place, Heroes.Values.ToArray(), new CampSight(BlueSees, BlueSeesHome ?? BlueSees), new CampSight(RedSees, RedSees));
            Take(turn);
            Walk = turn.Walk;
            if (turn.Events.Any(e => e.Kind == CampEventKind.Spawned)) Place = State.Home;
            if (Walk is CampWalk walk) Place = Toward(Place, walk.Goal, walk.MmPerSec / 30);
            foreach (var (hero, damage) in hits) Take(State.Hit(Tick, hero, damage, BlueSees, RedSees));
            Tick++;
            return this;
        }

        /// <summary>A hero blocked its attack on the tick that was just played.</summary>
        public CampRun Block()
        {
            State = State.Break(Tick - 1);
            return this;
        }

        private void Take(CampTurn turn)
        {
            State = turn.Next;
            foreach (var e in turn.Events) Log.Add((Tick, e));
        }

        private static Vec2 Toward(Vec2 from, Vec2 goal, int mm)
        {
            var way = goal - from;
            return way.LengthSquared <= (long)mm * mm ? goal : from + Direction.From(way).Offset(mm);
        }

        public (int Tick, CampEventKind Kind)[] Kinds => Log.Select(x => (x.Tick, x.Event.Kind)).ToArray();

        public int[] TicksOf(CampEventKind kind) => Log.Where(x => x.Event.Kind == kind).Select(x => x.Tick).ToArray();

        public CampEvent[] Of(CampEventKind kind) => Log.Where(x => x.Event.Kind == kind).Select(x => x.Event).ToArray();
    }
}
