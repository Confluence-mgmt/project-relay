using System.Buffers.Binary;
using System.Collections;
using System.Reflection;
using System.Text.RegularExpressions;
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
        private static JoinMessage Join() => new JoinMessage(0xF0000001, 0xA1A2A3A4A5A6A7A8, Match, new byte[] { 9, 8, 7 }, "Jo");

        private static CommandMessage Commands() => new CommandMessage(Match, new[]
        {
            new CommandIntent(41, 97, Verb.Move, 0, -71_999, 39_998),
            new CommandIntent(42, 98, Verb.AttackTarget, 5, 0, 0),
            new CommandIntent(43, 99, Verb.Hold, 0, 11, -12),
        });

        private static HeroSnapshot Hero(int id, WindupSnapshot? windup = null) => new HeroSnapshot(
            id, id <= 3 ? Team.Blue : Team.Red, new Vec2(-1000 * id, 100 + id), Direction.From(new Vec2(-3, id)), 100 * id, 1200 + id, windup, isBlocking: id == 4);

        private static HeroSnapshot[] SixHeroes() =>
            Enumerable.Range(1, 6).Select(id => Hero(id, id == 4 ? null : new WindupSnapshot(70 + id, 7 - id, 590 + id, 600 + id))).ToArray();

        // Everything a hero can have at once, so that every optional part is on the wire.
        private static HeroState Busy()
        {
            var world = new WorldState(7, Enumerable.Repeat(JinwooKit.Hero, 6).ToArray()) { Tick = 600 };
            var hero = world.Heroes[1];
            hero.Order = OrderKind.Move;
            hero.MoveGoal = new Vec2(-5_001, 6_002);
            hero.MoveRemainder = new Vec2(-29, 28);
            hero.AttackReadyTick = 611;
            for (int slot = 0; slot < 4; slot++) hero.Abilities[slot] = new AbilityState(slot % 2, 700 + slot, 800 + slot);
            hero.Shields = new[] { new Shield(61, 620), new Shield(62, 621) };
            hero.Statuses = new[] { new Status(StatusKind.Slow, 5, 2_500, 630), new Status(StatusKind.Root, 6, 0, 631) };
            hero.Guard = new GuardWindow(603, Direction.From(new Vec2(1, 2)));
            hero.DamageBuff = new DamageBuff(4_000, 640);
            hero.Cast = new ActiveCast(99, AbilitySlot.E, 598, Direction.From(new Vec2(3, 4)), dashStopped: true);
            hero.Mark = new HeroMark(5, 77, 650);
            hero.Trail = new LeapTrail(4, new Vec2(1, -2), new Vec2(3, -4), new Vec2(5, -6), 660);
            return hero;
        }

        private static OwnSnapshot Own() => OwnSnapshot.From(Busy(), 17, EntityIds.None);

        private static SnapshotMessage Snapshot() => new SnapshotMessage(600, 43, SixHeroes(), Own());

        // Hero 2 lost HP, heroes 3 and 5 are out of sight, and the rest is as before.
        private static SnapshotMessage Later()
        {
            var heroes = SixHeroes().Where(h => h.EntityId != 3 && h.EntityId != 5).ToArray();
            heroes[1] = new HeroSnapshot(2, Team.Blue, heroes[1].Position, Direction.From(new Vec2(-3, 2)), 1, 1202, null);
            return new SnapshotMessage(602, 44, heroes, Own());
        }

        private static CombatEventMessage CombatEvent() =>
            new CombatEventMessage(601, 31, 17, 2, 5, SimEventKind.Damage, 100, SimEventFlags.Lethal);

        private static FinishMessage Finish() => new FinishMessage(Match, MatchOutcome.RedWins, FinishReason.HeroDefeated, 900, 3);

        private static AnnouncementMessage Announcement() =>
            new AnnouncementMessage(601, 32, MatchEventKind.SlamStarted, 25, 5, Team.Red, new Vec2(-39_001, 17), 622);

        private static LineUp Six(bool isPractice = true) => new LineUp(new[]
        {
            new SeatEntry(HeroKind.Jinwoo, SeatHolder.Player, "Jo Müller-Lü'x_1"), new SeatEntry(HeroKind.Braum, SeatHolder.Bot), new SeatEntry(HeroKind.Kite),
            new SeatEntry((HeroKind)200, SeatHolder.Player, "진우"), new SeatEntry(0, SeatHolder.Bot), new SeatEntry(HeroKind.Braum, SeatHolder.Player, "x"),
        }, isPractice);

        private static ScoresMessage Scores(bool isFinal) => new ScoresMessage(Enumerable.Range(0, 6)
            .Select(i => new ScoreEntry(300 + i, 2 * i, 65_535 - i, isFinal || i < 3 ? 1_000 + i : null, isFinal ? new FinalScore(1 + i % StatTable.MostLevel, 1_000_000 + i, 70_000 + i) : null)).ToArray(), isFinal);

        private static SmithEventMessage Sealed() => new SmithEventMessage(601, 33, SmithEventKind.SealBroken, 5, place: new Vec2(-7_001, 19), direction: new Vec2(0, Direction.Scale));

        private static Message[] One_of_each() => new Message[]
        {
            Join(), Commands(), Snapshot(), CombatEvent(), Finish(),
            new SeatMessage(4), new JoinRefusedMessage(JoinRefusal.SeatTaken), new OrderRefusedMessage(43, OrderRefusal.NotReady), new SnapshotAckMessage(600), Announcement(), new LineUpMessage(Six()), Scores(true), Sealed(),
        };

        private static MessageSender SenderOf(Message message) =>
            message is JoinMessage || message is CommandMessage || message is SnapshotAckMessage ? MessageSender.Client : MessageSender.Server;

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
            for (int seat = 0; seat < WorldState.SeatCount; seat++) AssertRoundTrip(new SeatMessage(seat));
            foreach (bool isPractice in new[] { false, true }) AssertRoundTrip(new SeatMessage(5, Six(isPractice)));
            AssertRoundTrip(new LineUpMessage(new LineUp(Enumerable.Repeat(new SeatEntry(HeroKind.Kite, SeatHolder.Player, new string('진', PlayerName.MaxLength)), 6).ToArray(), false)));
            AssertRoundTrip(new JoinMessage(1, 2, 3, new byte[] { 1 }, "진우 Jo"));
            AssertRoundTrip(Scores(false));
            foreach (var reason in Enum.GetValues<JoinRefusal>()) AssertRoundTrip(new JoinRefusedMessage(reason));
            foreach (var reason in Enum.GetValues<OrderRefusal>()) AssertRoundTrip(new OrderRefusedMessage(int.MaxValue, reason));

            // Someone on his way home, from this tick and from long ago.
            foreach (int start in new[] { 0, 600 })
                AssertRoundTrip(new SnapshotMessage(600, 0, new[] { new HeroSnapshot(1, Team.Blue, default, Direction.From(new Vec2(1, 0)), 1, 1, null, 3, true, start) }, Own()));
            foreach (int start in new[] { -1, 601 })
                AssertNotSent(MessageRefusal.OutOfRange, new SnapshotMessage(600, 0, new[] { new HeroSnapshot(1, Team.Blue, default, Direction.From(new Vec2(1, 0)), 1, 1, null, 3, true, start) }, Own()));

            // Every verb, the four casts with an aim that is a way and not a place.
            foreach (var verb in Enum.GetValues<Verb>())
                AssertRoundTrip(new CommandMessage(Match, new[] { new CommandIntent(1, 0, verb, 0, -CommandIntent.MaxAimXMm, CommandIntent.MaxAimYMm) }));
            Assert.Equal(new AbilitySlot?[] { AbilitySlot.Q, AbilitySlot.W, AbilitySlot.E, AbilitySlot.R },
                Enum.GetValues<Verb>().Where(v => v >= Verb.CastQ && v <= Verb.CastR).Select(AbilitySlots.Of));

            // Straight from the simulation, which is where the server gets them.
            var world = new WorldState(7, Enumerable.Repeat(HeroDef.Jinwoo, 6).ToArray()) { Tick = 50 };
            world.Seats[4].LastSequence = 12;
            world.Heroes[1].Hp = 0;
            world.Heroes[4].Windup = new AttackWindup(world.TakeCastId(), 3, 48);
            var snapshot = new SnapshotMessage(world.Tick, world.Seats[4].LastSequence,
                world.Heroes.Select(h => HeroSnapshot.From(h, 1, h.Windup?.TargetId ?? 0)).ToArray(), OwnSnapshot.From(world.Heroes[4], 0, 0));
            AssertRoundTrip(snapshot);
            Assert.Equal((50, 50, true, 12), (snapshot.Tick, snapshot.BaseTick, snapshot.IsFull, snapshot.LastSequence));
            for (int i = 0; i < 6; i++)
            {
                var (hero, sent) = (world.Heroes[i], snapshot.Heroes[i]);
                Assert.Equal((hero.EntityId, hero.Team, hero.Position, hero.Hp, 1200), (sent.EntityId, sent.Team, sent.Position, sent.Hp, sent.MaxHp));
                Assert.Equal(new Vec2(hero.Facing.X, hero.Facing.Y), sent.Facing);
            }
            Assert.Null(snapshot.Heroes[0].Windup);
            Assert.Equal("WindupSnapshot{CastId=1, TargetId=3, StartTick=48, ReleaseTick=54}", Dump(snapshot.Heroes[4].Windup));

            foreach (int ack in new[] { SnapshotAckMessage.NeedsFull, 0, int.MaxValue }) AssertRoundTrip(new SnapshotAckMessage(ack));
            // Someone the player does not see has no name.
            AssertRoundTrip(new SnapshotMessage(600, 0, new[] { Hero(1, new WindupSnapshot(3, EntityIds.None, 599, 605)) }, OwnSnapshot.From(world.Heroes[0], 0, 0)));
            foreach (var kind in new[] { SimEventKind.AttackStarted, SimEventKind.AttackCancelled })
                AssertRoundTrip(new CombatEventMessage(1, 1, 1, 2, EntityIds.None, kind, 0, SimEventFlags.None));
            foreach (var kind in new[] { SimEventKind.Damage, SimEventKind.Blocked, SimEventKind.ShieldGained, SimEventKind.ShieldDamaged, SimEventKind.StatusApplied })
                AssertRoundTrip(new CombatEventMessage(1, 1, 1, EntityIds.None, 2, kind, 1, SimEventFlags.None));

            var tick = new TickData();
            tick.AddEvent(world, SimEventKind.Damage, 1, 5, 3, 100, SimEventFlags.Lethal);
            var combat = CombatEventMessage.From(tick.Events[0]);
            AssertRoundTrip(combat);
            Assert.Equal("CombatEventMessage{Type=CombatEvent, Tick=50, Number=1, CastId=1, SourceId=5, TargetId=3, Kind=Damage, Amount=100, Flags=Lethal}", Dump(combat));

            // Every kind of event, as the stages make them: for casts the slot and no target.
            foreach (var kind in Enum.GetValues<SimEventKind>())
            {
                bool isCast = kind is SimEventKind.CastStarted or SimEventKind.CastReleased or SimEventKind.CastCancelled;
                bool isPlain = kind is SimEventKind.AttackStarted or SimEventKind.AttackCancelled or SimEventKind.Miss;
                int[] amounts = isCast ? new[] { 0, 1, 2, 3 } : isPlain ? new[] { 0 } : kind == SimEventKind.StatusApplied ? new[] { 1, 2, 3 } : new[] { 1, 1200 };
                foreach (int amount in amounts)
                {
                    tick.AddEvent(world, kind, 9, 2, isCast ? EntityIds.None : 5, amount, kind == SimEventKind.Executed ? SimEventFlags.Lethal : SimEventFlags.None);
                    AssertRoundTrip(CombatEventMessage.From(tick.Events[^1]));
                }
            }
        }

        [Fact]
        public void Known_bytes()
        {
            byte[] expected =
            {
                17, 2, 30, 0,                                   // version, Command, payload length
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

                foreach (byte version in new byte[] { 0, 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 255 })
                {
                    AssertRefused(MessageRefusal.WrongVersion, good.Select((b, i) => i == 0 ? version : b).ToArray(), sender);
                    // Another version may be laid out differently, so nothing after its first byte counts.
                    AssertRefused(MessageRefusal.WrongVersion, new[] { version }, sender);
                }
                foreach (byte type in new byte[] { 0, 14, 255 })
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
            AssertRefused(MessageRefusal.BadLength, new byte[] { MessageCodec.ProtocolVersion, 1, 0xFF, 0xFF }, MessageSender.Client);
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
            AssertRefused(MessageRefusal.BadCount, new byte[] { MessageCodec.ProtocolVersion, 2, 9, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0 }, MessageSender.Client);
            for (int first = 9; first < 9 + 3 * 21; first += 21)
            {
                AssertPatchRefused(MessageRefusal.OutOfRange, Commands(), first, I32(0));
                AssertPatchRefused(MessageRefusal.OutOfRange, Commands(), first, I32(-1));
                AssertPatchRefused(MessageRefusal.OutOfRange, Commands(), first + 4, I32(-1));
                foreach (byte verb in new byte[] { 0, 13, 16, 18, 255 }) AssertPatchRefused(MessageRefusal.UnknownEnum, Commands(), first + 8, verb);
                foreach (int target in new[] { -1, 7, int.MinValue, int.MaxValue })
                    AssertPatchRefused(MessageRefusal.OutOfRange, Commands(), first + 9, I32(target));
                foreach (int aim in new[] { CommandIntent.MaxAimXMm + 1, -CommandIntent.MaxAimXMm - 1, int.MinValue, int.MaxValue })
                    AssertPatchRefused(MessageRefusal.OutOfRange, Commands(), first + 13, I32(aim));
                foreach (int aim in new[] { CommandIntent.MaxAimYMm + 1, -CommandIntent.MaxAimYMm - 1, int.MinValue, int.MaxValue })
                    AssertPatchRefused(MessageRefusal.OutOfRange, Commands(), first + 17, I32(aim));
            }
            foreach (int second in new[] { 41, 40, 43, 1, int.MaxValue })
                AssertPatchRefused(MessageRefusal.BadOrder, Commands(), 9 + 21, I32(second));

            // Snapshot: tick 0, base tick 4, last sequence 8, count 12, then hero 1 at 13: id 0, team 4, position 5, facing 13,
            // HP 21, max HP 25, rank 29, spec and stacks 30, windup flag 31, cast 32, target 36, start 40, release 44.
            AssertPatchRefused(MessageRefusal.OutOfRange, Snapshot(), 0, I32(-1));
            foreach (int baseTick in new[] { -1, 601 }) AssertPatchRefused(MessageRefusal.OutOfRange, Snapshot(), 4, I32(baseTick));
            AssertPatchRefused(MessageRefusal.OutOfRange, Snapshot(), 8, I32(-1));
            AssertPatchRefused(MessageRefusal.BadCount, Snapshot(), 12, 7);
            // Nobody is without his own hero, but the enemies may be out of sight.
            AssertNotSent(MessageRefusal.Contradiction, new SnapshotMessage(600, 43, Array.Empty<HeroSnapshot>(), Own()));
            AssertRoundTrip(new SnapshotMessage(600, 43, SixHeroes().Take(5).ToArray(), Own()));
            AssertNotSent(MessageRefusal.BadCount, new SnapshotMessage(600, 43, SixHeroes().Append(Hero(7)).ToArray(), Own()));
            AssertNotSent(MessageRefusal.BadOrder, new SnapshotMessage(600, 43, SixHeroes().Reverse().ToArray(), Own()));
            AssertNotSent(MessageRefusal.Contradiction, new SnapshotMessage(600, 43, SixHeroes(), null!));
            const int hero = 13;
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
            AssertPatchRefused(MessageRefusal.UnknownEnum, Snapshot(), hero + 31, 2);
            AssertPatchRefused(MessageRefusal.OutOfRange, Snapshot(), hero + 32, I32(0));
            foreach (byte spec in new byte[] { 0x70, 0xF0 }) AssertPatchRefused(MessageRefusal.UnknownEnum, Snapshot(), hero + 30, spec);
            foreach (byte stacks in new byte[] { 0x0B, 0x6F }) AssertPatchRefused(MessageRefusal.OutOfRange, Snapshot(), hero + 30, stacks);
            foreach (byte level in new byte[] { 0, 11, 0x80, 0x8B, 0x1F }) AssertPatchRefused(MessageRefusal.OutOfRange, Snapshot(), hero + 29, level);
            foreach (int target in new[] { 7, -1 }) AssertPatchRefused(MessageRefusal.OutOfRange, Snapshot(), hero + 36, I32(target));
            foreach (int start in new[] { -1, 601 }) AssertPatchRefused(MessageRefusal.OutOfRange, Snapshot(), hero + 40, I32(start));
            foreach (int release in new[] { -1, 590 }) AssertPatchRefused(MessageRefusal.OutOfRange, Snapshot(), hero + 44, I32(release));

            // After five heroes with a windup and one without: gone count 0, own flag 1, then own at 2: order 0, target 1, goal flag 5,
            // goal 6, remainder 14, ready 22, abilities 26, shields 74 with two of 8, statuses 91 with two of 9, guard 110, buff 115, cast 124.
            const int gone = hero + 5 * 48 + 32, own = gone + 2;
            AssertPatchRefused(MessageRefusal.BadCount, Snapshot(), gone, 7);
            AssertPatchRefused(MessageRefusal.UnknownEnum, Snapshot(), gone + 1, 2);
            AssertPatchRefused(MessageRefusal.UnknownEnum, Snapshot(), own, 4);
            foreach (int target in new[] { -1, 7 }) AssertPatchRefused(MessageRefusal.OutOfRange, Snapshot(), own + 1, I32(target));
            AssertPatchRefused(MessageRefusal.Contradiction, Snapshot(), own + 1, I32(5));
            AssertPatchRefused(MessageRefusal.Contradiction, Snapshot(), own, (byte)OrderKind.Attack);
            AssertPatchRefused(MessageRefusal.OutOfRange, Snapshot(), own + 6, I32(int.MinValue));
            foreach (int place in new[] { 14, 18 }) AssertPatchRefused(MessageRefusal.OutOfRange, Snapshot(), own + place, I32(61));
            foreach (int place in new[] { 22, 26, 30, 34, 66, 70, 75, 79, 93, 97, 111, 116, 120, 125, 130 })
                AssertPatchRefused(MessageRefusal.OutOfRange, Snapshot(), own + place, I32(-1));
            AssertPatchRefused(MessageRefusal.BadCount, Snapshot(), own + 74, OwnSnapshot.MaxShields + 1);
            AssertPatchRefused(MessageRefusal.BadCount, Snapshot(), own + 91, OwnSnapshot.MaxStatuses + 1);
            foreach (byte kind in new byte[] { 0, 5 }) AssertPatchRefused(MessageRefusal.UnknownEnum, Snapshot(), own + 92, kind);
            foreach (int flag in new[] { 5, 110, 115, 124, 142 }) AssertPatchRefused(MessageRefusal.UnknownEnum, Snapshot(), own + flag, 2);
            AssertPatchRefused(MessageRefusal.UnknownEnum, Snapshot(), own + 129, 4);
            AssertPatchRefused(MessageRefusal.OutOfRange, Snapshot(), own + 130, I32(601));
            AssertPatchRefused(MessageRefusal.OutOfRange, Snapshot(), own + 134, I32(1));
            foreach (int experience in new[] { -1, LevelRules.MostHundredths + 1 }) AssertPatchRefused(MessageRefusal.OutOfRange, Snapshot(), own + 143, I32(experience));
            // Then what he has of the two for a leap 147, the mark 148 to 152, and the trail: target 153, from 154, to 162, goal 170, end 178.
            AssertPatchRefused(MessageRefusal.UnknownEnum, Snapshot(), own + 142, 2);
            foreach (int place in new[] { 148, 153 })
                foreach (byte id in new byte[] { 0, 7 }) AssertPatchRefused(MessageRefusal.OutOfRange, Snapshot(), own + place, id);
            foreach (int place in new[] { 149, 178 }) AssertPatchRefused(MessageRefusal.OutOfRange, Snapshot(), own + place, I32(-1));
            foreach (int place in new[] { 154, 162, 170 }) AssertPatchRefused(MessageRefusal.OutOfRange, Snapshot(), own + place, I32(72_001));
            Assert.Equal((5, 0, 650), (Own().Mark!.Value.TargetId, Own().Mark!.Value.CastId, Own().Mark!.Value.EndTick)); // nobody is told the numbers of the match
            // Then the match flag 182, the number of ramparts 183, and the numbers of beacons and fields in the last byte.
            Assert.Equal(HeaderBytes + own + 182 + 1 + 1 + 1, Encode(Snapshot()).Length);
            // Each has team 0, place 1, aim 9, length 17, width 21, rise 25, end 29.
            const int rampart = own + 184;
            var wall = new RampartSnapshot(Team.Red, new Vec2(4_000, -300), new Vec2(Direction.Scale, 0), 5_000, 500, 590, 665);
            var walled = new SnapshotMessage(600, 43, SixHeroes(), Own(), ramparts: new[] { wall });
            AssertRoundTrip(walled);
            Assert.Equal(HeaderBytes + rampart + 33 + 1, Encode(walled).Length);
            AssertPatchRefused(MessageRefusal.BadCount, walled, own + 183, SnapshotMessage.MaxRamparts + 1);
            AssertNotSent(MessageRefusal.BadCount, new SnapshotMessage(600, 43, SixHeroes(), Own(), ramparts: Enumerable.Repeat(wall, SnapshotMessage.MaxRamparts + 1).ToArray()));
            AssertPatchRefused(MessageRefusal.UnknownEnum, walled, rampart, 2);
            foreach (var (place, value) in new[] { (1, 72_001), (5, -40_001), (9, 7), (17, 0), (17, 20_001), (21, 0), (21, 20_001), (25, -1), (25, 665), (29, 590), (29, 600) })
                AssertPatchRefused(MessageRefusal.OutOfRange, walled, rampart + place, I32(value));
            // The strips come before the beacons, with their number at the same place as the first rampart when there is none: team 1, from 2, to 10, width 18, land 22.
            const int strips = own + 184;
            var strip = new StripSnapshot(Team.Red, new Vec2(4_000, -300), new Vec2(9_000, 200), 1_500, 612);
            var struck = new SnapshotMessage(600, 43, SixHeroes(), Own(), strips: new[] { strip });
            AssertRoundTrip(struck);
            AssertRoundTrip(new SnapshotMessage(600, 43, SixHeroes(), Own(), ramparts: new[] { wall }, strips: new[] { strip, strip }));
            Assert.Equal(HeaderBytes + strips + 1 + 25 + 1, Encode(struck).Length);
            foreach (byte count in new byte[] { 0, SnapshotMessage.MaxStrips + 1 }) AssertPatchRefused(MessageRefusal.BadCount, struck, strips, count);
            AssertNotSent(MessageRefusal.BadCount, new SnapshotMessage(600, 43, SixHeroes(), Own(), strips: Enumerable.Repeat(strip, SnapshotMessage.MaxStrips + 1).ToArray()));
            AssertPatchRefused(MessageRefusal.UnknownEnum, struck, strips + 1, 2);
            foreach (var (place, value) in new[] { (2, 72_001), (10, -72_001), (18, 0), (18, 20_001), (22, 599) })
                AssertPatchRefused(MessageRefusal.OutOfRange, struck, strips + place, I32(value));
            // Behind the walls and the Smith, and only when there is something: a number and then each, with team 0, place 1, aim 9, length 17, radius 21, start 25,
            // first 29, count 33, every 37, slow 41.
            const int area = own + 185;
            var fracture = new AreaSnapshot(Team.Red, new Vec2(4_000, -300), new Vec2(Direction.Scale, 0), 8_000, 800, 590, 607, 1, 0, 0);
            var glyph = new AreaSnapshot(Team.Blue, new Vec2(1, 2), new Vec2(Direction.Scale, 0), 0, 2_500, 540, 546, 90, 1, 3_000);
            var drawn = new SnapshotMessage(600, 43, SixHeroes(), Own(), areas: new[] { glyph, fracture });
            AssertRoundTrip(drawn);
            AssertRoundTrip(new SnapshotMessage(600, 43, SixHeroes(), Own(), ramparts: new[] { wall }, areas: new[] { fracture }));
            Assert.Equal(HeaderBytes + area + 2 * 45 + 1, Encode(drawn).Length);
            AssertPatchRefused(MessageRefusal.BadCount, drawn, area - 1, SnapshotMessage.MaxAreas + 1);
            AssertPatchRefused(MessageRefusal.BadCount, drawn, area - 1, 0);
            AssertNotSent(MessageRefusal.BadCount, new SnapshotMessage(600, 43, SixHeroes(), Own(), areas: Enumerable.Repeat(fracture, SnapshotMessage.MaxAreas + 1).ToArray()));
            AssertPatchRefused(MessageRefusal.UnknownEnum, drawn, area, 2);
            foreach (var (place, value) in new[] { (1, 72_001), (5, -40_001), (9, 7), (17, -1), (17, 20_001), (21, 0), (21, 20_001), (25, -1), (25, 600), (29, 539), (29, 509), (29, 1_541), (33, 0), (33, 54), (33, 1_001), (37, 0), (37, 1_001), (41, -1), (41, 10_001) })
                AssertPatchRefused(MessageRefusal.OutOfRange, drawn, area + place, I32(value));
            // In every delta all of them.
            Assert.Equal(new[] { glyph, fracture }, new SnapshotMessage(602, 43, SixHeroes(), Own(), areas: new[] { glyph, fracture }).DeltaFrom(drawn).ApplyTo(drawn).Areas);

            // Only a delta says that somebody is gone. Here heroes 3 and 5, after one hero of 32.
            var delta = Later().DeltaFrom(Snapshot());
            const int goneFirst = hero + 32 + 1;
            foreach (int id in new[] { 0, 5, 7 }) AssertPatchRefused(MessageRefusal.BadOrder, delta, goneFirst, I32(id));
            AssertPatchRefused(MessageRefusal.Contradiction, delta, goneFirst, I32(2));
            AssertPatchRefused(MessageRefusal.Contradiction, delta, 4, I32(602));

            // CombatEvent: tick 0, number 4, cast 8, source 12, target 16, kind 20, amount 21, flags 25.
            AssertPatchRefused(MessageRefusal.OutOfRange, CombatEvent(), 0, I32(-1));
            AssertPatchRefused(MessageRefusal.OutOfRange, CombatEvent(), 4, I32(0));
            AssertPatchRefused(MessageRefusal.OutOfRange, CombatEvent(), 8, I32(0));
            foreach (int id in new[] { 7, -1 }) AssertPatchRefused(MessageRefusal.OutOfRange, CombatEvent(), 12, I32(id));
            foreach (int id in new[] { 0, 7, -1 }) AssertPatchRefused(MessageRefusal.OutOfRange, CombatEvent(), 16, I32(id));
            // Damage may come from nobody the player sees. What somebody does always has a source.
            foreach (var kind in new[] { SimEventKind.AttackStarted, SimEventKind.AttackCancelled, SimEventKind.Miss, SimEventKind.CastStarted, SimEventKind.CastReleased, SimEventKind.CastCancelled })
                AssertNotSent(MessageRefusal.OutOfRange, new CombatEventMessage(1, 1, 1, EntityIds.None, kind >= SimEventKind.CastStarted ? 0 : 4, kind, 0, SimEventFlags.None));
            AssertNotSent(MessageRefusal.OutOfRange, new CombatEventMessage(1, 1, 1, 1, EntityIds.None, SimEventKind.Miss, 0, SimEventFlags.None));
            foreach (byte kind in new byte[] { 0, 15, 255 }) AssertPatchRefused(MessageRefusal.UnknownEnum, CombatEvent(), 20, kind);
            AssertPatchRefused(MessageRefusal.Contradiction, CombatEvent(), 20, (byte)SimEventKind.Miss);
            foreach (int amount in new[] { 0, -1 }) AssertPatchRefused(MessageRefusal.OutOfRange, CombatEvent(), 21, I32(amount));
            AssertPatchRefused(MessageRefusal.UnknownEnum, CombatEvent(), 25, 2);
            AssertNotSent(MessageRefusal.Contradiction, new CombatEventMessage(1, 1, 1, 1, 4, SimEventKind.AttackStarted, 0, SimEventFlags.Lethal));

            // The kinds for abilities: a cast names one of four buttons and nobody else, the rest always have a target.
            void NotSent(MessageRefusal reason, SimEventKind kind, int target, int amount, SimEventFlags flags = SimEventFlags.None) =>
                AssertNotSent(reason, new CombatEventMessage(1, 1, 1, 1, target, kind, amount, flags));
            foreach (var kind in new[] { SimEventKind.CastStarted, SimEventKind.CastReleased, SimEventKind.CastCancelled })
            {
                foreach (int slot in new[] { -1, 4, int.MaxValue }) NotSent(MessageRefusal.UnknownEnum, kind, 0, slot);
                NotSent(MessageRefusal.Contradiction, kind, 4, 0);
                NotSent(MessageRefusal.Contradiction, kind, 0, 0, SimEventFlags.Lethal);
            }
            foreach (var kind in new[] { SimEventKind.Blocked, SimEventKind.ShieldGained, SimEventKind.ShieldDamaged, SimEventKind.StatusApplied, SimEventKind.Marked, SimEventKind.HealthGained })
            {
                NotSent(MessageRefusal.OutOfRange, kind, 0, 1);
                NotSent(MessageRefusal.Contradiction, kind, 4, 1, SimEventFlags.Lethal);
            }
            NotSent(MessageRefusal.OutOfRange, SimEventKind.Blocked, 4, -1);
            foreach (var kind in new[] { SimEventKind.ShieldGained, SimEventKind.ShieldDamaged }) NotSent(MessageRefusal.OutOfRange, kind, 4, 0);
            foreach (int status in new[] { 0, 5, -1 }) NotSent(MessageRefusal.UnknownEnum, SimEventKind.StatusApplied, 4, status);
            NotSent(MessageRefusal.OutOfRange, SimEventKind.Executed, 0, 1, SimEventFlags.Lethal);
            NotSent(MessageRefusal.OutOfRange, SimEventKind.Executed, 4, 0, SimEventFlags.Lethal);
            NotSent(MessageRefusal.Contradiction, SimEventKind.Executed, 4, 1);

            // Seat: one byte. Join refused: one byte. Order refused: sequence 0, reason 4.
            foreach (byte seat in new byte[] { 6, 255 }) AssertPatchRefused(MessageRefusal.OutOfRange, new SeatMessage(0), 0, seat);
            AssertNotSent(MessageRefusal.OutOfRange, new SeatMessage(-1));
            AssertNotSent(MessageRefusal.OutOfRange, new SeatMessage(256));

            // Line-up: practice or not, then hero, holder and name with its length for each seat.
            AssertPatchRefused(MessageRefusal.UnknownEnum, new LineUpMessage(LineUp.Unknown), 2, 3);
            foreach (int count in new[] { 0, 5, 7 }) AssertNotSent(MessageRefusal.BadCount, new LineUpMessage(new LineUp(new SeatEntry[count], false)));
            void Seat(MessageRefusal why, SeatHolder holder, string name)
            {
                var seats = Enumerable.Repeat(new SeatEntry(HeroKind.Kite), 6).ToArray();
                seats[5] = new SeatEntry(HeroKind.Kite, holder, name);
                AssertNotSent(why, new LineUpMessage(new LineUp(seats, false)));
                AssertNotSent(why, new SeatMessage(0, new LineUp(seats, false)));
            }
            Seat(MessageRefusal.Contradiction, SeatHolder.Player, "");
            Seat(MessageRefusal.Contradiction, SeatHolder.Bot, "Jo");
            Seat(MessageRefusal.Contradiction, SeatHolder.Nobody, "Jo");
            foreach (string bad in new[] { "<b>Jo", "Jo\nJo", " Jo", "Jo ", "J  o", "J\u202Eo", "J\u200Bo", "J\u0301", "\uD83D\uDE00", "12345678901234567", "\uFFFD" })
            {
                Seat(MessageRefusal.OutOfRange, SeatHolder.Player, bad);
                AssertNotSent(MessageRefusal.OutOfRange, new JoinMessage(1, 2, 3, default, bad));
                Assert.True(PlayerName.IsFine(PlayerName.Clean(bad)));
            }
            foreach (byte reason in new byte[] { 0, 9, 255 }) AssertPatchRefused(MessageRefusal.UnknownEnum, new JoinRefusedMessage(JoinRefusal.MatchOver), 0, reason);
            foreach (byte reason in new byte[] { 0, 16, 255 }) AssertPatchRefused(MessageRefusal.UnknownEnum, new OrderRefusedMessage(1, OrderRefusal.Busy), 4, reason);
            foreach (int sequence in new[] { 0, -1 }) AssertPatchRefused(MessageRefusal.OutOfRange, new OrderRefusedMessage(1, OrderRefusal.Busy), 0, I32(sequence));

            AssertPatchRefused(MessageRefusal.OutOfRange, new SnapshotAckMessage(0), 0, I32(-2));

            // Scores: final or not, then three counts and whether there are last hits for each seat. In the final one the last hits follow on 8, level on 10, damage on 11 and gold on 15.
            AssertPatchRefused(MessageRefusal.BadLength, Scores(true), 0, 0);
            AssertPatchRefused(MessageRefusal.BadLength, Scores(true), 7, 2);
            foreach (byte level in new byte[] { 0, 11 }) AssertPatchRefused(MessageRefusal.OutOfRange, Scores(true), 10, level);
            AssertPatchRefused(MessageRefusal.OutOfRange, Scores(true), 11, I32(-1));
            AssertPatchRefused(MessageRefusal.OutOfRange, Scores(true), 15, I32(-1));
            var full = new ScoreEntry(1, 1, 1, 1, new FinalScore(1, 1, 1));
            foreach (int count in new[] { 0, 5, 7 }) AssertNotSent(MessageRefusal.BadCount, new ScoresMessage(new ScoreEntry[count], false));
            void Table(MessageRefusal why, ScoreEntry last, bool isFinal) => AssertNotSent(why, new ScoresMessage(Enumerable.Repeat(isFinal ? full : new ScoreEntry(1, 1, 1), 5).Append(last).ToArray(), isFinal));
            foreach (int bad in new[] { -1, 65_536 })
            {
                Table(MessageRefusal.OutOfRange, new ScoreEntry(bad, 0, 0), false);
                Table(MessageRefusal.OutOfRange, new ScoreEntry(0, bad, 0), false);
                Table(MessageRefusal.OutOfRange, new ScoreEntry(0, 0, bad), false);
                Table(MessageRefusal.OutOfRange, new ScoreEntry(0, 0, 0, bad), false);
            }
            Table(MessageRefusal.OutOfRange, new ScoreEntry(1, 1, 1, 1, new FinalScore(-1, 1, 1)), true);
            // Nothing that is only for the end may slip out before, and the end has all of it.
            Table(MessageRefusal.Contradiction, full, false);
            Table(MessageRefusal.Contradiction, new ScoreEntry(1, 1, 1, 1), true);
            Table(MessageRefusal.Contradiction, new ScoreEntry(1, 1, 1, null, new FinalScore(1, 1, 1)), true);

            // Finish: match 0, outcome 8, reason 9, tick 10, results version 14.
            foreach (byte value in new byte[] { 0, 5, 255 }) AssertPatchRefused(MessageRefusal.UnknownEnum, Finish(), 8, value);
            foreach (byte value in new byte[] { 0, 9, 255 }) AssertPatchRefused(MessageRefusal.UnknownEnum, Finish(), 9, value);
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
            // And with more effects on it than the rules could ever put there.
            var own = Busy();
            own.Shields = Enumerable.Repeat(new Shield(1, 1), 100).ToArray();
            own.Statuses = Enumerable.Repeat(new Status(StatusKind.Stun, 1, 0, 1), 100).ToArray();
            int length = Encode(new SnapshotMessage(int.MaxValue, int.MaxValue, heroes, OwnSnapshot.From(own, int.MaxValue, 0))).Length;
            Assert.InRange(length, 6 * 40, ChannelLimits.MaxUnreliableBytes);
        }

        [Fact]
        public void A_delta_says_only_what_changed()
        {
            var before = Snapshot();
            var delta = Later().DeltaFrom(before);
            Assert.Equal((602, 600, false, 44), (delta.Tick, delta.BaseTick, delta.IsFull, delta.LastSequence));
            Assert.Equal(new[] { 2 }, delta.Heroes.Select(h => h.EntityId));
            Assert.Equal(new[] { 3, 5 }, delta.Gone);
            Assert.Null(delta.Own);
            AssertRoundTrip(delta);
            // Walls are in every delta, all of them.
            var risen = new SnapshotMessage(604, 44, SixHeroes(), Own(), ramparts: new[] { new RampartSnapshot(Team.Blue, new Vec2(1, 2), new Vec2(0, Direction.Scale), 5_000, 500, 603, 678) });
            Assert.Single(risen.DeltaFrom(before).ApplyTo(before).Ramparts);
            Assert.Empty(new SnapshotMessage(606, 44, SixHeroes(), Own()).DeltaFrom(risen).ApplyTo(risen).Ramparts);
            var struck = new SnapshotMessage(604, 44, SixHeroes(), Own(), strips: new[] { new StripSnapshot(Team.Blue, default, new Vec2(1, 2), 1_500, 604) });
            Assert.Single(struck.DeltaFrom(before).ApplyTo(before).Strips);
            Assert.Empty(new SnapshotMessage(606, 44, SixHeroes(), Own()).DeltaFrom(struck).ApplyTo(struck).Strips);
            Assert.Equal(Dump(Later()), Dump(delta.ApplyTo(before)));

            // Back in sight, and the other way round: everybody who was hidden is in it in full.
            var after = new SnapshotMessage(604, 45, SixHeroes(), Own());
            Assert.Equal(new[] { 2, 3, 5 }, after.DeltaFrom(Later()).Heroes.Select(h => h.EntityId));
            Assert.Equal(Dump(after), Dump(after.DeltaFrom(Later()).ApplyTo(Later())));
            // Nothing new costs next to nothing.
            Assert.Equal(HeaderBytes + 18, Encode(after.DeltaFrom(before)).Length);

            // Any difference of the player's own things sends them again.
            var hero = Busy();
            hero.Abilities[3] = new AbilityState(1, 703, 804);
            var ready = new SnapshotMessage(604, 45, SixHeroes(), OwnSnapshot.From(hero, 17, 0));
            Assert.Equal(804, ready.DeltaFrom(before).Own!.Abilities[3].NextCastTick);
            Assert.Equal(Dump(ready), Dump(ready.DeltaFrom(before).ApplyTo(before)));

            Assert.Throws<ArgumentException>(() => before.DeltaFrom(after));
            Assert.Throws<ArgumentException>(() => before.DeltaFrom(before));
            Assert.Throws<ArgumentException>(() => delta.ApplyTo(after));
            Assert.Throws<ArgumentException>(() => after.ApplyTo(before));
        }

        /// <summary>Whose effects they are, and where an attacker is walking, could be someone the player does not see.</summary>
        [Fact]
        public void Own_things_name_nobody_else()
        {
            Assert.Equal(new[] { "Abilities", "AttackReadyTick", "Cast", "DamageBuff", "Experience", "GuardEndTick", "Mark", "MoveGoal", "MoveRemainder", "Order", "OrderTargetId", "Shields", "Statuses", "Trail" },
                typeof(OwnSnapshot).GetProperties().Select(p => p.Name).Order());
            Assert.Equal(new[] { "AmountBp", "EndTick", "Kind" }, typeof(StatusSnapshot).GetProperties().Select(p => p.Name).Order());
            // What everybody who sees a hero gets. No cooldown, no order, no effect.
            Assert.Equal(new[] { "EntityId", "Facing", "Hp", "IsBlocking", "IsImmune", "Level", "MaxHp", "Node", "Position", "RecallStartTick", "Stacks", "Team", "Windup" }, typeof(HeroSnapshot).GetProperties().Select(p => p.Name).Order());

            var hero = Busy();
            hero.Order = OrderKind.Attack;
            hero.OrderTargetId = 5;
            var own = OwnSnapshot.From(hero, 1, EntityIds.None);
            Assert.Equal((OrderKind.Attack, EntityIds.None, null), (own.Order, own.OrderTargetId, own.MoveGoal));

            // All of his experience, not only where his level begins. Level 3 begins at 140.
            hero.Gain(15_037);
            var sent = new SnapshotMessage(600, 0, new[] { HeroSnapshot.From(hero, 1, 0) }, OwnSnapshot.From(hero, 1, 0));
            Assert.Equal(MessageRefusal.None, MessageCodec.Decode(Encode(sent), MessageSender.Server, out var read));
            Assert.Equal((15_037, 3), (((SnapshotMessage)read!).Own!.Experience, ((SnapshotMessage)read).Heroes[0].Level));
        }

        [Fact]
        public void Clients_send_intent_only()
        {
            var fromClients = One_of_each().Where(m => MessageCodec.Decode(Encode(m), MessageSender.Client, out _) == MessageRefusal.None).ToArray();
            Assert.Equal(new[] { typeof(JoinMessage), typeof(CommandMessage), typeof(SnapshotAckMessage) }, fromClients.Select(m => m.GetType()));

            // The whole list. A new field has to be added here, by someone who has read must-hold 3.
            string[] Names(Type type) => type.GetProperties().Select(p => p.Name).Concat(type.GetFields().Where(f => !f.IsLiteral).Select(f => f.Name)).Order().ToArray();
            Assert.Equal(new[] { "Build", "MatchId", "Name", "RulesHash", "Token", "Type" }, Names(typeof(JoinMessage)));
            Assert.Equal(new[] { "Commands", "MatchId", "Type" }, Names(typeof(CommandMessage)));
            Assert.Equal(new[] { "Tick", "Type" }, Names(typeof(SnapshotAckMessage)));
            Assert.Equal(HeaderBytes + 4, Encode(new SnapshotAckMessage(600)).Length);
            Assert.Equal(new[] { "AimXMm", "AimYMm", "ClientTick", "Sequence", "TargetId", "Verb" }, Names(typeof(CommandIntent)));

            // And no bytes on the wire beyond those fields.
            Assert.Equal(HeaderBytes + 4 + 8 + 8 + 2 + 3 + 2 + Join().Name.Length, Encode(Join()).Length);
            Assert.Equal(HeaderBytes + 8 + 1 + 3 * (4 + 4 + 1 + 4 + 4 + 4), Encode(Commands()).Length);

            // A cast says which button and which way. Not whether it worked, and not whom it hit.
            var cast = new CommandMessage(Match, new[] { new CommandIntent(1, 0, Verb.CastR, 0, 3000, -4000) });
            Assert.Equal(HeaderBytes + 8 + 1 + 21, Encode(cast).Length);
            Assert.Equal(MessageRefusal.None, Decode(Encode(cast), MessageSender.Client, out _));

            // The server adds the seat it knows.
            var command = Commands().Commands[1].ToCommand(2);
            Assert.Equal("Command{Seat=2, Sequence=42, ClientTick=98, Verb=AttackTarget, TargetId=5, AimXMm=0, AimYMm=0}", Dump(command));
        }

        [Fact]
        public void A_refused_order_says_why_and_nothing_more()
        {
            // The whole list. Anything added here, such as a target or a place, could tell a player what he may not know.
            Assert.Equal(new[] { "Reason", "Sequence", "Type" }, typeof(OrderRefusedMessage).GetProperties().Select(p => p.Name).Order());
            Assert.Equal(HeaderBytes + 4 + 1, Encode(new OrderRefusedMessage(1, OrderRefusal.Busy)).Length);

            // Every reason of the rules has one on the wire, so a new one cannot be forgotten.
            var sent = Enum.GetValues<RejectReason>().Select(OrderRefusedMessage.ReasonOf)
                .Concat(Enum.GetValues<CastRefusalReason>().Select(OrderRefusedMessage.ReasonOf)).Append(OrderRefusal.CannotChoose).Order().ToArray();
            Assert.Equal(Enum.GetValues<OrderRefusal>(), sent);
        }

        [Fact]
        public void One_definition_of_the_version()
        {
            var bytes = System.Text.Encoding.ASCII.GetBytes(RulesVersion.Current);
            var hasher = new StateHasher();
            hasher.AddLength(bytes.Length);
            foreach (byte b in bytes) hasher.Add((int)b);
            Assert.Equal(hasher.Checksum, GameVersion.RulesHash);
            Assert.NotEqual(default, GameVersion.Build);

            for (int seat = 0; seat < WorldState.SeatCount; seat++)
            {
                Assert.True(SeatToken.TryRead(SeatToken.For(seat), out int read));
                Assert.Equal(seat, read);
            }
            foreach (var bad in new[] { Array.Empty<byte>(), new byte[] { 6 }, new byte[] { 255 }, new byte[] { 1, 0 }, new byte[JoinMessage.MaxTokenBytes] })
                Assert.False(SeatToken.TryRead(bad, out _));
            Assert.Throws<ArgumentOutOfRangeException>(() => SeatToken.For(-1));
            Assert.Throws<ArgumentOutOfRangeException>(() => SeatToken.For(6));

            // Neither side works any of it out for itself. This project cannot see them, so it reads their source.
            var root = new DirectoryInfo(AppContext.BaseDirectory);
            while (!File.Exists(Path.Combine(root!.FullName, "Relay.slnx"))) root = root.Parent;
            var sides = new[] { Path.Combine("Server", "Relay.Server"), Path.Combine("Game", "Packages", "com.relay.client", "Runtime", "Client") };
            foreach (var side in sides)
            {
                var files = Directory.GetFiles(Path.Combine(root.FullName, side), "*.cs");
                Assert.NotEmpty(files);
                var code = string.Join("\n", files.Select(File.ReadAllText));
                Assert.DoesNotMatch(@"\bBuild\s*=\s*\d", code);
                Assert.DoesNotMatch(@"\bStateHasher\b", code);
                Assert.DoesNotMatch(@"\bToken\s*\.\s*(Length\b|Span\s*[\[.])", code);
                Assert.Matches(@"\bGameVersion\.Build\b", code);
                Assert.Matches(@"\bGameVersion\.RulesHash\b", code);
                Assert.Matches(@"\bSeatToken\.", code);
            }

            // Nor does any code or test hold a number against the build, or raising it for a release would break that place.
            const string compare = @"\s*(==|!=|<=|>=|<|>|\bis\b(\s+not\b)?)\s*";
            var written = new Regex($@"\bBuild{compare}\d|\b\d+[uUlL]*{compare}[\w.]*\bBuild\b|Equal\(\s*\d+[uUlL]*\s*,\s*[\w.]*\bBuild\b|Equal\(\s*[\w.]*\bBuild\s*,\s*\d");
            foreach (var bad in new[] { "a.Build >= 1", "if (1u != join.Build)", "Build is not 3", "Assert.Equal(1u, GameVersion.Build)", "Assert.NotEqual(x.Build, 0u)" }) Assert.Matches(written, bad);
            Assert.DoesNotMatch(written, "join.Build != GameVersion.Build");
            string self = Path.Combine("Tests", "Relay.Protocol.Tests", "Messages", "MessageTests.cs");
            int filesRead = 0;
            foreach (var folder in new[] { "Core", Path.Combine("Game", "Assets"), Path.Combine("Game", "Packages"), "Server", "Tests", "Tools" })
            {
                foreach (var file in Directory.EnumerateFiles(Path.Combine(root.FullName, folder), "*.cs", SearchOption.AllDirectories))
                {
                    var name = Path.GetRelativePath(root.FullName, file);
                    // Only our own source. Unity's Library folder and the build folders hold other people's code.
                    if (name.Split(Path.DirectorySeparatorChar).Any(part => part is "bin" or "obj")) continue;
                    var lines = File.ReadLines(file);
                    // The examples just above are the only ones allowed.
                    if (name == self) lines = lines.Where(l => !l.Contains("a.Build >= 1"));
                    foreach (var line in lines) Assert.False(written.IsMatch(line), $"{name}: {line.Trim()}");
                    filesRead++;
                }
            }
            Assert.True(filesRead > 50, $"{filesRead}");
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
