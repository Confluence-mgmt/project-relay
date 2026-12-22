using System;

namespace Relay.Sim
{
    /// <summary>The fixed numbers of one hero (SPEC section 11). Never changes during a match, so states may share it.</summary>
    public sealed class HeroDef
    {
        /// <summary>Test values. The real roster arrives as content in Phase 2.</summary>
        public static readonly HeroDef Jinwoo = new HeroDef(1200, 5500, 500, new BasicAttackDef(100, 2000, 30, 6, 0));

        public HeroDef(int maxHp, int speedMmPerSec, int radiusMm, BasicAttackDef basic)
        {
            if (maxHp <= 0) throw new ArgumentOutOfRangeException(nameof(maxHp));
            if (speedMmPerSec <= 0) throw new ArgumentOutOfRangeException(nameof(speedMmPerSec));
            if (radiusMm <= 0) throw new ArgumentOutOfRangeException(nameof(radiusMm));
            MaxHp = maxHp;
            SpeedMmPerSec = speedMmPerSec;
            RadiusMm = radiusMm;
            Basic = basic ?? throw new ArgumentNullException(nameof(basic));
        }

        public int MaxHp { get; }

        /// <summary>At 30 ticks a second this is also the speed in thirtieths of a millimetre per tick (ruling R9).</summary>
        public int SpeedMmPerSec { get; }

        public int RadiusMm { get; }
        public BasicAttackDef Basic { get; }

        internal void WriteTo(StateHasher hasher)
        {
            hasher.Add(MaxHp);
            hasher.Add(SpeedMmPerSec);
            hasher.Add(RadiusMm);
            Basic.WriteTo(hasher);
        }
    }
}
