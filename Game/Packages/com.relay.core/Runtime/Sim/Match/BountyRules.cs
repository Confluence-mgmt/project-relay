using System;

namespace Relay.Sim
{
    /// <summary>
    /// What a hero is worth, as League of Legends does it since patch 14.21, with its changes up to 26.3 (ruling R88). The ratios, the 5 s and the
    /// four cuts are League's own. Every amount of gold is League's times <see cref="GoldRules.LeagueTenths"/>, as all gold. The rules in League's words:
    /// https://wiki.leagueoflegends.com/en-us/Champion_gold_bounties
    /// <para>Each hero has one bounty. Above zero is the positive state, below it the negative one. It is counted in units of 1/420 gold, so that
    /// a third, a fifth, a seventh, a twentieth and 1 / 3.5 are all whole. It is rounded only when gold is paid or a number is shown.</para>
    /// </summary>
    public static class BountyRules
    {
        public const int UnitsPerGold = 420;

        /// <summary>A kill of a hero with no bounty. League: 300.</summary>
        public const int BaseKillGold = 300 * GoldRules.LeagueTenths / 10;

        /// <summary>The first part of a positive bounty pays nothing. League: 100.</summary>
        public const int BufferGold = 100 * GoldRules.LeagueTenths / 10;

        /// <summary>The most a shutdown adds to one kill. What is above stays for the next life. League: 700.</summary>
        public const int MostShutdownGold = 700 * GoldRules.LeagueTenths / 10;

        /// <summary>The least a kill pays, which is a bounty of minus 100. What goes below is lost. League: 50.</summary>
        public const int LeastKillGold = 50 * GoldRules.LeagueTenths / 10;

        /// <summary>The most all helpers get together. League: 150.</summary>
        public const int MostAssistGold = 150 * GoldRules.LeagueTenths / 10;

        /// <summary>5 s after its last fight with an enemy hero a bounty takes in what was earned.</summary>
        public const int OutOfCombatTicks = 5 * Simulation.TicksPerSecond;

        /// <summary>From here on a shutdown depends on who is ahead. League: 6:00 of a match about twice as long.</summary>
        public const int SuppressionStartTick = 3 * 60 * Simulation.TicksPerSecond;

        /// <summary>The number that everybody sees is renewed this often, and when a hero dies.</summary>
        public const int ShownEveryTicks = 30 * Simulation.TicksPerSecond;

        /// <summary>It is shown in steps of this. League: 50.</summary>
        public const int ShownStepGold = 50 * GoldRules.LeagueTenths / 10;

        private const int LowestUnits = (LeastKillGold - BaseKillGold) * UnitsPerGold;
        private const int BufferUnits = BufferGold * UnitsPerGold;
        private const int MostShutdownUnits = MostShutdownGold * UnitsPerGold;

        // How much the bounty changes for each gold. That a takedown counts only 1 per 5 below zero is our reading of the notes of patch 26.1.
        // Riot has not confirmed it, and the wiki gives 1 per 3 for both.
        private const int TakedownUnits = UnitsPerGold / 3, TakedownUnitsNegative = UnitsPerGold / 5;
        private const int FarmUnits = UnitsPerGold / 20, FarmUnitsNegative = UnitsPerGold / 7;
        private const int DeathUnits = UnitsPerGold * 2 / 7; // 1 for each 3.5

        /// <summary>What a kill or an assist adds. Shutdown gold counts only for a hero whose own bounty is negative.</summary>
        /// <param name="ownBounty">The bounty of who is paid, before this.</param>
        /// <param name="gold">All of the payment.</param>
        /// <param name="shutdownGold">How much of it is shutdown.</param>
        public static int GainFromTakedown(int ownBounty, int gold, int shutdownGold = 0) =>
            ownBounty < 0 ? gold * TakedownUnitsNegative : (gold - shutdownGold) * TakedownUnits;

