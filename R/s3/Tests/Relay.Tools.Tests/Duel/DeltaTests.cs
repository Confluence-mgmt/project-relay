using Relay.Client;
using Relay.DevNet;
using Relay.Protocol;
using Relay.Server;
using Relay.Sim;
using Xunit.Abstractions;

namespace Relay.Tools.Tests
{
    /// <summary>
    /// The real server and the real client, with a hand on the wire between them. A teammate who never acknowledges anything is
    /// sent everything in full, so he is what the player's own picture is compared with.
    /// </summary>
    public class DeltaTests
    {
        private const ulong MatchId = 7;

        private readonly ITestOutputHelper _output;
        private readonly MatchHost _host = new(new MatchSettings { MatchId = MatchId, StartPlayers = 3 });
        private readonly List<(SievedChannel Channel, MatchClient Client)> _players = new();
        private readonly Dictionary<int, SnapshotMessage> _truth = new(); // by tick, as the teammate has it
        private long _now;
        private int _compared;

        public DeltaTests(ITestOutputHelper output) => _output = output;

        private (SievedChannel Channel, MatchClient Client) Join(int seat, LinkConditions? link = null)
        {
            var (near, far) = MemoryChannel.CreatePair(link ?? LinkConditions.Perfect, (ulong)seat + 1);
            _host.Add(far);
            var channel = new SievedChannel(near);
            _players.Add((channel, new MatchClient(channel, MatchId, seat)));
            return _players[^1];
        }

        private void Run(int ms)
        {
            for (long end = _now + ms; _now < end; _now += 5)
            {
                foreach (var (_, client) in _players) client.Update(_now);
                _host.Advance(_now);
                if (_players[1].Client.State.Newest is SnapshotMessage full) _truth[full.Tick] = full;
                Compare(_players[0].Client.State.Newest);
            }
        }

        private void Compare(SnapshotMessage? view)
        {
            if (view == null || !_truth.TryGetValue(view.Tick, out var truth)) return;
            Assert.True(view.IsFull);
            Assert.Equal(truth.Heroes.Select(Text), view.Heroes.Select(Text));
            _compared++;
        }

        private static string Text(HeroSnapshot h) =>
            $"{h.EntityId} {h.Team} {h.Position.X} {h.Position.Y} {h.Facing.X} {h.Facing.Y} {h.Hp} {h.MaxHp} {h.Windup?.CastId} {h.Windup?.TargetId} {h.Windup?.StartTick} {h.Windup?.ReleaseTick}";

        // The red hero walks up and down where blue sees him half of the time.
        private void KeepMoving(MatchClient blue, MatchClient red)
        {
            for (int i = 0; i < 4; i++)
            {
                blue.Move(new Vec2(-3_000 - 1_000 * (i % 2), 0));
                red.Move(new Vec2(i % 2 == 0 ? 6_000 : 15_000, 0));
                Run(1_500);
            }
        }

        private (SievedChannel Channel, MatchClient Client) Start(LinkConditions? link = null)
        {
            var player = Join(0, link);
            var teammate = Join(1);
            teammate.Channel.Outgoing = m => m is not SnapshotAckMessage;
            Join(3);
            _host.World.Heroes[0].Position = new Vec2(-3_000, 0);
            _host.World.Heroes[1].Position = new Vec2(-39_000, 0); // out of the way, and sees nothing
            _host.World.Heroes[3].Position = new Vec2(6_000, 0);
            // On a bad connection the join itself may need a few tries.
            for (int i = 0; i < 30 && player.Client.Status != ClientStatus.Playing; i++) Run(500);
            Assert.Equal(ClientStatus.Playing, player.Client.Status);
            KeepMoving(player.Client, _players[2].Client);
            Assert.All(teammate.Channel.Snapshots, s => Assert.True(s.IsFull));
            return player;
        }

