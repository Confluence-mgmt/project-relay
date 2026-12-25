using System.Collections;
using System.Reflection;
using Relay.Protocol;
using Relay.Sim;

namespace Relay.Protocol.Tests.Messages
{
    /// <summary>What a match with units adds to the snapshots. It is packed in bits, so these tests go over every field and its edges.</summary>
    public class UnitMessageTests
    {
        private static readonly WorldState World = new(7, Enumerable.Repeat(JinwooKit.Hero, 6).ToArray()) { Tick = 600 };

        private static UnitSnapshot Minion(int id, int x = 1_000, int y = -2_000, int hp = 300, UnitAttack? attack = null, UnitKind kind = UnitKind.MeleeMinion, Team team = Team.Red) =>
            new(id, kind, team, new Vec2(x, y), Direction.From(new Vec2(-3, id)), hp, attack);

        private static UnitSnapshot[] Units() => new[]
        {
            new UnitSnapshot(11, UnitKind.Core, Team.Blue, new Vec2(-62_000, 0), Direction.From(new Vec2(1, 0)), 4_500),
            new UnitSnapshot(15, UnitKind.Gate, Team.Red, new Vec2(46_000, 26_000), Direction.From(new Vec2(-1, 0)), 0, new UnitAttack(3, 600)),
            new UnitSnapshot(22, UnitKind.Camp, null, new Vec2(-39_000, 0), Direction.From(new Vec2(0, 1)), 2_000, new UnitAttack(0, 663), CampKind.Shell, CampMode.Fighting),
            Minion(101, -72_000, 40_000, 1, new UnitAttack(102, 604)),
            Minion(102, 72_000, -40_000, 230, new UnitAttack(101, 605), UnitKind.RangedMinion, Team.Blue),
            Minion(119, 0, 0, 850, new UnitAttack(9_000, 601), UnitKind.SiegeRam),
            Minion(137, 0, 0, 0),
            Minion(65_535, 12_340, -9_980),
        };

        private static MatchSnapshot Match(params UnitSnapshot[] units) => new(1_234, new MatchPhase(MatchStatus.Overtime, Team.Red, 150),
            new[] { new CampTimerSnapshot(21, CampTimerKind.Standing, 0), new CampTimerSnapshot(23, CampTimerKind.Returns, 28_799), new CampTimerSnapshot(26, CampTimerKind.Unknown, 0) },
            new[] { new HeroReturn(2, 777), new HeroReturn(6, MatchSnapshot.MaxNumber) }, units);

        private static SnapshotMessage Snapshot(int tick, MatchSnapshot? match) =>
            new(tick, 43, World.Heroes.Select(h => HeroSnapshot.From(h, 0, 0)).ToArray(), OwnSnapshot.From(World.Heroes[0], 0, 0), match);

        private static byte[] Encode(Message message)
        {
            var buffer = new byte[MessageCodec.MaxMessageBytes];
            Assert.Equal(MessageRefusal.None, MessageCodec.Encode(message, buffer, out int length));
            return buffer.AsSpan(0, length).ToArray();
        }

        private static T Read<T>(byte[] bytes) where T : Message
        {
            Assert.Equal(MessageRefusal.None, MessageCodec.Decode(bytes, MessageSender.Server, out var message));
            return Assert.IsType<T>(message);
        }

        // Everything public, all the way down. A field the codec forgets cannot hide from this.
        private static string Dump(object? value)
        {
            if (value == null) return "null";
            var type = value.GetType();
            if (type.IsPrimitive || type.IsEnum) return value.ToString()!;
            if (value is IEnumerable list) return "[" + string.Join(", ", list.Cast<object>().Select(Dump)) + "]";
            var properties = type.GetProperties(BindingFlags.Public | BindingFlags.Instance).Select(p => $"{p.Name}={Dump(p.GetValue(value))}");
            var fields = type.GetFields(BindingFlags.Public | BindingFlags.Instance).Select(f => $"{f.Name}={Dump(f.GetValue(value))}");
            return type.Name + "{" + string.Join(", ", properties.Concat(fields)) + "}";
        }

