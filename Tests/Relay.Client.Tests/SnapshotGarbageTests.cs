using Relay.Protocol;
using Relay.Sim;
using Xunit.Abstractions;

namespace Relay.Client.Tests
{
    /// <summary>T-151: reading a snapshot makes nothing new on the heap, and nothing of an older one is left in it.</summary>
    public class SnapshotGarbageTests
    {
        private readonly ITestOutputHelper _output;

        public SnapshotGarbageTests(ITestOutputHelper output) => _output = output;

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
        [Fact]
        public void Nothing_of_an_older_one_is_left()
        {
            var fight = new RecordedFight(HeroKind.Jinwoo, 80, true);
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
                if (state.Apply((SnapshotMessage)pooled!)) applied++;
                state.TryTakeAck(out _);
                foreach (var shown in state.Recent) Assert.Equal(truth[shown.Tick], Say(shown));
                if (state.Newest is { } newest && random.Next(40) == 0) kept.Add((newest.Tick, newest.Copy()));
            }

            // What a delta builds on is there for sure: the server only builds on what this client has said it has.
            foreach (var (_, bytes) in fight.Heard.Where(m => IsSnapshot(m.Bytes)))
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
