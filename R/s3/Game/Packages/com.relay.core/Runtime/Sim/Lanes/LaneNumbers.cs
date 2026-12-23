using System;

namespace Relay.Sim
{
    /// <summary>The fixed numbers of minions, gates and cores (SPEC section 07, the HP of a gate in ruling R80).</summary>
    public sealed class LaneNumbers
    {
        /// <summary>Every attack takes this long from its start until it lands or the shot leaves (SPEC section 38).</summary>
        public const int WindupTicks = 6;

        /// <summary>Along the road, after a target and back to the road.</summary>
        public const int MarchMmPerSec = 4_000;

        /// <summary>How far a minion looks for a target, center to center, also to a structure.</summary>
        public const int LookMm = 6_000;

        /// <summary>A minion helps an allied hero who is hurt this near to it.</summary>
        public const int HelpMm = 5_000;

        /// <summary>Straight from where the pursuit began. Exactly this far still goes on.</summary>
        public const int PursuitMm = 7_000;

        /// <summary>2 s, half-open: a hit on tick 100 counts up to tick 159.</summary>
        public const int HelpTicks = 2 * Simulation.TicksPerSecond;

        /// <summary>An enemy minion this near to a structure lets basics do full damage to it.</summary>
        public const int EscortMm = 9_000;

        /// <summary>What a basic does to a structure without an escort, in basis points.</summary>
        public const int UnescortedBp = 1_500;

        private static readonly LaneNumbers Melee = new LaneNumbers(360, 26, 39, 1_400, 350);
        private static readonly LaneNumbers Ranged = new LaneNumbers(230, 32, 45, 5_000, 350, 15_000);
        private static readonly LaneNumbers Ram = new LaneNumbers(850, 65, 60, 3_000, 350, structureFactor: 2);
        private static readonly LaneNumbers Gate = new LaneNumbers(2_400, 145, 30, 9_000, 2_000, 20_000, canBeBlocked: false);
        private static readonly LaneNumbers Core = new LaneNumbers(4_500, 175, 30, 9_000, 3_000, 20_000, canBeBlocked: false);

        private LaneNumbers(int maxHp, int damage, int periodTicks, int reachMm, int radiusMm, int shotMmPerSec = 0,
            int structureFactor = 1, bool canBeBlocked = true)
        {
            MaxHp = maxHp;
            Damage = damage;
            PeriodTicks = periodTicks;
            ReachMm = reachMm;
            RadiusMm = radiusMm;
            ShotMmPerSec = shotMmPerSec;
            StructureFactor = structureFactor;
            CanBeBlocked = canBeBlocked;
        }

        public int MaxHp { get; }
        public int Damage { get; }

        /// <summary>From the start of one attack to the earliest start of the next.</summary>
        public int PeriodTicks { get; }

        /// <summary>To the center of a unit, to the surface of a structure (SPEC section 38).</summary>
        public int ReachMm { get; }

        public int RadiusMm { get; }

        /// <summary>Zero for an attack that lands at once.</summary>
        public int ShotMmPerSec { get; }

        /// <summary>Damage to gates and cores is this many times as high.</summary>
        public int StructureFactor { get; }

        /// <summary>A perfect W can stop it.</summary>
        public bool CanBeBlocked { get; }

        /// <summary>Only for the three minions, the gate and the core.</summary>
        public static LaneNumbers Of(UnitKind kind)
        {
            switch (kind)
            {
                case UnitKind.MeleeMinion: return Melee;
                case UnitKind.RangedMinion: return Ranged;
                case UnitKind.SiegeRam: return Ram;
                case UnitKind.Gate: return Gate;
                case UnitKind.Core: return Core;
                default: throw new ArgumentOutOfRangeException(nameof(kind));
            }
        }

        public static bool IsMinion(UnitKind kind) =>
            kind == UnitKind.MeleeMinion || kind == UnitKind.RangedMinion || kind == UnitKind.SiegeRam;

        public static bool IsStructure(UnitKind kind) => kind == UnitKind.Gate || kind == UnitKind.Core;
    }
}