        /// <summary>What gold for minions and camps adds, half pay too.</summary>
        public static int GainFromFarm(int ownBounty, int gold) => gold * (ownBounty < 0 ? FarmUnitsNegative : FarmUnits);

        /// <summary>
        /// How many percent of a shutdown are left (League: suppression). Only a victim whose team is clearly ahead is worth all of it. The lead is
        /// in percent of the gold of the other team. League does not tell its thresholds and weighs levels and
        /// buildings too, so 2, 4, 6 and 8% are ours.
        /// </summary>
        /// <param name="teamGold">Of the victim's team.</param>
        public static int ShutdownPercent(int tick, int teamGold, int enemyGold)
        {
            if (tick < SuppressionStartTick) return 100;
            long lead = 100L * ((long)teamGold - enemyGold);
            if (lead <= 0 || lead < 2L * enemyGold) return 0;
            if (lead < 4L * enemyGold) return 10;
            if (lead < 6L * enemyGold) return 40;
            if (lead < 8L * enemyGold) return 70;
            return 100;
        }

        /// <summary>What a kill pays on top of <see cref="BaseKillGold"/>.</summary>
        public static int ShutdownGold(int bounty, int shutdownPercent) =>
            (int)((long)ShutdownUnits(bounty) * shutdownPercent / (100 * UnitsPerGold));

        /// <summary>All that the killer gets. In the negative state less than a normal kill.</summary>
        public static int KillGold(int bounty, int shutdownPercent)
        {
            if (bounty >= 0) return BaseKillGold + ShutdownGold(bounty, shutdownPercent);
            return Math.Max(LeastKillGold, (BaseKillGold * UnitsPerGold + bounty) / UnitsPerGold);
        }

        /// <summary>What all helpers of this kill get together.</summary>
        public static int AssistGold(int killGold) => Math.Min(MostAssistGold, killGold / 2);

        /// <summary>
        /// The bounty of who just died to enemy heroes. A shutdown is used up, whatever it paid, together with the first part that never pays, and
        /// that is all. Without one it goes down with what the death gave to the others.
        /// </summary>
        /// <param name="goldGiven">To the killer and to all helpers.</param>
        public static int AfterDeath(int bounty, int goldGiven) => bounty > BufferUnits
            ? Math.Max(0, bounty - BufferUnits - MostShutdownUnits)
            : Math.Max(LowestUnits, bounty - goldGiven * DeathUnits);

        /// <summary>The shutdown as everybody may see it, to the nearest step. 0 is not shown.</summary>
        public static int ShownGold(int bounty, int shutdownPercent)
        {
            const long step = 100L * UnitsPerGold * ShownStepGold;
            return (int)((ShutdownUnits(bounty) * (long)shutdownPercent + step / 2) / step) * ShownStepGold;
        }

        private static int ShutdownUnits(int bounty) => Math.Min(MostShutdownUnits, Math.Max(0, bounty - BufferUnits));
    }

    /// <summary>What a match remembers of the bounty of one hero. The rules are in <see cref="BountyRules"/>.</summary>
    public struct HeroBounty
    {
        /// <summary>The bounty itself, in 1/420 gold. Below zero is the negative state.</summary>
        public int Units { get; internal set; }

        /// <summary>Earned in a fight that is not over, in the same units. A death does not see it and does not take it away.</summary>
        public int WaitingUnits { get; internal set; }

        /// <summary>On this tick that fight is over, unless it goes on.</summary>
        public int OutOfCombatTick { get; internal set; }

        /// <summary>The shutdown in gold as everybody may see it: old on purpose, in steps, 0 for none. What a kill pays is worked out anew.</summary>
        public int ShownGold { get; internal set; }

        internal readonly void WriteTo(StateHasher hasher)
        {
            hasher.Add(Units);
            hasher.Add(WaitingUnits);
            hasher.Add(OutOfCombatTick);
            hasher.Add(ShownGold);
        }
    }
}
