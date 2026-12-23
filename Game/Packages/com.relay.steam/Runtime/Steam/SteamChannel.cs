using System;
using System.Collections.Generic;
using Relay.Protocol;

namespace Relay.Steam
{
    /// <summary>
    /// One connection over Steam. It behaves like every <see cref="IChannel"/>, and also knows who the other side is. From <see cref="SteamHub"/>.
    /// Whether the other side is still there is watched by Steam, so a program that is not polled for a while does not lose its connections.
    /// </summary>
    public sealed class SteamChannel : IChannel
    {
        /// <summary>So long Close waits for what is still on its way.</summary>
        public const long ClosingMs = 5_000;

        // Those that wait in here for the reader. The rest stays with Steam.
        private const int MostUnread = 1024;

        // In one go, also of those that are thrown away: whoever sends nonsense faster than we read may not hold us up. The last time is longer, for what was said before a goodbye.
        private const int MostAtOnce = 1024, MostAtTheEnd = 100_000;

        private readonly SteamHub _hub;
        private readonly Queue<ChannelMessage> _unread = new Queue<ChannelMessage>();
        private long _nowMs = long.MinValue, _closeAt, _newestUnreliable;
        private bool _hasLine = true;

        internal SteamChannel(SteamHub hub, uint line, ulong other, bool isIncoming) => (_hub, Line, Other, IsIncoming) = (hub, line, other, isIncoming);

        /// <summary>The Steam number of the other side. Steam vouches for it as soon as the channel is open.</summary>
        public ulong Other { get; }

        /// <summary>What Steam calls this connection.</summary>
        public uint Line { get; }
        internal bool IsIncoming { get; }
        internal bool IsTaken { get; set; }

        public ChannelState State { get; private set; } = ChannelState.Connecting;
        public ChannelCloseReason CloseReason { get; private set; }

        public void Poll(long nowMs)
        {
            if (nowMs < _nowMs) throw new ArgumentOutOfRangeException(nameof(nowMs), "Time never goes back.");
            _nowMs = nowMs;
            if (State == ChannelState.Closed) return;
            _hub.Pump();
            if (State == ChannelState.Open) Read(MostAtOnce, MostUnread);
            if (State != ChannelState.Closing) return;
            if (_closeAt == 0) _closeAt = nowMs + ClosingMs;
            if (_hub.Network.BytesWaiting(Line) == 0 || nowMs >= _closeAt) End(CloseReason, isGentle: true);
        }

        public ChannelSendResult Send(ChannelLane lane, ReadOnlySpan<byte> message)
        {
            if (message.IsEmpty) throw new ArgumentException("An empty message says nothing.", nameof(message));
            if (State != ChannelState.Open) return ChannelSendResult.NotOpen;
            if (message.Length > ChannelLimits.MaxBytes(lane)) return ChannelSendResult.TooLarge;
            return _hub.Network.Send(Line, message, lane == ChannelLane.Reliable) switch
            {
                SteamSent.Accepted => ChannelSendResult.Accepted,
                // Of the unreliable ones nobody is promised anything, so one that finds no room is just a lost one.
                SteamSent.Full => lane == ChannelLane.Reliable ? ChannelSendResult.QueueFull : ChannelSendResult.Accepted,
                _ => ChannelSendResult.NotOpen,
            };
        }

        public bool TryReceive(out ChannelMessage message)
        {
            if (_unread.Count == 0 && State == ChannelState.Open) Read(MostAtOnce, 1);
            return _unread.TryDequeue(out message);
        }

        public void Close()
        {
            if (State == ChannelState.Closing || State == ChannelState.Closed) return;
            _unread.Clear();
            if (State == ChannelState.Connecting) End(ChannelCloseReason.Local, isGentle: false);
            else (State, CloseReason) = (ChannelState.Closing, ChannelCloseReason.Local);
        }

        public void Dispose()
        {
            _unread.Clear();
            End(State == ChannelState.Closed || State == ChannelState.Closing ? CloseReason : ChannelCloseReason.Local, isGentle: false);
        }

        internal void On(SteamChange change)
        {
            switch (change.State)
            {
                case SteamLineState.Open when State == ChannelState.Connecting:
                    // Steam does not let such a one through. If it ever does, we do not.
                    if (!change.IsSafe || change.Other != Other)
                    {
                        End(ChannelCloseReason.Lost, isGentle: false);
                        break;
                    }
                    State = ChannelState.Open;
                    _hub.IsOpen(this);
                    break;
                case SteamLineState.ClosedByOther:
                case SteamLineState.Broken:
                    // What he said before he went can still be read.
                    if (State == ChannelState.Open) Read(MostAtTheEnd, int.MaxValue);
                    End(State == ChannelState.Closing ? CloseReason : change.State == SteamLineState.ClosedByOther ? ChannelCloseReason.Remote : ChannelCloseReason.Lost, isGentle: false);
                    break;
            }
        }

        /// <param name="most">So many from Steam, good or bad.</param>
        /// <param name="room">Until so many wait for the reader.</param>
        private void Read(int most, int room)
        {
            for (int i = 0; i < most && _unread.Count < room && _hub.Network.TryReceive(Line, out var message); i++)
            {
                var lane = message.IsReliable ? ChannelLane.Reliable : ChannelLane.Unreliable;
                // The same limits as for our own. Whoever sends more is not our program.
                if (message.Payload.Length == 0 || message.Payload.Length > ChannelLimits.MaxBytes(lane)) continue;
                if (!message.IsReliable)
                {
                    // Steam hands them out as they come. Ours never go back in time.
                    if (message.Number <= _newestUnreliable) continue;
                    _newestUnreliable = message.Number;
                }
                _unread.Enqueue(new ChannelMessage(lane, message.Payload));
            }
        }

        private void End(ChannelCloseReason why, bool isGentle)
        {
            (State, CloseReason) = (ChannelState.Closed, why);
            if (!_hasLine) return;
            _hasLine = false;
            _hub.Network.Close(Line, isGentle);
            _hub.Forget(this);
        }
    }
}