        private static void AssertNotSent(MessageRefusal reason, MatchSnapshot match) =>
            Assert.Equal(reason, MessageCodec.Encode(Snapshot(600, match), new byte[MessageCodec.MaxMessageBytes], out _));

        [Fact]
        public void Everything_arrives_as_it_was()
        {
            var sent = Snapshot(600, Match(Units()));
            Assert.Equal(Dump(sent), Dump(Read<SnapshotMessage>(Encode(sent))));
            Assert.Equal((360, 850, 2_400), (sent.Match!.Find(101)!.Value.MaxHp, sent.Match.Find(119)!.Value.MaxHp, sent.Match.Find(15)!.Value.MaxHp));
            Assert.Null(sent.Match.Find(103));
            Assert.True(sent.Shows(3) && sent.Shows(119) && !sent.Shows(120));

            var empty = Snapshot(600, new MatchSnapshot(0, default, Array.Empty<CampTimerSnapshot>(), Array.Empty<HeroReturn>(), Array.Empty<UnitSnapshot>()));
            Assert.Equal(Dump(empty), Dump(Read<SnapshotMessage>(Encode(empty))));
            Assert.Null(Read<SnapshotMessage>(Encode(Snapshot(600, null))).Match);
        }

        [Fact]
        public void Places_and_facings_are_nearly_exact()
        {
            var random = new Random(59);
            for (int i = 0; i < 5_000; i++)
            {
                var place = new Vec2(random.Next(-72_000, 72_001), random.Next(-40_000, 40_001));
                var way = new Vec2(random.Next(-1_000, 1_001), random.Next(-1_000, 1_001));
                if (way.X == 0 && way.Y == 0) continue;
                var unit = new UnitSnapshot(101, UnitKind.MeleeMinion, Team.Blue, place, Direction.From(way), 1);
                Assert.InRange((unit.Position - place).Length, 0, 15);
                double off = Math.Atan2(way.Y, way.X) - Math.Atan2(unit.Facing.Y, unit.Facing.X);
                Assert.InRange(Math.Abs(Math.IEEERemainder(off, 2 * Math.PI)) * 180 / Math.PI, 0, 1);
                // The map mirrors west and east, so what is sent does too.
                var mirrored = new UnitSnapshot(101, UnitKind.MeleeMinion, Team.Blue, new Vec2(-place.X, place.Y), Direction.From(new Vec2(-way.X, way.Y)), 1);
                Assert.Equal(new Vec2(-unit.Position.X, unit.Position.Y), mirrored.Position);
            }
            foreach (var way in new[] { new Vec2(1, 0), new Vec2(0, 1), new Vec2(-1, 0), new Vec2(0, -1) })
                Assert.Equal(Direction.From(way), new UnitSnapshot(101, UnitKind.MeleeMinion, Team.Blue, default, Direction.From(way), 1).Facing);
        }

