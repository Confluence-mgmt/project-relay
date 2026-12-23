using System.Collections.Generic;
using Relay.Protocol;
using Relay.Sim;

namespace Relay.Game
{
    /// <summary>The HP bar of one hero. All numbers come from the newest snapshot and from nowhere else (docs/MUST-HOLD.md, line 3).</summary>
    public readonly struct HeroBar
    {
        private HeroBar(HeroSnapshot hero)
        {
            EntityId = hero.EntityId;
            Team = hero.Team;
            Hp = hero.Hp;
            MaxHp = hero.MaxHp;
            RecallStartTick = hero.RecallStartTick;
        }

        public int EntityId { get; }
        public Team Team { get; }
        public int Hp { get; }
        public int MaxHp { get; }

        /// <summary>When he began to go home, null when he does not. Everybody who sees him sees that.</summary>
        public int? RecallStartTick { get; }

        /// <summary>One for each hero the server told about. No bar for one it left out.</summary>
        /// <param name="newest">Null before the first snapshot.</param>
        /// <param name="bars">Emptied first.</param>
        public static void Read(SnapshotMessage newest, List<HeroBar> bars)
        {
            bars.Clear();
            if (newest == null) return;
            for (int i = 0; i < newest.Heroes.Count; i++) bars.Add(new HeroBar(newest.Heroes[i]));
        }

        public static bool TryFind(IReadOnlyList<HeroBar> bars, int entityId, out HeroBar found)
        {
            for (int i = 0; i < bars.Count; i++)
            {
                if (bars[i].EntityId != entityId) continue;
                found = bars[i];
                return true;
            }
            found = default;
            return false;
        }
    }
}
