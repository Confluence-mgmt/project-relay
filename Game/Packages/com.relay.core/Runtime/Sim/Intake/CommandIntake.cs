using System;
using System.Collections.Generic;

namespace Relay.Sim
{
    /// <summary>Stage 1. Call it exactly once per tick, also when nothing arrived: each call lets the rate limit recover.</summary>
    public sealed class CommandIntake : ICommandIntake
    {
        // SPEC section 22: 60 per second at 30 ticks per second, with room for 90 at once.
        private const int RecoveredPerTick = 2;
        private const int BurstCapacity = 90;

        public void Accept(WorldState world, IReadOnlyList<StampedCommand> arrived, TickData tick)
        {
            // Everything is checked before the first change, so a caller's bug leaves the world as it was.
            var sorted = new List<StampedCommand>(arrived.Count);
            for (int i = 0; i < arrived.Count; i++)
            {
                var stamped = arrived[i];
                if (stamped.Command.Seat < 0 || stamped.Command.Seat >= world.Seats.Length)
                    throw new ArgumentException($"There is no seat {stamped.Command.Seat}.", nameof(arrived));
                if (stamped.AcceptedTick > world.Tick)
                    throw new ArgumentException($"A command for tick {stamped.AcceptedTick} came in on tick {world.Tick}.", nameof(arrived));
                sorted.Add(stamped);
            }
            sorted.Sort(Compare);

            for (int i = 0; i < world.Seats.Length; i++)
                world.Seats[i].CommandLoad = Math.Max(0, world.Seats[i].CommandLoad - RecoveredPerTick);

            for (int i = 0; i < sorted.Count; i++)
            {
                var command = sorted[i].Command;
                var seat = world.Seats[command.Seat];
                if (command.Sequence <= seat.LastSequence) continue;
                seat.LastSequence = command.Sequence;

                var reason = Refuse(world, seat, command, tick);
                if (reason.HasValue) tick.Rejections.Add(new CommandRejection(command.Seat, command.Sequence, reason.Value));
                else if (SmithOrderOf(command) is SmithOrderKind kind)
                {
                    tick.SmithOrders.Add(new SmithOrder(command.Seat, command.Sequence, kind));
                    tick.SmithCommands.Add(sorted[i]);
                }
                else if (ShopOrder.Is(command.Verb))
                {
                    tick.ShopOrders.Add(new ShopOrder(command.Seat, command.Sequence, command.Verb, command.TargetId));
                    tick.ShopCommands.Add(sorted[i]);
                }
                else if (command.Verb == Verb.Choose) tick.ChoiceCommands.Add(sorted[i]);
                else tick.Commands.Add(sorted[i]);
            }
        }

        /// <summary>Null for a command that is not for the Smith.</summary>
        private static SmithOrderKind? SmithOrderOf(Command command) => command.Verb switch
        {
            Verb.Claim => SmithOrderKind.Claim,
            Verb.LetGo => SmithOrderKind.LetGo,
            Verb.PingLane => command.TargetId == (int)SmithLane.Upper ? SmithOrderKind.PingUpper : SmithOrderKind.PingLower,
            _ => (SmithOrderKind?)null,
        };

        // Null when the command may be obeyed. Counts it against the rate limit, unless it is over it:
        // if dropped commands counted too, a seat that keeps sending too fast would be locked out completely.
        private static RejectReason? Refuse(WorldState world, SeatState seat, Command command, TickData tick)
        {
            if (seat.CommandLoad >= BurstCapacity) return RejectReason.RateLimited;
            seat.CommandLoad++;

            switch (command.Verb)
            {
                case Verb.Move:
                    return Crossroads.Contains(new Vec2(command.AimXMm, command.AimYMm)) ? (RejectReason?)null : RejectReason.AimOutsideMap;
                case Verb.AttackTarget:
                    if (!world.TryFind(command.TargetId, out UnitInfo target)) return RejectReason.MissingTarget;
                    Team team = world.Heroes[command.Seat].Team;
                    if (target.Team == team) return RejectReason.TargetIsAlly;
                    // The same answer as for nobody, or the answer itself would say that he is there.
                    return TeamSight.Sees(world, tick.Sight, team, target) ? (RejectReason?)null : RejectReason.MissingTarget;
                case Verb.Recall:
                case Verb.Claim:
                case Verb.LetGo:
                case Verb.Buy:
                case Verb.Sell:
                case Verb.UndoTrade:
                case Verb.BuyNext:
                    return tick.Field == null ? RejectReason.UnknownVerb : (RejectReason?)null; // a duel has no home to go to, no Smith and no shop
                case Verb.PingLane:
                    if (tick.Field == null) return RejectReason.UnknownVerb;
                    return command.TargetId == (int)SmithLane.Upper || command.TargetId == (int)SmithLane.Lower ? (RejectReason?)null : RejectReason.UnknownLane;
                case Verb.Choose:
                    if (tick.Field == null) return RejectReason.UnknownVerb;
                    return command.TargetId >= 1 && command.TargetId <= 4 ? (RejectReason?)null : RejectReason.UnknownChoice;
                case Verb.Stop:
                case Verb.Hold:
                case Verb.CastQ:
                case Verb.CastW:
                case Verb.CastE:
                case Verb.CastR:
                    return null;
                default:
                    return RejectReason.UnknownVerb;
            }
        }

        // Tick, seat, sequence. The other fields only matter when a client reuses a number for different commands:
        // List.Sort does not keep the arrival order of ties, so without them the winner would be left to chance.
        // ClientTick comes last, where it can no longer change what happens in the match.
        private static int Compare(StampedCommand a, StampedCommand b)
        {
            int order = a.AcceptedTick.CompareTo(b.AcceptedTick);
            if (order == 0) order = a.Command.Seat.CompareTo(b.Command.Seat);
            if (order == 0) order = a.Command.Sequence.CompareTo(b.Command.Sequence);
            if (order == 0) order = ((int)a.Command.Verb).CompareTo((int)b.Command.Verb);
            if (order == 0) order = a.Command.TargetId.CompareTo(b.Command.TargetId);
            if (order == 0) order = a.Command.AimXMm.CompareTo(b.Command.AimXMm);
            if (order == 0) order = a.Command.AimYMm.CompareTo(b.Command.AimYMm);
            if (order == 0) order = a.Command.ClientTick.CompareTo(b.Command.ClientTick);
            return order;
        }
    }
}
