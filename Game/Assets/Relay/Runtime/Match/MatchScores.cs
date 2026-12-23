using Relay.Protocol;
using Relay.Sim;

namespace Relay.Game
{
    /// <summary>One row of the table. Null is what the server has not told: it is shown as unknown and never guessed.</summary>
    public struct ScoreLine
    {
        /// <summary>As this player saw it last, and at the end as it was.</summary>
        public int? Rank;

        public int? Takedowns, Deaths, Assists, LastHits, Damage, Gold;
    }

    /// <summary>The numbers of all six, one line for each seat. They come from the server's table, and the ranks of the match from the snapshots.</summary>
    public sealed class MatchScores
    {
        private readonly ScoreLine[] lines = new ScoreLine[WorldState.SeatCount];
        private ScoresMessage read;

        public ref readonly ScoreLine Of(int seat) => ref lines[seat];

        public void Forget()
        {
            System.Array.Clear(lines, 0, lines.Length);
            read = null;
        }

        /// <summary>Call it every frame.</summary>
        /// <param name="table">Null before the server has said it.</param>
        public void Read(SnapshotMessage newest, ScoresMessage table)
        {
            for (int i = 0; i < newest.Heroes.Count; i++) lines[newest.Heroes[i].EntityId - EntityIds.FirstHero].Rank = newest.Heroes[i].Rank;
            if (table == null || table == read) return;
            read = table;
            for (int seat = 0; seat < lines.Length; seat++)
            {
                ScoreEntry entry = table.Seats[seat];
                ref ScoreLine line = ref lines[seat];
                line.Takedowns = entry.Takedowns;
                line.Deaths = entry.Deaths;
                line.Assists = entry.Assists;
                line.LastHits = entry.LastHits;
                if (!(entry.Final is FinalScore final)) continue;
                line.Rank = final.Rank;
                line.Damage = final.Damage;
                line.Gold = final.Gold;
            }
        }
    }
}
