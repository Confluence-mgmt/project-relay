using Relay.Protocol;
using Relay.Sim;

namespace Relay.Protocol.Tests.Messages
{
    public class MysticSnapshotTests
    {
        private static readonly BeaconSnapshot Mine = new(Team.Blue, true, new Vec2(4_000, -300), 90, 210), Theirs = new(Team.Red, false, new Vec2(-4_000, 300), 101, 221);
        private static readonly ResonanceSnapshot Field = new(Team.Red, new Vec2(1_234, 5_678), 3_000, 80, 30, 171);

        private static SnapshotMessage Snapshot(MysticSnapshot? mystic, int tick = 100, AbilitySlot? cast = null)
        {
            var hero = new WorldState(1, Enumerable.Repeat(MiraKit.Practice, 6).ToArray()).Heroes[0];
            hero.Abilities[2] = new AbilityState(0, 400, 90);
            if (cast.HasValue) hero.Cast = new ActiveCast(1, cast.Value, 94, Direction.From(new Vec2(1, 0)));
            return new SnapshotMessage(tick, 0, new[] { HeroSnapshot.From(hero, 0, 0) }, OwnSnapshot.From(hero, cast.HasValue ? 1 : 0, 0), mystic: mystic);
        }

        private static byte[] Encode(Message message)
        {
            var buffer = new byte[MessageCodec.MaxMessageBytes];
            Assert.Equal(MessageRefusal.None, MessageCodec.Encode(message, buffer, out int length));
            return buffer.AsSpan(0, length).ToArray();
        }

        private static SnapshotMessage Sent(SnapshotMessage message)
        {
            Assert.Equal(MessageRefusal.None, MessageCodec.Decode(Encode(message), MessageSender.Server, out var read));
            return (SnapshotMessage)read!;
        }

        [Fact]
        public void Everything_gets_through()
        {
            var read = Sent(Snapshot(new MysticSnapshot(new[] { Mine, Theirs }, new[] { Field }))).Mystic;
            Assert.Equal(new[] { Mine, Theirs }, read.Beacons);
            Assert.Equal(new[] { Field }, read.Resonances);
            Assert.Empty(Sent(Snapshot(null)).Mystic.Beacons);
            // Nothing there costs one byte.
            Assert.Equal(18 + 25, Encode(Snapshot(new MysticSnapshot(new[] { Mine }, new[] { Field }))).Length - Encode(Snapshot(null)).Length);

            // All of it is in every delta.
            var old = Snapshot(new MysticSnapshot(new[] { Mine }, new[] { Field }));
            var now = Snapshot(new MysticSnapshot(new[] { Theirs }, Array.Empty<ResonanceSnapshot>()), 102);
            Assert.Equal(new[] { Theirs }, Sent(now.DeltaFrom(old)).ApplyTo(old).Mystic.Beacons);
        }

        /// <summary>With a beacon of his own that stands, E is ready, whatever its cooldown. With one of a friend it is not.</summary>
        [Fact]
        public void The_button_of_a_beacon()
        {
            foreach (var (beacon, isReady) in new[] { (Mine, true), (Theirs, false), (new BeaconSnapshot(Team.Blue, false, default, 90, 210), false), (new BeaconSnapshot(Team.Blue, true, default, 100, 220), false) })
            {
                var snapshot = Snapshot(new MysticSnapshot(new[] { beacon }, Array.Empty<ResonanceSnapshot>()));
                Assert.Equal(isReady ? new AbilityState(1, 400, 0) : new AbilityState(0, 400, 90), snapshot.ButtonOf(MiraKit.Practice, AbilitySlot.E));
                Assert.Equal(snapshot.Own!.Abilities[0], snapshot.ButtonOf(MiraKit.Practice, AbilitySlot.Q));
                Assert.Equal(snapshot.Own.Abilities[2], snapshot.ButtonOf(KiteKit.Practice, AbilitySlot.E));
            }
        }

        /// <summary>One that is only announced counts while her own E still holds her, because it stands before she is free (ruling R138).</summary>
        [Fact]
        public void The_button_while_the_beacon_is_coming()
        {
            var coming = new BeaconSnapshot(Team.Blue, true, default, 100, 220);
            foreach (var (slot, isReady) in new[] { (AbilitySlot.E, true), (AbilitySlot.Q, false), ((AbilitySlot?)null, false) })
            {
                var snapshot = Snapshot(new MysticSnapshot(new[] { coming }, Array.Empty<ResonanceSnapshot>()), cast: slot);
                Assert.Equal(isReady ? 1 : 0, snapshot.ButtonOf(MiraKit.Practice, AbilitySlot.E).Charges);
            }
        }

        [Fact]
        public void Refusals_name_a_reason()
        {
            var good = Snapshot(new MysticSnapshot(new[] { Mine }, new[] { Field }));
            int counts = Encode(good).Length - (18 + 25) - 1, beacon = counts + 1, field = beacon + 18;
            foreach (byte count in new byte[] { 0x71, 0x17 }) Refused(MessageRefusal.BadCount, counts, count);
            foreach (int place in new[] { beacon, beacon + 1, field }) Refused(MessageRefusal.UnknownEnum, place, 2);
            foreach (var (place, value) in new[] { (beacon + 2, 72_001), (beacon + 6, -40_001), (beacon + 10, -1), (beacon + 14, 90), (beacon + 14, 100),
                (field + 1, 72_001), (field + 5, 40_001), (field + 9, 0), (field + 9, 20_001), (field + 13, -1), (field + 17, 0), (field + 21, 80), (field + 21, 100) })
                Refused(MessageRefusal.OutOfRange, place, BitConverter.GetBytes(value));
            var many = Enumerable.Repeat(Mine, MysticSnapshot.Most + 1).ToArray();
            Assert.Equal(MessageRefusal.BadCount, MessageCodec.Encode(Snapshot(new MysticSnapshot(many, new[] { Field })), new byte[MessageCodec.MaxMessageBytes], out _));

            void Refused(MessageRefusal why, int at, params byte[] patch)
            {
                var bytes = Encode(good);
                patch.CopyTo(bytes, at);
                Assert.Equal((at, why), (at, MessageCodec.Decode(bytes, MessageSender.Server, out _)));
            }
        }
    }
}
