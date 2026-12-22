using System.Buffers.Binary;
using System.Collections;
using System.Reflection;
using Relay.Protocol;
using Relay.Sim;

namespace Relay.Protocol.Tests.Messages
{
    /// <summary>SPEC sections 21 and 39: the wire contract, and refusing everything that breaks it.</summary>
    public class MessageTests
    {
        private const int HeaderBytes = 4;
        private const ulong Match = 0xFEDCBA9876543210;

        // Every field has its own value, so two swapped fields show up.
        private static JoinMessage Join() => new JoinMessage(0xF0000001, 0xA1A2A3A4A5A6A7A8, Match, new byte[] { 9, 8, 7 });

        private static CommandMessage Commands() => new CommandMessage(Match, new[]
        {
            new CommandIntent(41, 97, Verb.Move, 0, -71_999, 39_998),
            new CommandIntent(42, 98, Verb.AttackTarget, 5, 0, 0),
            new CommandIntent(43, 99, Verb.Hold, 0, 11, -12),
        });

        private static HeroSnapshot Hero(int id, WindupSnapshot? windup = null) => new HeroSnapshot(
            id, id <= 3 ? Team.Blue : Team.Red, new Vec2(-1000 * id, 100 + id), Direction.From(new Vec2(-3, id)), 100 * id, 1200 + id, windup);

        private static HeroSnapshot[] SixHeroes() =>
            Enumerable.Range(1, 6).Select(id => Hero(id, id == 4 ? null : new WindupSnapshot(70 + id, 7 - id, 590 + id, 600 + id))).ToArray();

        private static SnapshotMessage Snapshot() => new SnapshotMessage(600, 43, SixHeroes());

        private static CombatEventMessage CombatEvent() =>
            new CombatEventMessage(601, 31, 17, 2, 5, SimEventKind.Damage, 100, SimEventFlags.Lethal);

        private static FinishMessage Finish() => new FinishMessage(Match, MatchOutcome.RedWins, FinishReason.HeroDefeated, 900, 3);

        private static Message[] One_of_each() => new Message[] { Join(), Commands(), Snapshot(), CombatEvent(), Finish() };

        private static MessageSender SenderOf(Message message) =>
            message is JoinMessage || message is CommandMessage ? MessageSender.Client : MessageSender.Server;

        private static byte[] Encode(Message message)
        {
            var buffer = new byte[MessageCodec.MaxMessageBytes];
            Assert.Equal(MessageRefusal.None, MessageCodec.Encode(message, buffer, out int length));
            return buffer.AsSpan(0, length).ToArray();
        }

        private static MessageRefusal Decode(byte[] bytes, MessageSender sender, out Message? message)
        {
            var refusal = MessageCodec.Decode(bytes, sender, out message);
            Assert.Equal(refusal == MessageRefusal.None, message != null);
            return refusal;
        }

        // All public properties and fields, all the way down. A field the codec forgets cannot hide from this.
        private static string Dump(object? value)
        {
            switch (value)
            {
                case null: return "null";
                case ReadOnlyMemory<byte> bytes: return Convert.ToHexString(bytes.Span);
                case IEnumerable list: return "[" + string.Join(", ", list.Cast<object>().Select(Dump)) + "]";
            }
            var type = value.GetType();
            if (type.IsPrimitive || type.IsEnum) return value.ToString()!;
            var properties = type.GetProperties(BindingFlags.Public | BindingFlags.Instance).Select(p => $"{p.Name}={Dump(p.GetValue(value))}");
            var fields = type.GetFields(BindingFlags.Public | BindingFlags.Instance).Select(f => $"{f.Name}={Dump(f.GetValue(value))}");
            return type.Name + "{" + string.Join(", ", properties.Concat(fields)) + "}";
        }

        private static void AssertRoundTrip(Message sent)
        {
            var refusal = Decode(Encode(sent), SenderOf(sent), out var received);
            Assert.True(refusal == MessageRefusal.None, $"{refusal}: {Dump(sent)}");
            Assert.Equal(sent.GetType(), received!.GetType());
            Assert.Equal(Dump(sent), Dump(received));
        }