        /// <summary>Whatever changes, the delta leads to exactly the new state, and it holds nothing that stayed the same.</summary>
        [Fact]
        public void A_delta_leads_to_the_new_state()
        {
            var old = Snapshot(600, Match(Units()));
            void Check(MatchSnapshot now, int mostBytes)
            {
                var full = Snapshot(602, now);
                var bytes = Encode(full.DeltaFrom(old));
                Assert.Equal(Dump(full), Dump(Read<SnapshotMessage>(bytes).ApplyTo(old)));
                Assert.InRange(bytes.Length, 0, Nothing + (mostBytes == 0 ? 0 : 2 + mostBytes)); // two bytes for the first number
            }
            // The attacks of the old state have to be possible still.
            var units = Units();
            units[1] = new UnitSnapshot(15, UnitKind.Gate, Team.Red, units[1].Position, units[1].Facing, 0);
            units[5] = Minion(119, 0, 0, 850, null, UnitKind.SiegeRam);
            old = Snapshot(600, Match(units));
            UnitSnapshot[] With(int index, UnitSnapshot unit) => units.Select((u, i) => i == index ? unit : u).ToArray();

            Check(Match(units), 0);
            Check(Match(With(3, Minion(101, -72_000, 39_000, 1, new UnitAttack(102, 604)))), 5);       // place
            Check(Match(With(3, new UnitSnapshot(101, UnitKind.MeleeMinion, Team.Red, new Vec2(-72_000, 40_000), Direction.From(new Vec2(1, 0)), 1, new UnitAttack(102, 604)))), 4);
            Check(Match(With(3, Minion(101, -72_000, 40_000, 2, new UnitAttack(102, 604)))), 4);       // HP
            Check(Match(With(3, Minion(101, -72_000, 40_000, 1, new UnitAttack(5, 604)))), 6);         // attack
            Check(Match(With(3, Minion(101, -72_000, 40_000, 1))), 3);
            Check(Match(With(2, new UnitSnapshot(22, UnitKind.Camp, null, new Vec2(-39_000, 0), Direction.From(new Vec2(0, 1)), 2_000, new UnitAttack(0, 663), CampKind.Shell, CampMode.Returning))), 3);
            Check(Match(With(2, new UnitSnapshot(22, UnitKind.Camp, null, new Vec2(-39_000, 0), Direction.From(new Vec2(0, 1)), 2_000, new UnitAttack(0, 663), CampKind.Shell, CampMode.Kneeling))), 3);
            Check(Match(units.Skip(1).SkipLast(1).ToArray()), 6);                                          // two gone
            Check(Match(units.Append(Minion(120)).Append(Minion(118)).OrderBy(u => u.Id).ToArray()), 18);  // two new
            Check(Match(), 16);
            Check(new MatchSnapshot(1_235, old.Match!.Phase, old.Match.Timers, old.Match.Returns, units), 3);
            Check(new MatchSnapshot(1_234, old.Match.Phase, old.Match.Timers, old.Match.Returns, units, Bag(800, 2, ItemId.Sandals, ItemId.None, ItemId.Pactstone)), 11);
            Check(new MatchSnapshot(1_234, new MatchPhase(MatchStatus.BlueWins), old.Match.Timers, old.Match.Returns, units), 3);
            Check(new MatchSnapshot(1_234, old.Match.Phase, old.Match.Timers.Skip(1).ToArray(), old.Match.Returns, units), 7);
            Check(new MatchSnapshot(1_234, old.Match.Phase, old.Match.Timers, old.Match.Returns.Take(1).ToArray(), units), 5);
        }

        private static BagSnapshot Bag(int spent, int undo, params ItemId[] first) => new BagSnapshot(first.Concat(new ItemId[ItemTable.SlotCount - first.Length]).ToArray(), spent, undo);

        [Fact]
        public void A_bag_arrives_and_a_wrong_one_does_not()
        {
            foreach (var bag in new[] { BagSnapshot.Empty, Bag(MatchSnapshot.MaxNumber, BagSnapshot.MostUndo, ItemTable.All.TakeLast(6).Select(i => i.Id).ToArray()) })
            {
                var sent = Snapshot(600, new MatchSnapshot(0, default, Array.Empty<CampTimerSnapshot>(), Array.Empty<HeroReturn>(), Array.Empty<UnitSnapshot>(), bag));
                Assert.Equal(bag, Read<SnapshotMessage>(Encode(sent)).Match!.Bag);
            }
            foreach (var (bag, why) in new[]
            {
                (Bag(-1, 0), MessageRefusal.OutOfRange), (Bag(MatchSnapshot.MaxNumber + 1, 0), MessageRefusal.OutOfRange), (Bag(0, -1), MessageRefusal.OutOfRange),
                (Bag(0, BagSnapshot.MostUndo + 1), MessageRefusal.OutOfRange), (Bag(0, 0, (ItemId)255), MessageRefusal.UnknownEnum),
                (new BagSnapshot(new ItemId[ItemTable.SlotCount - 1], 0, 0), MessageRefusal.BadCount),
            }) AssertNotSent(why, new MatchSnapshot(0, default, Array.Empty<CampTimerSnapshot>(), Array.Empty<HeroReturn>(), Array.Empty<UnitSnapshot>(), bag));

            // Every reason of the shop has a number of its own on the wire, and comes back from it.
            var reasons = Enum.GetValues<ShopRefusal>().Where(r => r != ShopRefusal.None).ToArray();
            Assert.Equal(reasons, reasons.Select(OrderRefusedMessage.ReasonOf).Distinct().Select(OrderRefusedMessage.ShopReasonOf));
            Assert.Equal(reasons.Select(r => $"{r}"), reasons.Select(r => $"{OrderRefusedMessage.ReasonOf(r)}"));
            Assert.All(Enum.GetValues<OrderRefusal>().Where(r => r < OrderRefusal.NotAtHome || r > OrderRefusal.NothingToUndo), r => Assert.Equal(ShopRefusal.None, OrderRefusedMessage.ShopReasonOf(r)));
        }