        [Fact]
        public void Recovers_from_a_lost_baseline()
        {
            var (channel, client) = Start();
            var red = _players[2].Client;

            // The usual: a full one every two seconds, and in between only what is different from one that the client has said it has.
            var acknowledged = channel.Acks.ToHashSet();
            var deltas = channel.Snapshots.Where(s => !s.IsFull).ToList();
            Assert.All(deltas, d => Assert.Contains(d.BaseTick, acknowledged));
            Assert.Contains(deltas, d => d.Gone.Contains(4));
            Assert.Contains(deltas, d => d.Heroes.Any(h => h.EntityId == 4));
            var late = channel.Snapshots.Where(s => s.Tick > 60).ToList();
            Assert.InRange(late.Count(s => s.IsFull), late.Count / 30, late.Count / 30 + 1);

            // A full one gets lost. The old one goes on being good, and two seconds later there is a new one.
            int lost = 0, built = channel.Snapshots[^1].BaseTick;
            channel.Incoming = m =>
            {
                if (lost != 0 || m is not SnapshotMessage { IsFull: true } full) return true;
                lost = full.Tick;
                return false;
            };
            channel.Snapshots.Clear();
            KeepMoving(client, red);
            Assert.True(lost > 0);
            Assert.DoesNotContain(channel.Snapshots, s => s.BaseTick == lost);
            Assert.All(channel.Snapshots.Where(s => s.Tick < lost + 60), s => Assert.False(s.IsFull));
            Assert.Equal(lost + 60, channel.Snapshots.First(s => s.IsFull).Tick);
            Assert.Contains(channel.Snapshots, s => !s.IsFull && s.BaseTick == lost + 60);

            // The answers get lost. The server cannot know, so it stays with the one it is sure of. Then one gets through.
            channel.Outgoing = m => m is not SnapshotAckMessage;
            Run(2_500);
            built = channel.Snapshots[^1].BaseTick;
            channel.Snapshots.Clear();
            Run(4_500);
            Assert.All(channel.Snapshots, s => Assert.True(s.IsFull || s.BaseTick == built));
            Assert.Equal(2, channel.Snapshots.Count(s => s.IsFull));
            channel.Outgoing = _ => true;
            Run(300);
            Assert.True(channel.Snapshots[^1].BaseTick > built);

            // The worst case: the server believes that the client has one it never got. It asks, and gets a full one at once.
            int never = 0;
            channel.Incoming = m =>
            {
                if (never != 0 || m is not SnapshotMessage { IsFull: true } full) return true;
                never = full.Tick;
                channel.SendBehindItsBack(new SnapshotAckMessage(never));
                return false;
            };
            channel.Snapshots.Clear();
            channel.Acks.Clear();
            Run(2_500);
            Assert.True(never > 0);
            Assert.Contains(channel.Snapshots, s => s.BaseTick == never);
            Assert.Contains(SnapshotAckMessage.NeedsFull, channel.Acks);
            Assert.InRange(channel.Snapshots.First(s => s.IsFull && s.Tick > never).Tick, never + 1, never + 10);
            Assert.InRange(_host.World.Tick - client.State.Newest!.Tick, 0, 3);
            KeepMoving(client, red);
            Assert.False(channel.Snapshots[^1].IsFull);

            // All along it knew exactly what its teammate knew.
            Assert.True(_compared > 1_000, $"{_compared}");
        }

        [Fact]
        public void A_bad_connection_still_shows_the_right_picture()
        {
            var (channel, client) = Start(new LinkConditions(delayMs: 70, jitterMs: 20, lossPerThousand: 200, reorderPerThousand: 50));
            KeepMoving(client, _players[2].Client);
            KeepMoving(client, _players[2].Client);
            Assert.Contains(channel.Snapshots, s => !s.IsFull);
            Assert.True(_compared > 1_000, $"{_compared}");
        }

        [Fact]
        public void A_made_up_answer_changes_nothing()
        {
            var (channel, client) = Start();
            foreach (int tick in new[] { 0, 1, _host.World.Tick + 1, int.MaxValue, SnapshotAckMessage.NeedsFull, SnapshotAckMessage.NeedsFull })
            {
                for (int i = 0; i < 5; i++) channel.SendBehindItsBack(new SnapshotAckMessage(tick));
                Run(500);
                Assert.Equal(ClientStatus.Playing, client.Status);
                Assert.InRange(_host.World.Tick - client.State.Newest!.Tick, 0, 3);
            }
        }

        /// <summary>Every message comes twice, and the second one late: after newer ones, and after what it builds on was replaced.</summary>
        [Fact]
        public void Doubled_and_late_messages_change_nothing()
        {
            var (channel, client) = Start();
            var held = new Queue<ChannelMessage>();
            channel.AlsoReceive = m =>
            {
                held.Enqueue(new ChannelMessage(m.Lane, m.Payload.ToArray()));
                return held.Count > 50 ? held.Dequeue() : null;
            };
            for (int i = 0; i < 3; i++) KeepMoving(client, _players[2].Client);
            int newest = client.State.Newest!.Tick;
            Assert.InRange(_host.World.Tick - newest, 0, 3);
            Assert.Equal(client.State.Recent.Select(s => s.Tick).Distinct().Order(), client.State.Recent.Select(s => s.Tick));
            // None of the copies made it ask for a full one.
            Assert.DoesNotContain(SnapshotAckMessage.NeedsFull, channel.Acks);
            Assert.Contains(channel.Snapshots, s => !s.IsFull && s.Tick < channel.Snapshots.Max(n => n.Tick) - 60);
            Assert.True(_compared > 1_000, $"{_compared}");
        }

