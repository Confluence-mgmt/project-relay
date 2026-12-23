using System;

namespace Relay.Sim
{
    public enum MatchStatus
    {
        Playing = 0,

        /// <summary>Tied at 15:00. Still going on, for the ring.</summary>
        Overtime = 1,

        BlueWins = 2,
        RedWins = 3,
        Draw = 4,
    }

    /// <summary>The HP left on one team's structures, 0 for a destroyed one.</summary>
    public readonly struct StructureHp
    {
        public StructureHp(int core, int upperGate, int lowerGate)
        {
            if (core < 0) throw new ArgumentOutOfRangeException(nameof(core));
            if (upperGate < 0) throw new ArgumentOutOfRangeException(nameof(upperGate));
            if (lowerGate < 0) throw new ArgumentOutOfRangeException(nameof(lowerGate));
            Core = core;
            Gates = upperGate + lowerGate;
        }

        public int Core { get; }

        /// <summary>Both gates together.</summary>
        public int Gates { get; }
    }

    /// <summary>Whether a match is over, and who won it (SPEC section 07).</summary>
    public static class MatchResult
    {
        /// <summary>
        /// Ask once at the end of every tick, after all damage and after <see cref="RingProgress.Next"/>, and stop at the
        /// first answer that ends the match. From <see cref="MatchClock.OvertimeTick"/> on, that tick included, nothing may
        /// damage a structure any more, or an old projectile could break the tie.
        /// </summary>
        public static MatchStatus Judge(int tick, StructureHp blue, StructureHp red, RingProgress ring)
        {
            if (tick < 0) throw new ArgumentOutOfRangeException(nameof(tick));

            if (blue.Core == 0 && red.Core == 0) return MatchStatus.Draw;
            if (red.Core == 0) return MatchStatus.BlueWins;
            if (blue.Core == 0) return MatchStatus.RedWins;
            if (tick < MatchClock.OvertimeTick) return MatchStatus.Playing;

            if (blue.Core != red.Core) return blue.Core > red.Core ? MatchStatus.BlueWins : MatchStatus.RedWins;
            if (blue.Gates != red.Gates) return blue.Gates > red.Gates ? MatchStatus.BlueWins : MatchStatus.RedWins;

            if (tick >= MatchClock.DrawTick) return MatchStatus.Draw;
            if (ring.Holder == null || ring.Ticks < RingProgress.CaptureTicks) return MatchStatus.Overtime;
            return ring.Holder == Team.Blue ? MatchStatus.BlueWins : MatchStatus.RedWins;
        }
    }
}