        /// <summary>The choices of all six and the hunt. They cost their bytes only when they change.</summary>
        [Fact]
        public void Choices_arrive_as_they_were()
        {
            ChoiceNode?[] nodes = { null, new ChoiceNode(ChoiceSide.Left), new ChoiceNode(ChoiceSide.Right), new ChoiceNode(ChoiceSide.Left, ChoiceSide.Left), new ChoiceNode(ChoiceSide.Left, ChoiceSide.Right), new ChoiceNode(ChoiceSide.Right, ChoiceSide.Left), new ChoiceNode(ChoiceSide.Right, ChoiceSide.Right) };
            MatchSnapshot With(params SpecSnapshot[] specs) => new(1_234, default, Array.Empty<CampTimerSnapshot>(), Array.Empty<HeroReturn>(), Array.Empty<UnitSnapshot>(), specs: specs);
            var old = Snapshot(600, With(new SpecSnapshot[6]));
            for (int first = 0; first < nodes.Length; first++)
            {
                var hunt = default(HuntState).After(new[] { 4, 6 }, false);
                var now = Snapshot(602, With(Enumerable.Range(0, 6).Select(seat => new SpecSnapshot(seat, nodes[(first + seat) % nodes.Length], seat == 1 ? hunt : default)).ToArray()));
                Assert.Equal(nodes[(first + 1) % nodes.Length], now.Match!.Specs[1].Node);
                Assert.Equal(Dump(now), Dump(Read<SnapshotMessage>(Encode(now))));
                var delta = Encode(now.DeltaFrom(old));
                Assert.Equal(Dump(now), Dump(Read<SnapshotMessage>(delta).ApplyTo(old)));
                Assert.InRange(delta.Length, 0, Nothing + 5);
            }
            Assert.Equal(6, old.Match!.Specs.Count);
            AssertNotSent(MessageRefusal.BadCount, With(new SpecSnapshot[5]));
        }

        [Fact]
        public void A_hunt_is_told_by_seat()
        {
            // A Red hunter: her enemies are heroes 1 to 3. A Blue one: 4 to 6.
            var red = new SpecSnapshot(5, null, default(HuntState).After(new[] { 3 }, false));
            Assert.Equal((0, false, false, true), (red.HuntsFinished, red.HasHead(0), red.HasHead(1), red.HasHead(2)));
            var state = default(HuntState).After(new[] { 4, 5, 6 }, false).After(new[] { 5 }, false);
            var blue = new SpecSnapshot(1, null, state);
            Assert.Equal((1, false, true, false), (blue.HuntsFinished, blue.HasHead(0), blue.HasHead(1), blue.HasHead(2)));
            Assert.False(blue.HasHead(3) || blue.HasHead(-1));
        }

        /// <summary>A level gives more HP than the hero was made with. Without the new maximum the codec refuses him, and the server ends the match.</summary>
        [Fact]
        public void A_hero_with_levels_at_full_hp_arrives()
        {
            var world = new WorldState(7, Enumerable.Repeat(JinwooKit.Hero, 6).ToArray()) { Tick = 600 };
            for (int seat = 0; seat < 6; seat++)
            {
                world.Heroes[seat].RaiseTo(2 * seat);
                world.Heroes[seat].Hp = world.Heroes[seat].MaxHp;
            }
            var sent = new SnapshotMessage(600, 0, world.Heroes.Select(h => HeroSnapshot.From(h, 0, 0, isImmune: h.Level == 2)).ToArray(), OwnSnapshot.From(world.Heroes[0], 0, 0));
            var heroes = Read<SnapshotMessage>(Encode(sent)).Heroes;
            Assert.Equal(new[] { 1, 2, 4, 6, 8, 10 }.Select(level => (level, 842 + 38 * level, 842 + 38 * level, level == 2)), heroes.Select(h => (h.Level, h.Hp, h.MaxHp, h.IsImmune)));
        }

