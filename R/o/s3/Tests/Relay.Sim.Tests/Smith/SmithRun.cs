using Relay.Sim;

namespace Relay.Sim.Tests.Smith
{
    /// <summary>Plays the Smith tick by tick, in the order the rules ask for, and remembers what happened when.</summary>
    internal sealed class SmithRun
    {
        public SmithRun(int tick = 0) => Tick = tick;

        /// <summary>The next tick to play.</summary>
        public int Tick { get; private set; }

        public SmithState State { get; private set; }
        public List<(int Tick, SmithEvent Event)> Log { get; } = new();
        public RoadsLeft Blue { get; set; }
        public RoadsLeft Red { get; set; }

        /// <summary>Plays up to that tick, not the tick itself, with the same heroes all the time.</summary>
        public SmithRun Until(int tick, params SmithHero[] heroes)
        {
            while (Tick < tick) Step(heroes);
            return this;
        }

        public SmithRun Step(params SmithHero[] heroes) => Step(null, heroes);

        public SmithRun Step((int Hero, Vec2 Place, Direction Aim)? block, params SmithHero[] heroes)
        {
            Take(State.Strike(Tick, heroes));
            if (block is var (hero, place, aim)) Take(State.Block(Tick, hero, place, aim));
            Take(State.Claim(Tick, heroes, Blue, Red));
            Tick++;
            return this;
        }

        public void Take(SmithTurn turn)
        {
            State = turn.Next;
            foreach (var e in turn.Events) Log.Add((Tick, e));
        }

        public (int Tick, SmithEventKind Kind)[] Kinds => Log.Select(x => (x.Tick, x.Event.Kind)).ToArray();

        public (int Tick, SmithEvent Event)[] Of(SmithEventKind kind) => Log.Where(x => x.Event.Kind == kind).ToArray();
    }
}
