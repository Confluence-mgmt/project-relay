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
    /// Counts what the combat events say: casts, blocks and damage of each seat. The server keeps one of the truth and one of
    /// what it told each team, and every bot player keeps his own, so that comparing two shows whether both know the same.
    /// It decides nothing.
    /// </summary>
    public sealed class MatchTally
    {
        private readonly int[] _casts = new int[WorldState.SeatCount * AbilitySlots.Count];
        private readonly int[] _blocks = new int[WorldState.SeatCount];
        private readonly int[] _paidGuards = new int[WorldState.SeatCount];
        private readonly bool[] _isGuardFresh = new bool[WorldState.SeatCount];
        private readonly int[] _damage = new int[WorldState.SeatCount];

        /// <summary>Leaves out what is not the doing of a hero, or for a block, did not hit one.</summary>
        public void Add(CombatEventMessage e)
        {
            switch (e.Kind)
            {
                case SimEventKind.CastStarted when IsHero(e.SourceId):
                    _casts[(e.SourceId - 1) * AbilitySlots.Count + e.Amount]++;
                    if (e.Amount == (int)AbilitySlot.W) _isGuardFresh[e.SourceId - 1] = true;
                    break;
                case SimEventKind.Blocked when IsHero(e.TargetId):
                    _blocks[e.TargetId - 1]++;
                    if (_isGuardFresh[e.TargetId - 1]) _paidGuards[e.TargetId - 1]++;
                    _isGuardFresh[e.TargetId - 1] = false;
                    break;
                case SimEventKind.Damage when IsHero(e.SourceId):
                case SimEventKind.Executed when IsHero(e.SourceId): _damage[e.SourceId - 1] += e.Amount; break;
            }
        }

        private static bool IsHero(int entityId) => entityId >= 1 && entityId <= WorldState.SeatCount;

        /// <summary>How often this seat used the button.</summary>
        public int Casts(int seat, AbilitySlot slot) => _casts[seat * AbilitySlots.Count + (int)slot];

        /// <summary>How many hits this seat blocked.</summary>
        public int Blocks(int seat) => _blocks[seat];

        /// <summary>How many of its guards blocked anything. One that is held can block many hits.</summary>
        public int PaidGuards(int seat) => _paidGuards[seat];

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
        /// What the server prints at the end of a match, about all of it.
        /// </summary>
        public string FinalLine(int tick, IEnumerable<int> hp, FinishMessage result) =>
            string.Create(CultureInfo.InvariantCulture, $"final tick {tick} hp {string.Join(',', hp)} {this} {result.Outcome} {result.Reason}");

        /// <summary>
        /// The same as far as one player knows it, with "-" for the HP of a hero he does not see. The duel passes when each player
        /// prints what <see cref="MatchHost.FinalLineOf"/> says about his team.
        /// </summary>
        public string FinalLine(SnapshotMessage last, FinishMessage result)
        {
            var hp = Enumerable.Range(1, WorldState.SeatCount).Select(id => last.Find(id)?.Hp.ToString(CultureInfo.InvariantCulture) ?? "-");
            return string.Create(CultureInfo.InvariantCulture, $"final tick {last.Tick} hp {string.Join(',', hp)} {this} {result.Outcome} {result.Reason}");
        }
    }
}
