using System;

namespace Relay.Sim
{
    /// <summary>The three camps of each half, with the numbers the map uses for their places.</summary>
    public enum CampKind
    {
        /// <summary>Bites what is next to it.</summary>
        Fang = 1,

        /// <summary>Slams the ground around itself, after a tell.</summary>
        Shell = 2,

        /// <summary>Shoots a bolt that flies straight on.</summary>
        Ember = 3,
    }

    /// <summary>The fixed numbers of the camps (SPEC section 09, rulings R82, R83 and R89).</summary>
    public sealed class CampNumbers
    {
        /// <summary>00:10.</summary>
        public const int FirstSpawnTick = 10 * Simulation.TicksPerSecond;

        /// <summary>From its own death to its return.</summary>
        public const int RespawnTicks = 90 * Simulation.TicksPerSecond;

        /// <summary>4 s, half-open: a hit on tick 100 counts up to tick 219.</summary>
        public const int DamageMemoryTicks = 4 * Simulation.TicksPerSecond;

        /// <summary>1 s. Each tick without a valid target takes one, and with the last one it goes home.</summary>
        public const int PatienceTicks = Simulation.TicksPerSecond;

        /// <summary>This many ticks in a row with a valid target give all of its patience back. Fewer give nothing.</summary>
        public const int CalmDownTicks = 2 * Simulation.TicksPerSecond;

        /// <summary>
        /// The ring around its home, to the middle of a hero. Exactly this far is still inside. Only from in there can it be hurt and held, as with
        /// the leash of League's camps.
        /// </summary>
        public const int LeashMm = 4_000;

        /// <summary>A perfect block brings it to its knees, from the next tick on for this long.</summary>
        public const int KneelTicks = 2 * Simulation.TicksPerSecond;

        /// <summary>What it takes meanwhile, from everyone.</summary>
        public const int KneelingTakenBp = 2 * DamageFormula.FullBp;

        /// <summary>After it stands up again it starts no attack for this long.</summary>
        public const int RecoverTicks = 15;

        public const int ChaseMmPerSec = 3_000;
        public const int ReturnMmPerSec = 6_000;

        /// <summary>What a kill gives back, in percent of the killer's maximum HP.</summary>
        public const int KillHealPercent = 12;

        /// <summary>
        /// The section gives none. At this width a hero who keeps moving 2 m away from it is missed, and one who sees the bolt leave has time to
        /// step aside from about 5 m on.
        /// </summary>
        public const int BoltWidthMm = 200;

        private static readonly CampNumbers Fang = new CampNumbers(2_400, 40, 60, 2_200, 15, 0, landMm: 2_800);
        private static readonly CampNumbers Shell = new CampNumbers(2_700, 60, 90, 3_000, 21, 0);
        private static readonly CampNumbers Ember = new CampNumbers(3_000, 50, 75, 6_000, 15, 12_000);

        private CampNumbers(int maxHp, int damage, int periodTicks, int reachMm, int tellTicks, int boltMmPerSec, int landMm = 0)
        {
            MaxHp = maxHp;
            Damage = damage;
            PeriodTicks = periodTicks;
            ReachMm = reachMm;
            TellTicks = tellTicks;
            BoltMmPerSec = boltMmPerSec;
            LandMm = landMm == 0 ? reachMm : landMm;
        }

        public int MaxHp { get; }
        public int Damage { get; }

        /// <summary>From the start of one attack to the earliest start of the next, and from the first hit it takes to its first attack.</summary>
        public int PeriodTicks { get; }

        /// <summary>It starts an attack from this near, center to center. For the slam also the radius, for the bolt also how far it flies.</summary>
        public int ReachMm { get; }

        /// <summary>A bite still lands from this far.</summary>
        public int LandMm { get; }

        /// <summary>From the start of the attack until it lands or its shot leaves. It stands still meanwhile.</summary>
        public int TellTicks { get; }

        /// <summary>Zero for a camp that does not shoot.</summary>
        public int BoltMmPerSec { get; }

        public static CampNumbers Of(CampKind kind)
        {
            switch (kind)
            {
                case CampKind.Fang: return Fang;
                case CampKind.Shell: return Shell;
                case CampKind.Ember: return Ember;
                default: throw new ArgumentOutOfRangeException(nameof(kind));
            }
        }

        /// <summary>The HP of the hero who killed a camp, after the reward. A hero who is dead by then stays dead.</summary>
        /// <param name="isShared">Heroes of both teams killed it at the same moment, so each gets half (ruling R41).</param>
        public static int HpAfterKill(int hp, int maxHp, bool isShared = false)
        {
            if (maxHp <= 0) throw new ArgumentOutOfRangeException(nameof(maxHp));
            if (hp < 0 || hp > maxHp) throw new ArgumentOutOfRangeException(nameof(hp));
            int percent = isShared ? KillHealPercent / 2 : KillHealPercent;
            return hp == 0 ? 0 : (int)Math.Min(maxHp, hp + (long)maxHp * percent / 100);
        }
    }
}