        [Fact]
        public void Round_trip()
        {
            Assert.Equal(Enum.GetValues<MessageType>(), One_of_each().Select(m => m.Type));
            foreach (var message in One_of_each()) AssertRoundTrip(message);

            // The edges of what is allowed.
            AssertRoundTrip(new JoinMessage(uint.MaxValue, ulong.MaxValue, 0, default));
            AssertRoundTrip(new JoinMessage(0, 0, ulong.MaxValue, new byte[JoinMessage.MaxTokenBytes]));
            AssertRoundTrip(new CommandMessage(Match, new[]
            {
                new CommandIntent(int.MaxValue - 1, int.MaxValue, Verb.Stop, 6, CommandIntent.MaxAimXMm, -CommandIntent.MaxAimYMm),
                new CommandIntent(int.MaxValue, 0, Verb.Move, 0, -CommandIntent.MaxAimXMm, CommandIntent.MaxAimYMm),
            }));
            AssertRoundTrip(new CombatEventMessage(0, 1, 1, 1, 6, SimEventKind.Miss, 0, SimEventFlags.None));
            AssertRoundTrip(new FinishMessage(Match, MatchOutcome.Void, FinishReason.ServerFault, 0, 1));

            // Straight from the simulation, which is where the server gets them.
            var world = new WorldState(7, Enumerable.Repeat(HeroDef.Jinwoo, 6).ToArray()) { Tick = 50 };
            world.Seats[4].LastSequence = 12;
            world.Heroes[1].Hp = 0;
            world.Heroes[4].Windup = new AttackWindup(world.TakeCastId(), 3, 48);
            var snapshot = SnapshotMessage.From(world, 4);
            AssertRoundTrip(snapshot);
            Assert.Equal(50, snapshot.Tick);
            Assert.Equal(12, snapshot.LastSequence);
            for (int i = 0; i < 6; i++)
            {
                var (hero, sent) = (world.Heroes[i], snapshot.Heroes[i]);
                Assert.Equal((hero.EntityId, hero.Team, hero.Position, hero.Hp, 1200), (sent.EntityId, sent.Team, sent.Position, sent.Hp, sent.MaxHp));
                Assert.Equal(new Vec2(hero.Facing.X, hero.Facing.Y), sent.Facing);
            }
            Assert.Null(snapshot.Heroes[0].Windup);
            Assert.Equal("WindupSnapshot{CastId=1, TargetId=3, StartTick=48, ReleaseTick=54}", Dump(snapshot.Heroes[4].Windup));

            var tick = new TickData();
            tick.AddEvent(world, SimEventKind.Damage, 1, 5, 3, 100, SimEventFlags.Lethal);
            var combat = CombatEventMessage.From(tick.Events[0]);
            AssertRoundTrip(combat);
            Assert.Equal("CombatEventMessage{Type=CombatEvent, Tick=50, Number=1, CastId=1, SourceId=5, TargetId=3, Kind=Damage, Amount=100, Flags=Lethal}", Dump(combat));
        }

        [Fact]
        public void Known_bytes()
        {
            byte[] expected =
            {
                1, 2, 30, 0,                                    // version, Command, payload length
                0x10, 0x32, 0x54, 0x76, 0x98, 0xBA, 0xDC, 0xFE, // match
                1,                                              // one command
                1, 0, 0, 0, 2, 0, 0, 0, 1, 0, 0, 0, 0,          // sequence, client tick, Move, no target
                0xFF, 0xFF, 0xFF, 0xFF, 5, 0, 0, 0,             // aim -1, 5
            };
            Assert.Equal(expected, Encode(new CommandMessage(Match, new[] { new CommandIntent(1, 2, Verb.Move, 0, -1, 5) })));
        }

        private static void AssertRefused(MessageRefusal reason, byte[] bytes, MessageSender sender) =>
            Assert.Equal(reason, Decode(bytes, sender, out _));

        // Changes the bytes of a good message at an offset inside the payload.
        private static void AssertPatchRefused(MessageRefusal reason, Message good, int payloadOffset, params byte[] patch)
        {
            var bytes = Encode(good);
            patch.CopyTo(bytes, HeaderBytes + payloadOffset);
            AssertRefused(reason, bytes, SenderOf(good));
        }