        private const int Nothing = 4 + 12 + 1 + 1 + 1 + 1 + 3 + 1 + 1; // header, ticks, no hero, nobody gone, nothing own, a flag, twenty bits, no rampart, no beacon and no field

        [Fact]
        public void Random_fights_survive_the_wire()
        {
            var random = new Random(591);
            SnapshotMessage Next(int tick)
            {
                var units = Enumerable.Range(101, 90).Where(_ => random.Next(4) > 0).Select(id => new UnitSnapshot(id, UnitKind.MeleeMinion + id % 3, (Team)(id % 2),
                    new Vec2(random.Next(4) * 500, random.Next(2)), Direction.From(new Vec2(1, random.Next(3))), random.Next(3),
                    random.Next(3) == 0 ? new UnitAttack(random.Next(2) == 0 ? 0 : 101 + random.Next(90), tick + random.Next(64)) : null));
                return Snapshot(tick, Match(units.ToArray()));
            }
            for (int i = 0; i < 300; i++)
            {
                var old = Next(1_000 + i);
                var now = Next(1_001 + i);
                Assert.Equal(Dump(now), Dump(Read<SnapshotMessage>(Encode(now.DeltaFrom(old))).ApplyTo(Read<SnapshotMessage>(Encode(old)))));
            }
        }

        [Fact]
        public void What_cannot_be_is_refused()
        {
            UnitSnapshot Camp(CampKind? kind = CampKind.Fang, Team? team = null, CampMode mode = CampMode.Calm) =>
                new(21, UnitKind.Camp, team, default, Direction.From(new Vec2(1, 0)), 1, null, kind, mode);
            AssertNotSent(MessageRefusal.BadOrder, Match(Minion(102), Minion(101)));
            AssertNotSent(MessageRefusal.BadOrder, Match(Minion(101), Minion(101)));
            foreach (int id in new[] { 0, 1, 7, 31, 50, 100, 65_536, -1 }) AssertNotSent(MessageRefusal.BadOrder, Match(Minion(id)));
            AssertNotSent(MessageRefusal.Contradiction, Match(Minion(11)));
            AssertNotSent(MessageRefusal.Contradiction, Match(Minion(101, kind: UnitKind.Gate)));
            AssertNotSent(MessageRefusal.Contradiction, Match(Camp(kind: null)));
            AssertNotSent(MessageRefusal.Contradiction, Match(Camp(team: Team.Blue)));
            AssertNotSent(MessageRefusal.UnknownEnum, Match(Camp(kind: (CampKind)4)));
            AssertNotSent(MessageRefusal.UnknownEnum, Match(Camp(mode: (CampMode)5)));
            AssertNotSent(MessageRefusal.OutOfRange, Match(Minion(101, hp: 361)));
            AssertNotSent(MessageRefusal.OutOfRange, Match(Minion(101, hp: -1)));
            AssertNotSent(MessageRefusal.OutOfRange, Match(Minion(101, x: 72_020)));
            foreach (int land in new[] { 599, 664 }) AssertNotSent(MessageRefusal.OutOfRange, Match(Minion(101, attack: new UnitAttack(0, land))));
            foreach (int target in new[] { -1, 7, 65_536 }) AssertNotSent(MessageRefusal.OutOfRange, Match(Minion(101, attack: new UnitAttack(target, 600))));

            var none = Array.Empty<UnitSnapshot>();
            var noTimers = Array.Empty<CampTimerSnapshot>();
            var noReturns = Array.Empty<HeroReturn>();
            foreach (int gold in new[] { -1, MatchSnapshot.MaxNumber + 1 }) AssertNotSent(MessageRefusal.OutOfRange, new MatchSnapshot(gold, default, noTimers, noReturns, none));
            AssertNotSent(MessageRefusal.UnknownEnum, new MatchSnapshot(0, new MatchPhase((MatchStatus)5), noTimers, noReturns, none));
            AssertNotSent(MessageRefusal.OutOfRange, new MatchSnapshot(0, new MatchPhase(MatchStatus.Overtime, Team.Red, 0), noTimers, noReturns, none));
            AssertNotSent(MessageRefusal.OutOfRange, new MatchSnapshot(0, new MatchPhase(MatchStatus.Overtime, null, 1), noTimers, noReturns, none));
            foreach (var (timer, reason) in new[]
            {
                (new CampTimerSnapshot(20, CampTimerKind.Standing, 0), MessageRefusal.OutOfRange),
                (new CampTimerSnapshot(21, CampTimerKind.Unknown, 5), MessageRefusal.Contradiction),
                (new CampTimerSnapshot(21, (CampTimerKind)5, 0), MessageRefusal.UnknownEnum),
                (new CampTimerSnapshot(21, CampTimerKind.Returns, -1), MessageRefusal.OutOfRange),
            }) AssertNotSent(reason, new MatchSnapshot(0, default, new[] { timer }, noReturns, none));
            AssertNotSent(MessageRefusal.OutOfRange, new MatchSnapshot(0, default, noTimers, new[] { new HeroReturn(7, 5) }, none));
            AssertNotSent(MessageRefusal.BadOrder, new MatchSnapshot(0, default, noTimers, new[] { new HeroReturn(2, 5), new HeroReturn(1, 5) }, none));

            void Refused(MessageRefusal reason, AnnouncementMessage bad) => Assert.Equal(reason, MessageCodec.Encode(bad, new byte[100], out _));
            Refused(MessageRefusal.UnknownEnum, new AnnouncementMessage(1, 1, (MatchEventKind)17, 1, 0, null, null, 0));
            Refused(MessageRefusal.UnknownEnum, new AnnouncementMessage(1, 1, MatchEventKind.HeroFell, 1, 0, (Team)2, null, 0));
            Refused(MessageRefusal.OutOfRange, new AnnouncementMessage(1, 0, MatchEventKind.HeroFell, 1, 0, null, null, 0));
            Refused(MessageRefusal.OutOfRange, new AnnouncementMessage(1, 1, MatchEventKind.HeroFell, 65_536, 0, null, null, 0));
            Refused(MessageRefusal.Contradiction, new AnnouncementMessage(1, 1, MatchEventKind.HeroFell, 0, 0, null, null, 0));
            Refused(MessageRefusal.Contradiction, new AnnouncementMessage(1, 1, MatchEventKind.OvertimeStarted, 1, 0, null, null, 0));
        }

