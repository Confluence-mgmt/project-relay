using System;
using System.Buffers.Binary;
using System.Collections.Generic;
using Relay.Protocol;

namespace Relay.DevNet
{
    /// <summary>
    /// The rules both local-only channels share: connect, acknowledge, resend, order, remove repeats, close.
    /// A subclass only moves datagrams, which may be lost, repeated or reordered.
    /// Not encrypted and not authenticated. Never part of a release build.
    /// </summary>
    /// <remarks>
    /// Datagram: kind (1 byte), connection id (4), then for Unreliable, Reliable, ReliableClose and Ack
    /// a sequence number (4), then the message. Little-endian.
    /// </remarks>
    public abstract class DevChannel : IChannel
    {
        /// <summary>With nothing heard for this long the connection is lost.</summary>
        public const int LostAfterMs = 10_000;

        /// <summary>Reliable messages that may wait to be acknowledged before Send says QueueFull.</summary>
        public const int MaxWaitingReliable = 1024;

        internal const int IdHeader = 5;
        internal const int SequenceHeader = 9;
        internal const int MaxDatagramBytes = SequenceHeader + ChannelLimits.MaxReliableBytes;

        // The first resend. It doubles twice for a message that keeps getting lost, up to 800 ms.
        private const int ResendMs = 200;
        private const int KeepAliveMs = 1000;

        // How far past the oldest unacknowledged message the sender may go, and the receiver will hold.
        private const int Window = 32;

        internal enum Kind : byte
        {
            Hello = 1, Welcome = 2, Ping = 3, Bye = 4, Unreliable = 5, Reliable = 6, ReliableClose = 7, Ack = 8,
        }

        private sealed class Waiting
        {
            public Waiting(uint sequence, byte[] datagram) { Sequence = sequence; Datagram = datagram; }
            public readonly uint Sequence;
            public readonly byte[] Datagram;
            public long SentAt;
            public int Tries;
        }

        private readonly uint _id;
        private readonly bool _startsConnection;
        private readonly Queue<ChannelMessage> _inbox = new Queue<ChannelMessage>();
        private readonly List<Waiting> _waiting = new List<Waiting>();

        // Reliable messages that came before an older one. Null stands for the other side's close.
        private readonly Dictionary<uint, byte[]?> _early = new Dictionary<uint, byte[]?>();

        private uint _nextReliableOut, _nextReliableIn, _nextUnreliableOut, _nextUnreliableIn;
        private long _lastHeard, _lastSent;
        private bool _polled, _heard, _helloSent, _disposed;

        private protected DevChannel(uint id, bool startsConnection)
        {
            _id = id;
            _startsConnection = startsConnection;
        }

        public ChannelState State { get; private set; } = ChannelState.Connecting;

        public ChannelCloseReason CloseReason { get; private set; }

        internal uint Id => _id;

        private protected long Now { get; private set; }

        /// <summary>Hands one datagram to the network. The array is never changed afterwards.</summary>
        private protected abstract void Transmit(byte[] datagram);

        /// <summary>Gives every datagram that has arrived by <see cref="Now"/> to <see cref="OnDatagram"/>.</summary>
        private protected abstract void Pump();

        /// <summary>Frees what the subclass holds. Called once.</summary>
        private protected virtual void Release() { }

        public void Poll(long nowMs)
        {
            if (_disposed) return;
            if (!_polled)
            {
                _polled = true;
                _lastHeard = _lastSent = nowMs;
            }
            else if (nowMs < Now)
            {
                throw new ArgumentOutOfRangeException(nameof(nowMs), "Time went back.");
            }
            Now = nowMs;

            Pump();
            if (State == ChannelState.Closed) return;

            if (_heard)
            {
                _heard = false;
                _lastHeard = nowMs;
            }
            else if (nowMs - _lastHeard >= LostAfterMs)
            {
                Finish(ChannelCloseReason.Lost);
                return;
            }

            if (State == ChannelState.Connecting)
            {
                if (_startsConnection && (!_helloSent || nowMs - _lastSent >= ResendMs))
                {
                    _helloSent = true;
                    SendControl(Kind.Hello);
                }
                return;
            }

            SendDueReliable();
            if (nowMs - _lastSent >= KeepAliveMs) SendControl(Kind.Ping);
        }