        private static byte[] I32(int value)
        {
            var bytes = new byte[4];
            BinaryPrimitives.WriteInt32LittleEndian(bytes, value);
            return bytes;
        }

        // The sender runs the same check, so a bad value never leaves either.
        private static void AssertNotSent(MessageRefusal reason, Message bad)
        {
            Assert.Equal(reason, MessageCodec.Encode(bad, new byte[MessageCodec.MaxMessageBytes], out int length));
            Assert.Equal(0, length);
        }

        [Fact]
        public void Refusals_name_a_reason()
        {
            foreach (var message in One_of_each())
            {
                var good = Encode(message);
                var sender = SenderOf(message);
                var other = sender == MessageSender.Client ? MessageSender.Server : MessageSender.Client;

                foreach (byte version in new byte[] { 0, 2, 255 })
                {
                    AssertRefused(MessageRefusal.WrongVersion, good.Select((b, i) => i == 0 ? version : b).ToArray(), sender);
                    // Another version may be laid out differently, so nothing after its first byte counts.
                    AssertRefused(MessageRefusal.WrongVersion, new[] { version }, sender);
                }
                foreach (byte type in new byte[] { 0, 6, 255 })
                    AssertRefused(MessageRefusal.UnknownType, good.Select((b, i) => i == 1 ? type : b).ToArray(), sender);
                AssertRefused(MessageRefusal.WrongSender, good, other);

                // Cut short anywhere, with the old length and with a length that matches the cut. Then one byte too many.
                for (int length = 0; length < good.Length; length++)
                {
                    var cut = good.AsSpan(0, length).ToArray();
                    AssertRefused(MessageRefusal.BadLength, cut, sender);
                    if (length < HeaderBytes) continue;
                    BinaryPrimitives.WriteUInt16LittleEndian(cut.AsSpan(2), (ushort)(length - HeaderBytes));
                    AssertRefused(MessageRefusal.BadLength, cut, sender);
                }
                var longer = good.Append((byte)0).ToArray();
                AssertRefused(MessageRefusal.BadLength, longer, sender);
                BinaryPrimitives.WriteUInt16LittleEndian(longer.AsSpan(2), (ushort)(longer.Length - HeaderBytes));
                AssertRefused(MessageRefusal.BadLength, longer, sender);

                Assert.Equal(MessageRefusal.BufferTooSmall, MessageCodec.Encode(message, new byte[good.Length - 1], out int none));
                Assert.Equal(0, none);
            }
            AssertRefused(MessageRefusal.BadLength, new byte[] { 1, 1, 0xFF, 0xFF }, MessageSender.Client);
            var oversized = new byte[MessageCodec.MaxMessageBytes + 1];
            Encode(Join()).CopyTo(oversized, 0);
            AssertRefused(MessageRefusal.BadLength, oversized, MessageSender.Client);

            // Join: build 0, rules 4, match 12, token length 20.
            AssertPatchRefused(MessageRefusal.BadLength, Join(), 20, 4, 0);
            var fullToken = new JoinMessage(1, 2, 3, new byte[JoinMessage.MaxTokenBytes]);
            var tooLongToken = Encode(fullToken).Append((byte)0).ToArray();
            BinaryPrimitives.WriteUInt16LittleEndian(tooLongToken.AsSpan(2), (ushort)(tooLongToken.Length - HeaderBytes));
            BinaryPrimitives.WriteUInt16LittleEndian(tooLongToken.AsSpan(HeaderBytes + 20), JoinMessage.MaxTokenBytes + 1);
            AssertRefused(MessageRefusal.BadLength, tooLongToken, MessageSender.Client);
            AssertNotSent(MessageRefusal.BadLength, new JoinMessage(1, 2, 3, new byte[JoinMessage.MaxTokenBytes + 1]));

            // Command: match 0, count 8, then 21 bytes each: sequence 0, client tick 4, verb 8, target 9, aim 13 and 17.
            AssertPatchRefused(MessageRefusal.BadCount, Commands(), 8, 4);
            AssertPatchRefused(MessageRefusal.BadCount, Commands(), 8, 255);
            AssertPatchRefused(MessageRefusal.BadLength, Commands(), 8, 2);
            AssertNotSent(MessageRefusal.BadCount, new CommandMessage(Match, Array.Empty<CommandIntent>()));
            AssertRefused(MessageRefusal.BadCount, new byte[] { 1, 2, 9, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0 }, MessageSender.Client);
            for (int first = 9; first < 9 + 3 * 21; first += 21)
            {
                AssertPatchRefused(MessageRefusal.OutOfRange, Commands(), first, I32(0));
                AssertPatchRefused(MessageRefusal.OutOfRange, Commands(), first, I32(-1));
                AssertPatchRefused(MessageRefusal.OutOfRange, Commands(), first + 4, I32(-1));
                foreach (byte verb in new byte[] { 0, 5, 255 }) AssertPatchRefused(MessageRefusal.UnknownEnum, Commands(), first + 8, verb);
                foreach (int target in new[] { -1, 7, int.MinValue, int.MaxValue })
                    AssertPatchRefused(MessageRefusal.OutOfRange, Commands(), first + 9, I32(target));
                foreach (int aim in new[] { CommandIntent.MaxAimXMm + 1, -CommandIntent.MaxAimXMm - 1, int.MinValue, int.MaxValue })
                    AssertPatchRefused(MessageRefusal.OutOfRange, Commands(), first + 13, I32(aim));
                foreach (int aim in new[] { CommandIntent.MaxAimYMm + 1, -CommandIntent.MaxAimYMm - 1, int.MinValue, int.MaxValue })
                    AssertPatchRefused(MessageRefusal.OutOfRange, Commands(), first + 17, I32(aim));
            }
            foreach (int second in new[] { 41, 40, 43, 1, int.MaxValue })
                AssertPatchRefused(MessageRefusal.BadOrder, Commands(), 9 + 21, I32(second));

            // Snapshot: tick 0, last sequence 4, count 8, then hero 1 at 9: id 0, team 4, position 5, facing 13,
            // HP 21, max HP 25, windup flag 29, cast 30, target 34, start 38, release 42.
            AssertPatchRefused(MessageRefusal.OutOfRange, Snapshot(), 0, I32(-1));
            AssertPatchRefused(MessageRefusal.OutOfRange, Snapshot(), 4, I32(-1));
            AssertPatchRefused(MessageRefusal.BadCount, Snapshot(), 8, 7);
            AssertNotSent(MessageRefusal.BadCount, new SnapshotMessage(600, 43, SixHeroes().Take(5).ToArray()));
            AssertNotSent(MessageRefusal.BadCount, new SnapshotMessage(600, 43, SixHeroes().Append(Hero(7)).ToArray()));
            const int hero = 9;
            foreach (int id in new[] { 0, -1, 2, 7 }) AssertPatchRefused(MessageRefusal.BadOrder, Snapshot(), hero, I32(id));
            AssertPatchRefused(MessageRefusal.UnknownEnum, Snapshot(), hero + 4, 2);
            foreach (int x in new[] { Crossroads.HalfWidthMm + 1, int.MinValue, int.MaxValue })
                AssertPatchRefused(MessageRefusal.OutOfRange, Snapshot(), hero + 5, I32(x));
            foreach (int y in new[] { -Crossroads.HalfHeightMm - 1, int.MinValue, int.MaxValue })
                AssertPatchRefused(MessageRefusal.OutOfRange, Snapshot(), hero + 9, I32(y));
            foreach (var (x, y) in new[] { (0, 0), (Direction.Scale, 9_000), (999_990, 0), (int.MinValue, int.MinValue), (int.MaxValue, 0) })
                AssertPatchRefused(MessageRefusal.OutOfRange, Snapshot(), hero + 13, I32(x).Concat(I32(y)).ToArray());
            foreach (int hp in new[] { -1, 1202, int.MaxValue }) AssertPatchRefused(MessageRefusal.OutOfRange, Snapshot(), hero + 21, I32(hp));
            foreach (int max in new[] { 99, 0, -1 }) AssertPatchRefused(MessageRefusal.OutOfRange, Snapshot(), hero + 25, I32(max));
            AssertPatchRefused(MessageRefusal.UnknownEnum, Snapshot(), hero + 29, 2);
            AssertPatchRefused(MessageRefusal.OutOfRange, Snapshot(), hero + 30, I32(0));
            foreach (int target in new[] { 0, 7, -1 }) AssertPatchRefused(MessageRefusal.OutOfRange, Snapshot(), hero + 34, I32(target));
            foreach (int start in new[] { -1, 601 }) AssertPatchRefused(MessageRefusal.OutOfRange, Snapshot(), hero + 38, I32(start));
            foreach (int release in new[] { -1, 590 }) AssertPatchRefused(MessageRefusal.OutOfRange, Snapshot(), hero + 42, I32(release));

            // CombatEvent: tick 0, number 4, cast 8, source 12, target 16, kind 20, amount 21, flags 25.
            AssertPatchRefused(MessageRefusal.OutOfRange, CombatEvent(), 0, I32(-1));
            AssertPatchRefused(MessageRefusal.OutOfRange, CombatEvent(), 4, I32(0));
            AssertPatchRefused(MessageRefusal.OutOfRange, CombatEvent(), 8, I32(0));
            foreach (int id in new[] { 0, 7, -1 })
            {
                AssertPatchRefused(MessageRefusal.OutOfRange, CombatEvent(), 12, I32(id));
                AssertPatchRefused(MessageRefusal.OutOfRange, CombatEvent(), 16, I32(id));
            }
            foreach (byte kind in new byte[] { 0, 5, 255 }) AssertPatchRefused(MessageRefusal.UnknownEnum, CombatEvent(), 20, kind);
            AssertPatchRefused(MessageRefusal.Contradiction, CombatEvent(), 20, (byte)SimEventKind.Miss);
            foreach (int amount in new[] { 0, -1 }) AssertPatchRefused(MessageRefusal.OutOfRange, CombatEvent(), 21, I32(amount));
            AssertPatchRefused(MessageRefusal.UnknownEnum, CombatEvent(), 25, 2);
            AssertNotSent(MessageRefusal.Contradiction, new CombatEventMessage(1, 1, 1, 1, 4, SimEventKind.AttackStarted, 0, SimEventFlags.Lethal));

            // Finish: match 0, outcome 8, reason 9, tick 10, results version 14.
            foreach (byte value in new byte[] { 0, 5, 255 })
            {
                AssertPatchRefused(MessageRefusal.UnknownEnum, Finish(), 8, value);
                AssertPatchRefused(MessageRefusal.UnknownEnum, Finish(), 9, value);
            }
            AssertPatchRefused(MessageRefusal.OutOfRange, Finish(), 10, I32(-1));
            AssertPatchRefused(MessageRefusal.OutOfRange, Finish(), 14, I32(0));
            AssertPatchRefused(MessageRefusal.Contradiction, Finish(), 8, (byte)MatchOutcome.Void);
            AssertPatchRefused(MessageRefusal.Contradiction, Finish(), 9, (byte)FinishReason.Abandoned);

            // A value too big for its byte must be refused, not cut down to a legal one.
            AssertNotSent(MessageRefusal.UnknownEnum, new CommandMessage(Match, new[] { new CommandIntent(1, 0, (Verb)257, 0, 0, 0) }));
        }

