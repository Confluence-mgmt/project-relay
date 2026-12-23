using System;

namespace Relay.Protocol
{
    /// <summary>
    /// One connection to one other side. Everything happens inside the caller's own calls: no threads, no callbacks.
    /// Call <see cref="Poll"/> every tick, then <see cref="TryReceive"/> until it returns false.
    /// Not safe to use from two threads at once.
    /// Dispose drops the connection at once, so reliable messages still on their way may be lost. To end cleanly,
    /// call <see cref="Close"/>, poll until <see cref="ChannelState.Closed"/>, then dispose.
    /// </summary>
    public interface IChannel : IDisposable
    {
        ChannelState State { get; }

        /// <summary>Why the channel is closing or closed. <see cref="ChannelCloseReason.None"/> before that.</summary>
        ChannelCloseReason CloseReason { get; }

        /// <summary>
        /// Moves traffic in and out. Time in milliseconds comes from the caller, from any starting point,
        /// and may never go back. Still allowed, and harmless, once closed.
        /// </summary>
        void Poll(long nowMs);

        /// <summary>
        /// Sends one whole message. The bytes are copied. Only works while <see cref="ChannelState.Open"/>.
        /// An empty message is a mistake in the caller and throws. Every other refusal is the return value.
        /// </summary>
        ChannelSendResult Send(ChannelLane lane, ReadOnlySpan<byte> message);

        /// <summary>
        /// Takes the next message that has arrived. Messages that came in before the other side closed can
        /// still be read afterwards. After this side calls <see cref="Close"/> there is nothing left to read.
        /// </summary>
        bool TryReceive(out ChannelMessage message);

        /// <summary>
        /// Stops sending and receiving, and drops what was not read. Reliable messages already accepted still go
        /// out, so keep polling until <see cref="ChannelState.Closed"/>. Does nothing if already closing or closed.
        /// </summary>
        void Close();
    }

    /// <summary>The two ways to send. There is no promised order between one lane and the other.</summary>
    public enum ChannelLane : byte
    {
        /// <summary>May be lost. Never repeated and never older than one already received.</summary>
        Unreliable = 0,

        /// <summary>Arrives exactly once and in order, for as long as the connection lives.</summary>
        Reliable = 1,
    }

    /// <summary>A channel only ever moves forward through these.</summary>
    public enum ChannelState : byte
    {
        Connecting = 0,
        Open = 1,

        /// <summary>This side called Close and accepted reliable messages are still going out. May be skipped.</summary>
        Closing = 2,
        Closed = 3,
    }

    public enum ChannelCloseReason : byte
    {
        None = 0,

        /// <summary>This side closed it.</summary>
        Local = 1,

        /// <summary>The other side closed it.</summary>
        Remote = 2,

        /// <summary>The other side could not be reached, or stopped answering.</summary>
        Lost = 3,
    }

    public enum ChannelSendResult : byte
    {
        /// <summary>Taken. On the unreliable lane this does not mean it will arrive.</summary>
        Accepted = 0,
        NotOpen = 1,

        /// <summary>Over the lane's limit in <see cref="ChannelLimits"/>.</summary>
        TooLarge = 2,

        /// <summary>Too many reliable messages are waiting for the other side. This one was not taken.</summary>
        QueueFull = 3,
    }

    /// <summary>Largest message on each lane. The same for every channel, so a message that fits one fits all.</summary>
    public static class ChannelLimits
    {
        /// <summary>SPEC section 39: ordinary datagrams start at a safe payload of 1,100 bytes.</summary>
        public const int MaxUnreliableBytes = 1100;

        /// <summary>For full baselines at join and recovery.</summary>
        public const int MaxReliableBytes = 16 * 1024;

        public static int MaxBytes(ChannelLane lane) =>
            lane == ChannelLane.Reliable ? MaxReliableBytes : MaxUnreliableBytes;
    }

    /// <summary>One received message. The payload belongs to the receiver and is not reused.</summary>
    public readonly struct ChannelMessage
    {
        public ChannelMessage(ChannelLane lane, ReadOnlyMemory<byte> payload)
        {
            Lane = lane;
            Payload = payload;
        }

        public ChannelLane Lane { get; }

        public ReadOnlyMemory<byte> Payload { get; }
    }
}