        public ChannelSendResult Send(ChannelLane lane, ReadOnlySpan<byte> message)
        {
            if (lane != ChannelLane.Reliable && lane != ChannelLane.Unreliable) throw new ArgumentOutOfRangeException(nameof(lane));
            if (message.IsEmpty) throw new ArgumentException("A message needs at least one byte.", nameof(message));
            if (State != ChannelState.Open) return ChannelSendResult.NotOpen;
            if (message.Length > ChannelLimits.MaxBytes(lane)) return ChannelSendResult.TooLarge;

            if (lane == ChannelLane.Unreliable)
            {
                SendNow(Build(Kind.Unreliable, _nextUnreliableOut, message));
                unchecked { _nextUnreliableOut++; }
                return ChannelSendResult.Accepted;
            }

            if (_waiting.Count >= MaxWaitingReliable) return ChannelSendResult.QueueFull;
            AddReliable(Kind.Reliable, message);
            return ChannelSendResult.Accepted;
        }

        public bool TryReceive(out ChannelMessage message) => _inbox.TryDequeue(out message);

        public void Close()
        {
            if (State == ChannelState.Connecting)
            {
                if (_helloSent) SendControl(Kind.Bye);
                Finish(ChannelCloseReason.Local);
            }
            else if (State == ChannelState.Open)
            {
                _inbox.Clear();
                State = ChannelState.Closing;
                CloseReason = ChannelCloseReason.Local;
                AddReliable(Kind.ReliableClose, default);
            }
        }

        public void Dispose()
        {
            if (_disposed) return;
            SendControl(Kind.Bye);
            if (State != ChannelState.Closed) Finish(ChannelCloseReason.Local);
            _inbox.Clear();
            _disposed = true;
            Release();
        }

        /// <summary>Reads one datagram. Anything malformed or for another connection is ignored.</summary>
        internal void OnDatagram(ReadOnlySpan<byte> datagram)
        {
            if (_disposed || !TryReadHeader(datagram, out var kind, out var id) || id != _id) return;

            if (kind == Kind.Bye)
            {
                if (State != ChannelState.Closed) Finish(ChannelCloseReason.Remote);
                return;
            }

            uint sequence = 0;
            if (kind >= Kind.Unreliable)
            {
                if (datagram.Length < SequenceHeader) return;
                sequence = BinaryPrimitives.ReadUInt32LittleEndian(datagram.Slice(IdHeader));
                datagram = datagram.Slice(SequenceHeader);
            }

            if (State == ChannelState.Closed)
            {
                // The other side may have missed the answer to its last messages. Answer again so it can finish.
                if ((kind == Kind.Reliable || kind == Kind.ReliableClose) && Ahead(sequence, _nextReliableIn) < 0) SendAck(sequence);
                return;
            }

            _heard = true;
            if (State == ChannelState.Connecting) State = ChannelState.Open;

            switch (kind)
            {
                case Kind.Hello:
                    SendControl(Kind.Welcome);
                    break;
                case Kind.Unreliable:
                    if (datagram.IsEmpty || datagram.Length > ChannelLimits.MaxUnreliableBytes) return;
                    if (State != ChannelState.Open || Ahead(sequence, _nextUnreliableIn) < 0) return;
                    unchecked { _nextUnreliableIn = sequence + 1; }
                    _inbox.Enqueue(new ChannelMessage(ChannelLane.Unreliable, datagram.ToArray()));
                    break;
                case Kind.Reliable:
                    if (datagram.IsEmpty || datagram.Length > ChannelLimits.MaxReliableBytes) return;
                    OnReliable(sequence, datagram, false);
                    break;
                case Kind.ReliableClose:
                    OnReliable(sequence, datagram, true);
                    break;
                case Kind.Ack:
                    OnAck(sequence);
                    break;
            }
        }