        [Fact]
        public void Commands_repeat_the_last_two()
        {
            var history = new CommandHistory(Match);
            var packets = new List<CommandMessage>();
            for (int i = 1; i <= 6; i++) packets.Add(history.Add(100 + i, i % 2 == 0 ? Verb.Stop : Verb.Move, 0, i, -i));

            for (int newest = 1; newest <= 6; newest++)
            {
                Assert.Equal(MessageRefusal.None, Decode(Encode(packets[newest - 1]), MessageSender.Client, out var message));
                var received = Assert.IsType<CommandMessage>(message);
                Assert.Equal(Match, received.MatchId);
                // Oldest first, so a receiver can take them in order.
                Assert.Equal(Enumerable.Range(1, newest).TakeLast(3), received.Commands.Select(c => c.Sequence));
                foreach (var c in received.Commands)
                    Assert.Equal((100 + c.Sequence, c.Sequence % 2 == 0 ? Verb.Stop : Verb.Move, c.Sequence, -c.Sequence), (c.ClientTick, c.Verb, c.AimXMm, c.AimYMm));
            }
        }

        [Fact]
        public void Six_heroes_fit_one_packet()
        {
            Assert.Equal(1100, ChannelLimits.MaxUnreliableBytes);
            // Fields have fixed widths, so a hero is largest when an attack is winding up.
            var heroes = Enumerable.Range(1, 6).Select(id => Hero(id, new WindupSnapshot(int.MaxValue, 6, 1, int.MaxValue))).ToArray();
            int length = Encode(new SnapshotMessage(int.MaxValue, int.MaxValue, heroes)).Length;
            Assert.InRange(length, 6 * 40, ChannelLimits.MaxUnreliableBytes);
        }