        /// <summary>A server can be anybody's. Whatever it sends, the client neither throws nor takes two different messages for the same one.</summary>
        [Fact]
        public void Random_packets_never_throw()
        {
            var random = new Random(2109);
            var old = Snapshot(600, Match(Units()));
            var units = Units();
            units[4] = Minion(102, 5_000, 5_000, 200, new UnitAttack(8_000, 610), UnitKind.RangedMinion, Team.Blue);
            var good = new[] { Encode(old), Encode(Snapshot(602, Match(units.Skip(2).ToArray())).DeltaFrom(old)) };
            var buffer = new byte[MessageCodec.MaxMessageBytes];
            int taken = 0;
            for (int i = 0; i < 100_000; i++)
            {
                var input = (byte[])good[i % 2].Clone();
                // Mostly in the packed part, which is at the end.
                for (int changes = random.Next(1, 4); changes > 0; changes--) input[input.Length - 1 - random.Next(Math.Min(input.Length - 4, random.Next(3) == 0 ? 300 : 60))] = (byte)random.Next(256);
                if (MessageCodec.Decode(input, MessageSender.Server, out var message) != MessageRefusal.None) continue;
                taken++;
                Assert.Equal(MessageRefusal.None, MessageCodec.Encode(message!, buffer, out int length));
                Assert.True(input.AsSpan().SequenceEqual(buffer.AsSpan(0, length)));
                if (message is SnapshotMessage { IsFull: false } delta && delta.BaseTick == old.Tick) Assert.NotNull(delta.ApplyTo(old).Match);
            }
            Assert.True(taken > 5_000, $"{taken}");
        }
    }
}