        internal static bool TryReadHeader(ReadOnlySpan<byte> datagram, out Kind kind, out uint id)
        {
            kind = default;
            id = 0;
            if (datagram.Length < IdHeader || datagram[0] < (byte)Kind.Hello || datagram[0] > (byte)Kind.Ack) return false;
            kind = (Kind)datagram[0];
            id = BinaryPrimitives.ReadUInt32LittleEndian(datagram.Slice(1));
            return true;
        }

        internal static byte[] BuildControl(Kind kind, uint id)
        {
            var datagram = new byte[IdHeader];
            datagram[0] = (byte)kind;
            BinaryPrimitives.WriteUInt32LittleEndian(datagram.AsSpan(1), id);
            return datagram;
        }

        private void OnReliable(uint sequence, ReadOnlySpan<byte> message, bool isClose)
        {
            var ahead = Ahead(sequence, _nextReliableIn);
            if (ahead >= Window) return;
            SendAck(sequence);
            if (ahead < 0 || _early.ContainsKey(sequence)) return;

            _early.Add(sequence, isClose ? null : message.ToArray());
            while (_early.Remove(_nextReliableIn, out var next))
            {
                unchecked { _nextReliableIn++; }
                if (next == null)
                {
                    Finish(ChannelCloseReason.Remote);
                    return;
                }
                if (State == ChannelState.Open) _inbox.Enqueue(new ChannelMessage(ChannelLane.Reliable, next));
            }
        }

        private void OnAck(uint sequence)
        {
            for (var i = 0; i < _waiting.Count; i++)
            {
                if (_waiting[i].Sequence != sequence) continue;
                _waiting.RemoveAt(i);
                break;
            }
            if (State == ChannelState.Closing && _waiting.Count == 0) Finish(ChannelCloseReason.Local);
        }

        private void AddReliable(Kind kind, ReadOnlySpan<byte> message)
        {
            var added = new Waiting(_nextReliableOut, Build(kind, _nextReliableOut, message));
            unchecked { _nextReliableOut++; }
            _waiting.Add(added);
            if (InWindow(added)) SendWaiting(added);
        }

        private void SendDueReliable()
        {
            foreach (var next in _waiting)
            {
                if (!InWindow(next)) break;
                if (next.Tries == 0 || Now - next.SentAt >= ResendMs << Math.Min(next.Tries - 1, 2)) SendWaiting(next);
            }
        }

        private bool InWindow(Waiting item) => Ahead(item.Sequence, _waiting[0].Sequence) < Window;

        private void SendWaiting(Waiting item)
        {
            item.SentAt = Now;
            item.Tries++;
            SendNow(item.Datagram);
        }

        private void Finish(ChannelCloseReason reason)
        {
            State = ChannelState.Closed;
            if (CloseReason == ChannelCloseReason.None) CloseReason = reason;
            _waiting.Clear();
            _early.Clear();
        }

        private void SendAck(uint sequence) => SendNow(Build(Kind.Ack, sequence, default));

        private void SendControl(Kind kind) => SendNow(BuildControl(kind, _id));

        private void SendNow(byte[] datagram)
        {
            _lastSent = Now;
            Transmit(datagram);
        }

        private byte[] Build(Kind kind, uint sequence, ReadOnlySpan<byte> message)
        {
            var datagram = new byte[SequenceHeader + message.Length];
            datagram[0] = (byte)kind;
            BinaryPrimitives.WriteUInt32LittleEndian(datagram.AsSpan(1), _id);
            BinaryPrimitives.WriteUInt32LittleEndian(datagram.AsSpan(IdHeader), sequence);
            message.CopyTo(datagram.AsSpan(SequenceHeader));
            return datagram;
        }

        // Still right when the numbers wrap around.
        private static int Ahead(uint sequence, uint from) => unchecked((int)(sequence - from));
    }
}
