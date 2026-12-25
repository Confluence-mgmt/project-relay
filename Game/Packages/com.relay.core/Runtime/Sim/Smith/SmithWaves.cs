namespace Relay.Sim
{
    /// <summary>What a straight shot is besides a shot. The Smith's two waves do more than their damage, and hits have to know it.</summary>
    public enum WaveKind
    {
        /// <summary>Every other shot and hit.</summary>
        None = 0,

        /// <summary>His own strike. It meets the first hero of either team, and is over.</summary>
        Strike = 1,

        /// <summary>Thrown back by a block. It meets every enemy hero on its way once.</summary>
        Return = 2,
    }

    /// <summary>The numbers of both waves (SPEC section 10). The rules are in <see cref="CombatStage"/>.</summary>
    public static class SmithWaves
    {
        /// <summary>The line on the ground is as long and as wide. Its damage is <see cref="StrikeBp"/>. The 1 is only there because a shot has to have one.</summary>
        public static readonly ShotDef Strike = new ShotDef(0, 1, 2_000, 12_000, 18_000, pierces: false, 0);

        /// <summary>Its damage is <see cref="ReturnBp"/>.</summary>
        public static readonly ShotDef Return = new ShotDef(0, 1, 2_000, 15_000, 20_000, pierces: true, 0);

        /// <summary>Of the most HP that whoever it meets can have, rounded down. True damage: no armor helps, only a block or a brace.</summary>
        public const int StrikeBp = StatTable.SmithStrikeBp;

        /// <summary>The same. It never kills.</summary>
        public const int ReturnBp = StatTable.SmithReturnBp;

        /// <summary>Whoever does not block is pushed this far, the way the wave flies.</summary>
        public const int PushMm = 1_500;
    }
}
