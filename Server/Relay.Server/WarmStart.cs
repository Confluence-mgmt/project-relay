#if RELAY_DEV
using System;
using Relay.DevNet;
using Relay.Protocol;
using Relay.Sim;

namespace Relay.Server
{
    /// <summary>
    /// .NET compiles a method when it is first used, and on the first tick of a match that is nearly all of them: about 100 ms in which nothing else
    /// goes on. So the first ticks are played before anybody can join, in a match of the same kind that is then thrown away.
    /// </summary>
    internal static class WarmStart
    {
        public const int Ticks = 300;

        private const int FrameMs = 17;

        /// <param name="like">The match that will be played. Nothing of it is touched, not even its seed.</param>
        /// <returns>How many ticks were played. Fewer than <see cref="Ticks"/> when something was wrong, which the real match will say.</returns>
        public static int Play(MatchSettings like)
        {
            var host = new MatchHost(new MatchSettings { StartPlayers = 1, Seed = like.Seed ^ 1, Map = like.Map, Heroes = like.Heroes, Bots = like.Bots });
            var (client, server) = MemoryChannel.CreatePair(LinkConditions.Perfect, 1);
            host.Add(server);
            var buffer = new byte[MessageCodec.MaxMessageBytes];
            bool hasJoined = false;
            int sequence = 0;
            for (long now = 0; host.World.Tick < Ticks && now < 4L * Ticks * 1000 / Simulation.TicksPerSecond; now += FrameMs)
            {
                client.Poll(now);
                if (!hasJoined && client.State == ChannelState.Open)
                {
                    Send(new JoinMessage(GameVersion.Build, GameVersion.RulesHash, 1, SeatToken.For(0)));
                    hasJoined = true;
                }
                while (client.TryReceive(out var bytes))
                {
                    // As a real one: it answers, so that deltas are made too, and it plays.
                    if (MessageCodec.Decode(bytes.Payload.Span, MessageSender.Server, out var message) != MessageRefusal.None || !(message is SnapshotMessage { IsFull: true } full)) continue;
                    Send(new SnapshotAckMessage(full.Tick));
                    Send(new CommandMessage(1, new[] { new CommandIntent(++sequence, 0, Verb.Move, 0, 0, 0) }));
                }
                host.Advance(now);
            }
            client.Dispose();
            return host.World.Tick;

            void Send(Message message)
            {
                if (MessageCodec.Encode(message, buffer, out int length) == MessageRefusal.None) client.Send(ChannelLane.Reliable, buffer.AsSpan(0, length));
            }
        }
    }
}
#endif