        [Fact]
        public void Clients_send_intent_only()
        {
            var fromClients = One_of_each().Where(m => MessageCodec.Decode(Encode(m), MessageSender.Client, out _) == MessageRefusal.None).ToArray();
            Assert.Equal(new[] { typeof(JoinMessage), typeof(CommandMessage) }, fromClients.Select(m => m.GetType()));

            // The whole list. A new field has to be added here, by someone who has read must-hold 3.
            string[] Names(Type type) => type.GetProperties().Select(p => p.Name).Concat(type.GetFields().Where(f => !f.IsLiteral).Select(f => f.Name)).Order().ToArray();
            Assert.Equal(new[] { "Build", "MatchId", "RulesHash", "Token", "Type" }, Names(typeof(JoinMessage)));
            Assert.Equal(new[] { "Commands", "MatchId", "Type" }, Names(typeof(CommandMessage)));
            Assert.Equal(new[] { "AimXMm", "AimYMm", "ClientTick", "Sequence", "TargetId", "Verb" }, Names(typeof(CommandIntent)));

            // And no bytes on the wire beyond those fields.
            Assert.Equal(HeaderBytes + 4 + 8 + 8 + 2 + 3, Encode(Join()).Length);
            Assert.Equal(HeaderBytes + 8 + 1 + 3 * (4 + 4 + 1 + 4 + 4 + 4), Encode(Commands()).Length);

            // The server adds the seat it knows.
            var command = Commands().Commands[1].ToCommand(2);
            Assert.Equal("Command{Seat=2, Sequence=42, ClientTick=98, Verb=AttackTarget, TargetId=5, AimXMm=0, AimYMm=0}", Dump(command));
        }

