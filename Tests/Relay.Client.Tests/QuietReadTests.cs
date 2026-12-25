using Relay.Protocol;
using Relay.Sim;
using Xunit.Abstractions;

namespace Relay.Client.Tests
{
    /// <summary>T-151: reading a snapshot makes nothing new on the heap, and nothing of an older one is left in it.</summary>
    public class QuietReadTests
    {
        private readonly ITestOutputHelper _output;

        public QuietReadTests(ITestOutputHelper output) => _output = output;

        private static bool IsSnapshot(byte[] message) => message[1] == (byte)MessageType.Snapshot;

        /// <summary>Everything a snapshot says, in words: whatever anybody adds to one is in it too.</summary>
        private static string Say(object? said)
        {
            if (said == null) return "-";
            var type = said.GetType();
            if (type.IsPrimitive || type.IsEnum || said is string or Vec2 or Direction) return $"{said}";
            if (said is System.Collections.IEnumerable list) return $"[{string.Join(", ", list.Cast<object>().Select(Say))}]";
            return $"({string.Join(" ", type.GetProperties().Where(p => p.GetIndexParameters().Length == 0).Select(p => $"{p.Name}={Say(p.GetValue(said))}"))})";
        }

        /// <summary>A real fight again, to a client that only reads. After the first seconds a snapshot makes 0 bytes, a full one and what changed alike.</summary>
        [Theory]
        [InlineData(false)]
        [InlineData(true)] // with walls
        public void Reading_makes_no_garbage(bool hasUltimates)
        {
            var fight = new RecordedFight(HeroKind.Braum, 80, hasUltimates);
            var (made, read) = Play(fight);
            _output.WriteLine($"{made} bytes for {read} snapshots");
            Assert.True(read > 800);
            Assert.Equal(0, made);
        }

        private static (long Made, int Read) Play(RecordedFight fight)
        {
            long made = 0;
            int read = 0;
            // The first time everything is compiled.
            for (int round = 0; round < 2; round++)
            {
                var channel = new Line();
                var client = new MatchClient(channel, 7, 0);
                (made, read) = (0, 0);
                long now = 0;
                foreach (var (at, bytes) in fight.Heard)
                {
                    if (!IsSnapshot(bytes) && bytes[1] != (byte)MessageType.Seat) continue;
                    channel.Next = bytes;
                    long before = GC.GetAllocatedBytesForCurrentThread();
                    client.Update(now = Math.Max(now, at));
                    if (at < 1_000 * RecordedFight.WarmSeconds) continue;
                    made += GC.GetAllocatedBytesForCurrentThread() - before;
                    read++;
                }
            }
            return (made, read);
        }

        /// <summary>
        /// The same fight on a bad line: some are lost, some come late or twice. What the client shows is always what somebody reads who makes everything anew, also
        /// in the older ones that it still shows, and in a copy that somebody kept.
        /// </summary>
        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public void Nothing_of_an_older_one_is_left(bool isRealFight)
        {
            var heard = isRealFight ? new RecordedFight(HeroKind.Jinwoo, 80, true).Heard.Where(m => IsSnapshot(m.Bytes)).Select(m => m.Bytes).ToList() : MadeUp();
            var state = new ClientState(7);
            var random = new RandomStream(3, "line");
            var truth = new Dictionary<int, string>();
            var fulls = new Dictionary<int, SnapshotMessage>();
            var kept = new List<(int Tick, SnapshotMessage Copy)>();
            var late = new Queue<byte[]>();
            int applied = 0;

            void Hear(byte[] bytes)
            {
                Assert.Equal(MessageRefusal.None, MessageCodec.Decode(bytes, MessageSender.Server, out var fresh));
                var mine = (SnapshotMessage)fresh!;
                if (mine.IsFull) fulls[mine.Tick] = mine;
                truth[mine.Tick] = Say(mine.IsFull ? mine : mine.ApplyTo(fulls[mine.BaseTick]));
                Assert.Equal(MessageRefusal.None, MessageCodec.Decode(bytes, MessageSender.Server, Pool(state), out var pooled));
                bool isNew = state.Newest == null || mine.Tick > state.Newest.Tick;
                Assert.Equal(isNew, state.Apply((SnapshotMessage)pooled!));
                if (isNew) applied++;
                state.TryTakeAck(out _);
                foreach (var shown in state.Recent) Assert.Equal(truth[shown.Tick], Say(shown));
                if (state.Newest is { } newest && random.Next(40) == 0) kept.Add((newest.Tick, newest.Copy()));
            }

            // What a delta builds on is there for sure: the server only builds on what this client has said it has.
            foreach (var bytes in heard)
            {
                MessageCodec.Decode(bytes, MessageSender.Server, out var message);
                bool isFull = ((SnapshotMessage)message!).IsFull;
                int luck = isFull ? 9 : random.Next(10);
                if (luck == 0) continue; // lost
                if (luck == 1) late.Enqueue(bytes);
                else Hear(bytes);
                if (luck == 2) Hear(bytes); // twice
                if (late.Count > 2) Hear(late.Dequeue());
            }
            Assert.True(applied > 700, $"{applied}");
            Assert.True(kept.Count > 10);
            Assert.All(kept, k => Assert.Equal(truth[k.Tick], Say(k.Copy)));
            Assert.True(Pool(state).Made < 30, $"{Pool(state).Made} were made, so some never came back");
        }

