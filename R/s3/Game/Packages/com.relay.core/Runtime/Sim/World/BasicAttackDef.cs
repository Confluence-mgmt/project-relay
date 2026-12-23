using System;

namespace Relay.Sim
{
    /// <summary>The fixed numbers of a hero's basic attack (SPEC section 11).</summary>
    public sealed class BasicAttackDef
    {
        public BasicAttackDef(int damage, int rangeMm, int periodTicks, int windupTicks, int projectileSpeedMmPerSec)
        {
            if (damage <= 0) throw new ArgumentOutOfRangeException(nameof(damage));
            if (rangeMm <= 0) throw new ArgumentOutOfRangeException(nameof(rangeMm));
            if (windupTicks < 0) throw new ArgumentOutOfRangeException(nameof(windupTicks));
            if (periodTicks <= windupTicks) throw new ArgumentOutOfRangeException(nameof(periodTicks), "The period must be longer than the windup.");
            if (projectileSpeedMmPerSec < 0) throw new ArgumentOutOfRangeException(nameof(projectileSpeedMmPerSec));
            Damage = damage;
            RangeMm = rangeMm;
            PeriodTicks = periodTicks;
            WindupTicks = windupTicks;
            ProjectileSpeedMmPerSec = projectileSpeedMmPerSec;
        }

        public int Damage { get; }

        /// <summary>Center to center.</summary>
        public int RangeMm { get; }

        /// <summary>From the start of one attack to the earliest start of the next.</summary>
        public int PeriodTicks { get; }

        /// <summary>From the start of an attack to its release.</summary>
        public int WindupTicks { get; }

        /// <summary>Zero means contact: the hit lands on the release tick. Otherwise a <see cref="FollowingShot"/> leaves on it.</summary>
        public int ProjectileSpeedMmPerSec { get; }

        internal void WriteTo(StateHasher hasher)
        {
            hasher.Add(Damage);
            hasher.Add(RangeMm);
            hasher.Add(PeriodTicks);
            hasher.Add(WindupTicks);
            hasher.Add(ProjectileSpeedMmPerSec);
        }
    }
}
