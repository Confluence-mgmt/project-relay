using System;

namespace Relay.Sim
{
    /// <summary>
    /// When the Smith comes, strikes and goes (SPEC section 10, docs/design/PACE.md). Everything except the warning counts from his spawn.
    /// </summary>
    public static class SmithClock
    {
        /// <summary>The warning comes this long before he does.</summary>
        public const int WarnTicks = 15 * Simulation.TicksPerSecond;

        /// <summary>He is gone on this tick. A claim that is not done one tick earlier is too late.</summary>
        public const int StayTicks = 44 * Simulation.TicksPerSecond;

        public const int WindupTicks = 1 * Simulation.TicksPerSecond;

        /// <summary>The last part of a windup, in which the line no longer turns.</summary>
        public const int LockTicks = 14;

        /// <summary>From the block to the return.</summary>
        public const int ReturnTicks = 14;

        /// <summary>Two seconds. A claim that starts on tick 100 is done on tick 160.</summary>
        public const int ClaimTicks = 2 * Simulation.TicksPerSecond;

        /// <summary>02:30, 05:30, 08:30, and 11:30 as the last (ruling R5).</summary>
        private const int FirstSpawnTick = 150 * Simulation.TicksPerSecond;
        internal const int PeriodTicks = 180 * Simulation.TicksPerSecond;
        private const int LastSpawnTick = 690 * Simulation.TicksPerSecond;

        /// <summary>The first windup starts at 4 s, then one every 8 s, five in all (ruling R84).</summary>
        private const int FirstWindup = 4 * Simulation.TicksPerSecond;
        internal const int WindupPeriod = 8 * Simulation.TicksPerSecond;
        private const int LastWindup = 36 * Simulation.TicksPerSecond;

        /// <summary>His strikes leave from here to there, one every <see cref="WindupPeriod"/>, counted from his coming.</summary>
        internal const int FirstStrike = FirstWindup + WindupTicks, LastStrike = LastWindup + WindupTicks;

        internal static int SpawnOf(int visit) => FirstSpawnTick + visit * PeriodTicks;

        public static bool IsSpawn(int tick)
        {
            if (tick < 0) throw new ArgumentOutOfRangeException(nameof(tick));
            return tick >= FirstSpawnTick && tick <= LastSpawnTick && (tick - FirstSpawnTick) % PeriodTicks == 0;
        }

        /// <summary>Which of his visits this tick belongs to, or came after: 0 for the first, 3 for the last.</summary>
        internal static int VisitAt(int tick) => (Math.Clamp(tick, FirstSpawnTick, LastSpawnTick) - FirstSpawnTick) / PeriodTicks;

        public static bool IsWarning(int tick)
        {
            if (tick < 0) throw new ArgumentOutOfRangeException(nameof(tick));
            return IsSpawn(tick + WarnTicks);
        }

        /// <summary>Ticks since the latest spawn, null before the first.</summary>
        internal static int? Age(int tick)
        {
            if (tick < 0) throw new ArgumentOutOfRangeException(nameof(tick));
            if (tick < FirstSpawnTick) return null;
            return tick < LastSpawnTick ? (tick - FirstSpawnTick) % PeriodTicks : tick - LastSpawnTick;
        }

        /// <summary>Ticks since the start of a windup, the tick of the release included. Null between windups.</summary>
        internal static int? WindupAge(int age)
        {
            if (age < FirstWindup || age > LastWindup + WindupTicks) return null;
            int since = (age - FirstWindup) % WindupPeriod;
            return since <= WindupTicks ? since : (int?)null;
        }
    }
}
