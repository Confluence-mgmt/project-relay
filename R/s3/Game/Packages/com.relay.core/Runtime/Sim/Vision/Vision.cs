namespace Relay.Sim
{
    /// <summary>The numbers of sight (SPEC section 06).</summary>
    public static class Vision
    {
        public const int HeroRadiusMm = 12_000;
        public const int MinionRadiusMm = 7_000;
        public const int StructureRadiusMm = 14_000;

        /// <summary>From this close, edge included, brush hides nobody.</summary>
        public const int BrushSeeThroughMm = 2_000;

        /// <summary>1.5 seconds.</summary>
        public const int RevealTicks = 45;

        /// <summary>
        /// True while a reveal lasts. <paramref name="revealEnd"/> comes from <see cref="SightMap.RevealEnd"/> and is the
        /// first tick on which it is over: an attack on tick 100 reveals on ticks 100 to 144.
        /// </summary>
        public static bool IsRevealed(int revealEnd, int tick) => tick < revealEnd;
    }
}
