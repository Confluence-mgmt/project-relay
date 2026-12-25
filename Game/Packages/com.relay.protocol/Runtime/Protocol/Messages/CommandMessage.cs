using System;
using System.Collections.Generic;
using System.Linq;
using Relay.Sim;

namespace Relay.Protocol
{
    /// <summary>
    /// A client's newest command, after the ones just before it in case their packets were lost.
    /// It says what the player wants and nothing else: no damage, no hit, no result, and no seat,
    /// because the server knows the seat from the connection. Make them with <see cref="CommandHistory"/>.
    /// </summary>
    public sealed class CommandMessage : Message
    {
        /// <summary>The newest and the two before it (SPEC section 21).</summary>
        public const int MaxCommands = 3;

        public CommandMessage(ulong matchId, IReadOnlyList<CommandIntent> commands)
        {
            MatchId = matchId;
            Commands = commands.ToArray();
        }

        public override MessageType Type => MessageType.Command;

        public ulong MatchId { get; }

        /// <summary>One to three, oldest first, with sequence numbers that go up by one.</summary>
        public IReadOnlyList<CommandIntent> Commands { get; }

        internal override MessageRefusal Check()
        {
            if (Commands.Count < 1 || Commands.Count > MaxCommands) return MessageRefusal.BadCount;
            for (int i = 0; i < Commands.Count; i++)
            {
                var refusal = Commands[i].Check();
                if (refusal != MessageRefusal.None) return refusal;
                if (i > 0 && Commands[i].Sequence - Commands[i - 1].Sequence != 1) return MessageRefusal.BadOrder;
            }
            return MessageRefusal.None;
        }

        internal override void Write(ref WireWriter writer)
        {
            writer.WriteU64(MatchId);
            writer.WriteU8((byte)Commands.Count);
            foreach (var command in Commands) command.Write(ref writer);
        }

        internal static MessageRefusal Read(ref WireReader reader, out Message? message)
        {
            message = null;
            ulong matchId = reader.ReadU64();
            int count = reader.ReadU8();
            if (count > MaxCommands) return MessageRefusal.BadCount;
            // A failed reader gives zeros, so this is safe. The codec refuses the whole message afterwards.
            var commands = new CommandIntent[count];
            for (int i = 0; i < count; i++) commands[i] = CommandIntent.Read(ref reader);
            message = new CommandMessage(matchId, commands);
            return MessageRefusal.None;
        }
    }

    /// <summary>
    /// A <see cref="Command"/> without the seat. Only values that no honest client sends are refused here.
    /// What a player can really do wrong, such as clicking just outside the map, gets through,
    /// so that stage 1 of the tick can refuse that one command by name instead of losing the packet.
    /// </summary>
    public readonly struct CommandIntent
    {
        /// <summary>
        /// The whole width of the map: the longest aim that can mean anything, also for casts, whose aim is the way from the hero to the cursor.
        /// A client must bring a point the player picked within these limits before sending.
        /// </summary>
        public const int MaxAimXMm = 2 * Crossroads.HalfWidthMm;

        /// <summary>The whole height of the map.</summary>
        public const int MaxAimYMm = 2 * Crossroads.HalfHeightMm;

        public CommandIntent(int sequence, int clientTick, Verb verb, int targetId, int aimXMm, int aimYMm)
        {
            Sequence = sequence;
            ClientTick = clientTick;
            Verb = verb;
            TargetId = targetId;
            AimXMm = aimXMm;
            AimYMm = aimYMm;
        }

        /// <summary>Counts up from 1 on each connection.</summary>
        public int Sequence { get; }

        /// <summary>For diagnosis only. No rule may use it.</summary>
        public int ClientTick { get; }

        public Verb Verb { get; }

        /// <summary><see cref="EntityIds.None"/> when the verb needs no target. For <see cref="Verb.PingLane"/> the number of the lane, for the shop that of the item or slot, for
        /// <see cref="Verb.HitBack"/> 1 or 0.</summary>
        public int TargetId { get; }

        public int AimXMm { get; }

        public int AimYMm { get; }

        /// <summary>For the simulation, with the seat this connection holds.</summary>
        public Command ToCommand(int seat) => new Command(seat, Sequence, ClientTick, Verb, TargetId, AimXMm, AimYMm);

        internal MessageRefusal Check()
        {
            if (Verb < Verb.Move || Verb > Verb.HitBack) return MessageRefusal.UnknownEnum;
            if (Verb == Verb.HitBack && TargetId != 0 && TargetId != 1) return MessageRefusal.OutOfRange;
            return Sequence >= 1 && ClientTick >= 0 && (ShopOrder.Is(Verb) ? TargetId >= 0 && TargetId <= byte.MaxValue : WireLimits.IsEntityOrNone(TargetId))
                && WireLimits.IsWithin(AimXMm, MaxAimXMm) && WireLimits.IsWithin(AimYMm, MaxAimYMm)
                ? MessageRefusal.None
                : MessageRefusal.OutOfRange;
        }

        internal void Write(ref WireWriter writer)
        {
            writer.WriteI32(Sequence);
            writer.WriteI32(ClientTick);
            writer.WriteU8((byte)Verb);
            writer.WriteI32(TargetId);
            writer.WriteI32(AimXMm);
            writer.WriteI32(AimYMm);
        }

        internal static CommandIntent Read(ref WireReader reader)
        {
            int sequence = reader.ReadI32();
            int clientTick = reader.ReadI32();
            var verb = (Verb)reader.ReadU8();
            int targetId = reader.ReadI32();
            int aimXMm = reader.ReadI32();
            int aimYMm = reader.ReadI32();
            return new CommandIntent(sequence, clientTick, verb, targetId, aimXMm, aimYMm);
        }
    }
}
