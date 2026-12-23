namespace Relay.Sim.Tests.Loop
{
    /// <summary>
    /// Random commands for a whole match, made before it starts. It never looks at the match and draws from a stream
    /// of its own, so nothing the simulation does can change what arrives.
    /// </summary>
    internal static class CommandScript
    {
        private static readonly IReadOnlyList<StampedCommand> Nothing = new StampedCommand[0];

        /// <summary>
        /// What arrives on each tick. Mostly fights around the middle of the map, plus what bad clients and networks do:
        /// repeats, refused commands and floods.
        /// </summary>
        /// <param name="seats">The seats that send something.</param>
        public static List<IReadOnlyList<StampedCommand>> Random(ulong seed, int ticks, params int[] seats) =>
            Script(new RandomStream(seed, "test-commands"), ticks, seats, withCasts: false);

        /// <summary>The same kind of match, but closer together and with more commands. Almost half of them are casts, with every sort of aim.</summary>
        public static List<IReadOnlyList<StampedCommand>> RandomWithCasts(ulong seed, int ticks, params int[] seats) =>
            Script(new RandomStream(seed, "test-casts"), ticks, seats, withCasts: true);

        private static List<IReadOnlyList<StampedCommand>> Script(RandomStream random, int ticks, int[] seats, bool withCasts)
        {
            var sequence = new int[WorldState.SeatCount];
            var last = new StampedCommand?[WorldState.SeatCount];
            var script = new List<IReadOnlyList<StampedCommand>>(ticks);
            for (int tick = 0; tick < ticks; tick++)
            {
                var arrived = new List<StampedCommand>();
                foreach (int seat in seats)
                {
                    // A client sends its last command again and again, in case it was lost.
                    if (last[seat] is StampedCommand old && random.Next(4) == 0) arrived.Add(old);

                    int count = random.Next(3_000) == 0 ? 120 : random.Next(withCasts ? 10 : 25) == 0 ? 1 + random.Next(2) : 0;
                    for (int i = 0; i < count; i++)
                    {
                        // Sometimes stamped a tick earlier than it is read.
                        var stamped = new StampedCommand(Math.Max(0, tick - random.Next(2)), Draw(random, seat, ++sequence[seat], tick, withCasts));
                        arrived.Add(stamped);
                        last[seat] = stamped;
                    }
                }
                script.Add(arrived);
            }
            return script;
        }

        /// <summary>No commands at all, for this many ticks.</summary>
        public static IEnumerable<IReadOnlyList<StampedCommand>> Silence(int ticks) => Enumerable.Repeat(Nothing, ticks);

        /// <summary>The same script with east and west swapped, and the teams with them.</summary>
        public static List<IReadOnlyList<StampedCommand>> Mirrored(IEnumerable<IReadOnlyList<StampedCommand>> script) =>
            script.Select(arrived => (IReadOnlyList<StampedCommand>)arrived.Select(Mirrored).ToList()).ToList();

        public static int MirroredSeat(int seat) => (seat + 3) % WorldState.SeatCount;

        /// <summary>Ids that belong to nobody stay as they are.</summary>
        public static int MirroredId(int entityId) =>
            entityId >= 1 && entityId <= WorldState.SeatCount ? MirroredSeat(entityId - 1) + 1 : entityId;

        private static StampedCommand Mirrored(StampedCommand stamped)
        {
            var c = stamped.Command;
            return new StampedCommand(stamped.AcceptedTick,
                new Command(MirroredSeat(c.Seat), c.Sequence, c.ClientTick, c.Verb, MirroredId(c.TargetId), -c.AimXMm, c.AimYMm));
        }

        private static Command Draw(RandomStream random, int seat, int sequence, int tick, bool withCasts)
        {
            if (withCasts && random.Next(100) < 45)
            {
                var button = (Verb)((int)Verb.CastQ + random.Next(AbilitySlots.Count));
                int size = random.Next(20) == 0 ? 0 : random.Next(20) == 0 ? int.MaxValue : 6_000;
                return new Command(seat, sequence, tick, button, EntityIds.None, Aim(size), Aim(size));
            }
            int kind = random.Next(100);
            int reach = withCasts ? 3_000 : 8_000;
            if (kind < 35) return Move(random.Next(2 * reach + 1) - reach, random.Next(2 * reach + 1) - reach);
            if (kind < 45) return Move(random.Next(2 * reach + 1) - reach, random.Next(2 * reach + 1) - reach, Verb.AttackMove);
            if (kind < 87) return Of(Verb.AttackTarget, seat < 3 ? 4 + random.Next(3) : 1 + random.Next(3));
            if (kind < 88) return Of(Verb.HitBack, random.Next(4) == 0 ? 0 : 1);
            if (kind < 91) return Of(Verb.Stop);
            if (kind < 94) return Of(Verb.Hold);
            if (kind < 96) return Of(Verb.AttackTarget, seat < 3 ? 1 + random.Next(3) : 4 + random.Next(3)); // an ally
            if (kind < 98) return Of(Verb.AttackTarget, 99);
            if (kind < 99) return Move(random.Next(2) == 0 ? int.MaxValue : -72_001, 0);
            return Of((Verb)77);

            int Aim(int size) => size == 6_000 ? random.Next(12_001) - 6_000 : random.Next(2) == 0 ? size : -size;
            Command Move(int x, int y, Verb verb = Verb.Move) => new Command(seat, sequence, tick, verb, EntityIds.None, x, y);
            Command Of(Verb verb, int target = EntityIds.None) => new Command(seat, sequence, tick, verb, target, 0, 0);
        }
    }
}
