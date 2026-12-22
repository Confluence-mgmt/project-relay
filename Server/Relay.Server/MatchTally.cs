using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using Relay.Protocol;
using Relay.Sim;

namespace Relay.Server
{
    /// <summary>
    /// Counts what the combat events say: casts, blocks and damage of each seat. The server and every bot player keep one of
    /// their own, so that comparing two shows whether both know the same. It decides nothing.
    /// </summary>
    public sealed class MatchTally
    {
        private readonly int[] _casts = new int[WorldState.SeatCount * AbilitySlots.Count];
        private readonly int[] _blocks = new int[WorldState.SeatCount];
        private readonly int[] _damage = new int[WorldState.SeatCount];

        public void Add(CombatEventMessage e)
        {
            switch (e.Kind)
            {
                case SimEventKind.CastStarted: _casts[(e.SourceId - 1) * AbilitySlots.Count + e.Amount]++; break;
                case SimEventKind.Blocked: _blocks[e.TargetId - 1]++; break;
                case SimEventKind.Damage:
                case SimEventKind.Executed: _damage[e.SourceId - 1] += e.Amount; break;
            }
        }

        /// <summary>How often this seat used the button.</summary>
        public int Casts(int seat, AbilitySlot slot) => _casts[seat * AbilitySlots.Count + (int)slot];

        /// <summary>How many hits this seat blocked.</summary>
        public int Blocks(int seat) => _blocks[seat];

        /// <summary>HP this seat took from others, an execute included.</summary>
        public int Damage(int seat) => _damage[seat];

        /// <summary>By seat. Casts are Q/W/E/R.</summary>
        public override string ToString()
        {
            var text = new StringBuilder("casts ");
            for (int seat = 0; seat < WorldState.SeatCount; seat++)
            {
                if (seat > 0) text.Append(',');
                text.AppendJoin('/', _casts.Skip(seat * AbilitySlots.Count).Take(AbilitySlots.Count));
            }
            return text.Append(" blocks ").AppendJoin(',', _blocks).Append(" damage ").AppendJoin(',', _damage).ToString();
        }

        /// <summary>
        /// What the server and each player print at the end of a match. The duel passes when all these lines are the same.
        /// </summary>
        public string FinalLine(int tick, IEnumerable<int> hp, FinishMessage result) =>
            string.Create(CultureInfo.InvariantCulture, $"final tick {tick} hp {string.Join(',', hp)} {this} {result.Outcome} {result.Reason}");
    }
}