        /// <summary>Six bots who fight each other, on the real map. What the server sends to one player, without the headers of the network.</summary>
        [Fact]
        public void A_player_costs_a_few_kilobytes_a_second()
        {
            const int seconds = 60;
            (double Average, double Worst) PerSecond(bool acknowledges)
            {
                var host = new MatchHost(new MatchSettings { MatchId = MatchId, Seed = 3, StartPlayers = 6, PracticeKit = true, TickLimit = seconds * Simulation.TicksPerSecond });
                var channels = new List<SievedChannel>();
                var bots = new List<DuelPlayer>();
                for (int seat = 0; seat < 6; seat++)
                {
                    var (near, far) = MemoryChannel.CreatePair(LinkConditions.Perfect, (ulong)seat + 1);
                    host.Add(far);
                    channels.Add(new SievedChannel(near) { Outgoing = m => acknowledges || m is not SnapshotAckMessage });
                    bots.Add(new DuelPlayer(new MatchClient(channels[seat], MatchId, seat), 3));
                }
                for (long now = 0; now < 200_000 && host.State != HostState.Done; now += 5)
                {
                    foreach (var bot in bots) bot.Update(now);
                    host.Advance(now);
                }
                Assert.Equal(HostState.Done, host.State);
                double played = (double)host.Result!.Tick / Simulation.TicksPerSecond;
                Assert.True(played > 20, $"{played}");
                return (channels.Average(c => c.BytesIn) / played, channels.Max(c => c.BytesIn) / played);
            }

            var deltas = PerSecond(true);
            var full = PerSecond(false);
            string about = FormattableString.Invariant($"bytes a second: {deltas.Average:0} on average and {deltas.Worst:0} at most, all in full {full.Average:0} and {full.Worst:0}");
            _output.WriteLine(about);
            Assert.True(deltas.Worst < 6_000 && deltas.Average < full.Average, about);
        }

        /// <summary>A connection that remembers what comes and goes, and loses what the test wants.</summary>
        private sealed class SievedChannel : IChannel
        {
            private readonly IChannel _inner;

            public SievedChannel(IChannel inner) => _inner = inner;

            /// <summary>False loses the message.</summary>
            public Func<Message, bool> Incoming { get; set; } = _ => true;
            public Func<Message, bool> Outgoing { get; set; } = _ => true;

            /// <summary>Those that came through.</summary>
            public List<SnapshotMessage> Snapshots { get; } = new();
            public List<int> Acks { get; } = new();
            public long BytesIn { get; private set; }

            /// <summary>Gets each message that came through, and may give one that comes right after it.</summary>
            public Func<ChannelMessage, ChannelMessage?>? AlsoReceive { get; set; }
            private ChannelMessage? _also;

            public ChannelState State => _inner.State;
            public ChannelCloseReason CloseReason => _inner.CloseReason;
            public void Poll(long nowMs) => _inner.Poll(nowMs);
            public void Close() => _inner.Close();
            public void Dispose() => _inner.Dispose();

            public ChannelSendResult Send(ChannelLane lane, ReadOnlySpan<byte> bytes)
            {
                Assert.Equal(MessageRefusal.None, MessageCodec.Decode(bytes, MessageSender.Client, out var message));
                if (!Outgoing(message!)) return ChannelSendResult.Accepted;
                if (message is SnapshotAckMessage ack) Acks.Add(ack.Tick);
                return _inner.Send(lane, bytes);
            }

            public void SendBehindItsBack(Message message)
            {
                var buffer = new byte[MessageCodec.MaxMessageBytes];
                Assert.Equal(MessageRefusal.None, MessageCodec.Encode(message, buffer, out int length));
                _inner.Send(ChannelLane.Unreliable, buffer.AsSpan(0, length));
            }

            public bool TryReceive(out ChannelMessage message)
            {
                if (_also is ChannelMessage also)
                {
                    _also = null;
                    message = also;
                    return true;
                }
                while (_inner.TryReceive(out message))
                {
                    BytesIn += message.Payload.Length;
                    Assert.Equal(MessageRefusal.None, MessageCodec.Decode(message.Payload.Span, MessageSender.Server, out var read));
                    if (!Incoming(read!)) continue;
                    if (read is SnapshotMessage snapshot) Snapshots.Add(snapshot);
                    _also = AlsoReceive?.Invoke(message);
                    return true;
                }
                return false;
            }
        }
    }
}
