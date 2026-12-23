using System.Collections.Generic;
using Relay.Protocol;
using Relay.Sim;

namespace Relay.Game
{
    /// <summary>What a hero did in this match. Null is what the server has not told: it is shown as unknown and never guessed.</summary>
    public struct ScoreLine
    {
        /// <summary>As this player saw it last.</summary>
        public int? Rank;

        public int? Takedowns, Deaths, Assists, LastHits;

        /// <summary>To heroes.</summary>
        public int? Damage;

        /// <summary>Everything he earned.</summary>
        public int? Gold;
    }

    /// <summary>The numbers of all six, one line for each seat.</summary>
    public sealed class MatchScores
    {
        /// <summary>Nobody can have died before this tick, so whoever comes until then misses no death.</summary>
        public const int NobodyDeadBefore = 5 * Simulation.TicksPerSecond;

        private readonly ScoreLine[] lines = new ScoreLine[WorldState.SeatCount];
        private bool hasBegun;

        public IReadOnlyList<ScoreLine> Lines => lines;

        public ref readonly ScoreLine Of(int seat) => ref lines[seat];

        public void Forget()
        {
            System.Array.Clear(lines, 0, lines.Length);
            hasBegun = false;
        }

        /// <summary>Everybody hears of every death (ruling R92).</summary>
        public void Hear(AnnouncementMessage told)
        {
            if (told.Kind == MatchEventKind.HeroFell && EntityIds.IsHero(told.UnitId)) lines[told.UnitId - EntityIds.FirstHero].Deaths++;
        }

        /// <summary>Call it every frame, after the announcements.</summary>
        public void Read(SnapshotMessage newest)
        {
            if (!hasBegun)
            {
                hasBegun = true;
                // Whoever comes later does not know how often anybody has died.
                if (newest.Tick < NobodyDeadBefore)
                    for (int i = 0; i < lines.Length; i++) lines[i].Deaths ??= 0;
            }
            for (int i = 0; i < newest.Heroes.Count; i++) lines[newest.Heroes[i].EntityId - EntityIds.FirstHero].Rank = newest.Heroes[i].Rank;
        }
    }
}
