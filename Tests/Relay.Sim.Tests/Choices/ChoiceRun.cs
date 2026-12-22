using Relay.Sim;

namespace Relay.Sim.Tests.Choices
{
    /// <summary>Plays the choices tick by tick, in the order the rules ask for, and remembers what happened when.</summary>
    internal sealed class ChoiceRun
    {
        public ChoiceRun(int tick = 0) => Tick = tick;

        /// <summary>The next tick to play.</summary>
        public int Tick { get; private set; }

        public ChoiceState State { get; private set; }
        public List<(int Tick, ChoiceEvent Event)> Log { get; } = new();

        /// <summary>Seats that are in a cast on the ticks to come, until a test takes them out.</summary>
        public HashSet<int> Casting { get; } = new();

        /// <summary>Plays up to that tick, not the tick itself, without a pick.</summary>
        public ChoiceRun Until(int tick)
        {
            while (Tick < tick) Step();
            return this;
        }

        /// <summary>Plays one tick with these picks in this order, and gives back the answer to each.</summary>
        public ChoiceRefusal[] Step(params (int Seat, ChoiceNode Node)[] picks)
        {
            Take(State.Advance(Tick));
            var answers = picks.Select(p => Take(State.Pick(Tick, p.Seat, p.Node))).ToArray();
            for (int seat = 0; seat < ChoiceState.SeatCount; seat++) Take(State.Apply(seat, Casting.Contains(seat)));
            Tick++;
            return answers;
        }

        private ChoiceRefusal Take(ChoiceTurn turn)
        {
            State = turn.Next;
            foreach (var e in turn.Events) Log.Add((Tick, e));
            return turn.Refusal;
        }

        public (int Tick, int Seat, ChoiceNode? Node)[] Of(ChoiceEventKind kind) =>
            Log.Where(x => x.Event.Kind == kind).Select(x => (x.Tick, x.Event.Seat, x.Event.Node)).ToArray();
    }
}
