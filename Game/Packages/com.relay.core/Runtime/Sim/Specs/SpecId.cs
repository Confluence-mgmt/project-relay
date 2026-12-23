using System;

namespace Relay.Sim
{
    /// <summary>The two specs of each hero (docs/design/TREES.md). The numbers go into the state and into messages, so they never change.</summary>
    public enum SpecId
    {
        /// <summary>The plain hero, before 2:15.</summary>
        None = 0,

        IronBody = 1,
        KillingBlow = 2,
        Warrior = 3,
        Vanguard = 4,
        Hunter = 5,
        Longbow = 6,
        Flood = 7,
        Lance = 8,
        HitAndRun = 9,
        Executioner = 10,
        Battlemage = 11,
        Healer = 12,
    }

    /// <summary>The two upgrades of each spec. The numbers never change.</summary>
    public enum UpgradeId
    {
        /// <summary>Before 6:15.</summary>
        None = 0,

        Mountain = 1,
        Reversal = 2,
        NoEscape = 3,
        Next = 4,
        Shieldsplitter = 5,
        Relentless = 6,
        WarCry = 7,
        Unbreakable = 8,
        TwinArrow = 9,
        BloodTrail = 10,
        Nail = 11,
        EagleEye = 12,
        Riptide = 13,
        Dam = 14,
        SecondLance = 15,
        LongLance = 16,
        Patience = 17,
        Slip = 18,
        Arc = 19,
        Bleed = 20,
        Backdraft = 21,
        Overload = 22,
        Echo = 23,
        FarSong = 24,
    }

    /// <summary>What a hero plays with now. The default value is the plain hero.</summary>
    public readonly struct HeroSpec
    {
        /// <param name="upgrade">One of the two of this spec, or none yet.</param>
        public HeroSpec(SpecId spec, UpgradeId upgrade = UpgradeId.None)
        {
            if (spec != SpecId.None || upgrade != UpgradeId.None)
            {
                var def = SpecTable.Of(spec);
                if (upgrade != UpgradeId.None && upgrade != def.LeftUpgrade && upgrade != def.RightUpgrade) throw new ArgumentException($"{upgrade} is no upgrade of {spec}.", nameof(upgrade));
            }
            Spec = spec;
            Upgrade = upgrade;
        }

        public SpecId Spec { get; }
        public UpgradeId Upgrade { get; }

        public override string ToString() => $"{Spec}, {Upgrade}";
    }
}
