#if DEBUG
using System;
using System.Collections.Generic;
using Relay.Protocol;

namespace Relay.Tools
{
    /// <summary>What a lag switch holds back.</summary>
    [Flags]
    public enum Held
    {
        Nothing = 0,
        Sent = 1,
        Received = 2,
        Both = Sent | Received,
    }

    /// <summary>When it holds.</summary>
    public enum HeldWhen
    {
        /// <summary>Again and again, whatever happens.</summary>
        Always = 0,

        /// <summary>When the player starts a Q or R of his own.</summary>
        OwnSkill = 1,

        /// <summary>When he learns of a Q or R of the other one.</summary>
        TheirSkill = 2,
    }

    /// <summary>A trick with the line: for so long nothing goes through, and then everything at once.</summary>
    public sealed record LagSwitch(string Name, Held What, int HoldMs, int EveryMs, HeldWhen When = HeldWhen.Always)
    {
        public static readonly IReadOnlyList<LagSwitch> All = new[]
        {
            new LagSwitch("holds what he sends, 0.3 s of 2", Held.Sent, 300, 2_000),
            new LagSwitch("holds what he sends, 0.8 s of 4", Held.Sent, 800, 4_000),
            new LagSwitch("holds what he receives, 0.3 s of 2", Held.Received, 300, 2_000),
            new LagSwitch("holds what he receives, 0.8 s of 4", Held.Received, 800, 4_000),
            new LagSwitch("holds both, 0.3 s of 2", Held.Both, 300, 2_000),
            new LagSwitch("holds both, 0.8 s of 4", Held.Both, 800, 4_000),
            new LagSwitch("holds what he sends, at his own skill", Held.Sent, 400, 1_000, HeldWhen.OwnSkill),
            new LagSwitch("holds both, at his own skill", Held.Both, 400, 1_000, HeldWhen.OwnSkill),
            new LagSwitch("holds what he sends, at a skill of the other", Held.Sent, 400, 1_000, HeldWhen.TheirSkill),
            new LagSwitch("holds both, at a skill of the other", Held.Both, 400, 1_000, HeldWhen.TheirSkill),
        };
    }

    /// <summary>The client's end of a line with a lag switch in it.</summary>
    internal sealed class SwitchedChannel : IChannel
    {
        private readonly IChannel _line;
        private readonly LagSwitch _switch;
        private readonly int _phaseMs;
        private readonly Queue<(ChannelLane Lane, byte[] Bytes)> _waiting = new Queue<(ChannelLane, byte[])>();
        private long _now, _until, _notBefore;

        public SwitchedChannel(IChannel line, LagSwitch lagSwitch, int phaseMs) => (_line, _switch, _phaseMs) = (line, lagSwitch, phaseMs);

        public ChannelState State => _line.State;
        public ChannelCloseReason CloseReason => _line.CloseReason;

        /// <summary>The player saw a skill start.</summary>
        public void Saw(bool isOwn)
        {
            if (_switch.When != (isOwn ? HeldWhen.OwnSkill : HeldWhen.TheirSkill) || _now < _notBefore) return;
            _until = _now + _switch.HoldMs;
            _notBefore = _now + _switch.EveryMs;
        }

        public void Poll(long nowMs)
        {
            _now = nowMs;
            _line.Poll(nowMs);
            if (Holds(Held.Sent)) return;
            while (_waiting.TryDequeue(out var late)) _line.Send(late.Lane, late.Bytes);
        }

        public ChannelSendResult Send(ChannelLane lane, ReadOnlySpan<byte> message)
        {
            if (!Holds(Held.Sent) || _line.State != ChannelState.Open) return _line.Send(lane, message);
            _waiting.Enqueue((lane, message.ToArray()));
            return ChannelSendResult.Accepted;
        }

        public bool TryReceive(out ChannelMessage message)
        {
            message = default;
            return !Holds(Held.Received) && _line.TryReceive(out message);
        }

        public void Close() => _line.Close();
        public void Dispose() => _line.Dispose();

        private bool Holds(Held what) =>
            (_switch.What & what) != 0 && (_switch.When == HeldWhen.Always ? _now > 1_000 && (_now + _phaseMs) % _switch.EveryMs < _switch.HoldMs : _now < _until);
    }
}
#endif