        /// <summary>Snapshots in which everything there is comes and goes, also what no fight of a minute has. Full ones, and between them what changed.</summary>
        private static List<byte[]> MadeUp()
        {
            var random = new RandomStream(9, "made-up");
            var all = new List<byte[]>();
            SnapshotMessage? full = null;
            var world = new WorldState(1, Enumerable.Repeat(JinwooKit.Practice, WorldState.SeatCount).ToArray());
            Vec2 Place() => new(random.Next(40_001) - 20_000, random.Next(20_001) - 10_000);
            Vec2 Way() => random.Next(2) == 0 ? new Vec2(Direction.Scale, 0) : new Vec2(0, -Direction.Scale);
            bool Now(int oneIn) => random.Next(oneIn) == 0;
            for (int tick = 2; tick < 2_400; tick += 2)
            {
                world.Tick = tick;
                var me = world.Heroes[0];
                me.Position = Place();
                me.Order = Now(3) ? OrderKind.Move : OrderKind.None;
                me.MoveGoal = me.Order == OrderKind.Move ? Place() : null;
                me.Statuses = Enumerable.Range(0, random.Next(4)).Select(i => new Status(StatusKind.Slow, 4, 100 + i, tick + 9)).ToArray();
                me.Shields = Enumerable.Range(0, random.Next(3)).Select(i => new Shield(10 + i, tick + 9)).ToArray();
                me.DamageBuff = Now(3) ? new DamageBuff(500, tick + 5) : null;
                me.Guard = Now(3) ? new GuardWindow(tick + 5, me.Facing) : null;
                me.Cast = Now(3) ? new ActiveCast(tick, AbilitySlot.Q, tick, me.Facing) : null;
                var heroes = world.Heroes.Where(h => h.Seat == 0 || Now(2)).Select(h => HeroSnapshot.From(h, 0, 0, Now(4))).ToArray();
                var units = Enumerable.Range(0, 30).Where(_ => Now(2)).Select(i => new UnitSnapshot(EntityIds.FirstMinion + i, UnitKind.MeleeMinion, i % 2 == 0 ? Team.Blue : Team.Red, new Vec2(1_000 * i, 0), me.Facing, 1 + random.Next(300),
                    Now(3) ? new UnitAttack(1, tick + 4) : null)).ToArray();
                var phase = Now(2) ? new MatchPhase(MatchStatus.Overtime, Now(2) ? Team.Red : Team.Blue, 1 + random.Next(100)) : new MatchPhase(MatchStatus.Playing);
                var timers = Enumerable.Range(0, 6).Where(_ => Now(2)).Select(i => new CampTimerSnapshot(EntityIds.FirstCamp + i, CampTimerKind.Returns, tick + 100)).ToArray();
                var dead = Enumerable.Range(1, 6).Where(_ => Now(3)).Select(id => new HeroReturn(id, tick + 60)).ToArray();
                var match = Now(30) ? null : new MatchSnapshot(random.Next(5_000), phase, timers, dead, units,
                    new BagSnapshot(Enumerable.Range(0, ItemTable.SlotCount).Select(_ => Now(2) ? ItemId.None : ItemTable.All[0].Id).ToArray(), random.Next(3), random.Next(3)));
                bool isKneeling = Now(2);
                var smith = Now(3) ? null : new SmithSnapshot(true, isKneeling ? 2 : 1, isKneeling || Now(2) ? null : Way(), Now(2) ? new SmithReturnSnapshot(2, Place(), Way(), tick + 9) : null,
                    Enumerable.Range(1, isKneeling ? random.Next(4) : 0).Select(id => new SmithClaimSnapshot(id, tick - 1, Now(2) ? SmithLane.Upper : null)).ToArray(),
                    Now(3) ? new SmithRamsSnapshot(SmithLane.Lower, tick + 90, 2) : null, Now(3) ? new SmithRamsSnapshot(SmithLane.Upper, tick + 90, 1) : null);
                var walls = Enumerable.Range(0, random.Next(4)).Select(i => new RampartSnapshot(Team.Red, new Vec2(1_000 * i, 0), Way(), 5_000, 500, tick, tick + 75)).ToArray();
                var now = new SnapshotMessage(tick, tick, heroes, OwnSnapshot.From(me, tick, 0), match, walls, smith);
                // A server only says what changed about a match that the older one has too.
                bool isFull = full == null || tick % 40 == 0 || full.Match == null != (match == null);
                if (isFull) full = now;
                var buffer = new byte[MessageCodec.MaxMessageBytes];
                Assert.Equal(MessageRefusal.None, MessageCodec.Encode(isFull ? now : now.DeltaFrom(full!), buffer, out int length));
                all.Add(buffer[..length]);
            }
            return all;
        }

        private static SnapshotPool Pool(ClientState state) =>
            (SnapshotPool)typeof(ClientState).GetProperty("Pool", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!.GetValue(state)!;

        /// <summary>One message after the other, as fast as somebody asks.</summary>
        private sealed class Line : IChannel
        {
            public byte[]? Next;
            public ChannelState State => ChannelState.Open;
            public ChannelCloseReason CloseReason => default;
            public void Poll(long nowMs) { }
            public ChannelSendResult Send(ChannelLane lane, ReadOnlySpan<byte> message) => ChannelSendResult.Accepted;

            public bool TryReceive(out ChannelMessage message)
            {
                message = Next == null ? default : new ChannelMessage(ChannelLane.Unreliable, Next);
                bool isThere = Next != null;
                Next = null;
                return isThere;
            }

            public void Close() { }
            public void Dispose() { }
        }
    }
}