        [Fact]
        public void Random_packets_never_throw()
        {
            var random = new Random(2108);
            var good = One_of_each().Select(Encode).ToArray();
            var buffer = new byte[MessageCodec.MaxMessageBytes];
            var seen = new Dictionary<MessageRefusal, int>();
            for (int i = 0; i < 100_000; i++)
            {
                byte[] input;
                if (i % 4 == 0)
                {
                    input = new byte[random.Next(0, 1200)];
                    random.NextBytes(input);
                }
                else
                {
                    // Nearly good packets get past the header, where the interesting mistakes would be.
                    input = (byte[])good[random.Next(good.Length)].Clone();
                    for (int changes = random.Next(1, 4); changes > 0; changes--)
                        input[random.Next(i % 4 == 1 ? 0 : HeaderBytes, input.Length)] = (byte)(random.Next(2) == 0 ? random.Next(256) : random.Next(8));
                }

                foreach (var sender in new[] { MessageSender.Client, MessageSender.Server })
                {
                    var refusal = Decode(input, sender, out var message);
                    seen[refusal] = seen.GetValueOrDefault(refusal) + 1;
                    if (message == null) continue;
                    // Whatever is accepted has exactly one way to be written.
                    Assert.Equal(MessageRefusal.None, MessageCodec.Encode(message, buffer, out int length));
                    Assert.True(input.AsSpan().SequenceEqual(buffer.AsSpan(0, length)));
                }
            }
            // Every refusal a decoder can give must have come up, and plenty of accepted packets, or this proves little.
            var missing = Enum.GetValues<MessageRefusal>().Except(seen.Keys).ToArray();
            Assert.Equal(new[] { MessageRefusal.BufferTooSmall }, missing);
            Assert.True(seen[MessageRefusal.None] > 10_000, $"accepted {seen[MessageRefusal.None]}");
        }
    }
}
