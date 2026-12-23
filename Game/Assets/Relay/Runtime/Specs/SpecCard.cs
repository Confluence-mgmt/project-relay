using System.Collections.Generic;
using Relay.Sim;

namespace Relay.Game
{
    /// <summary>What a card says. Short enough to be read in a fight. The numbers are those of docs/design/TREES.md, and a test compares them with the rules.</summary>
    public sealed class SpecCard
    {
        private static readonly Dictionary<SpecId, SpecCard> Specs = new Dictionary<SpecId, SpecCard>();
        private static readonly Dictionary<UpgradeId, SpecCard> Upgrades = new Dictionary<UpgradeId, SpecCard>();

        static SpecCard()
        {
            Spec(SpecId.IronBody, "Iron Body", "+2 armor and magic resist a hit, up to 20", "weaker fists, 80% of item damage", "whoever walks away for 4 s");
            Spec(SpecId.KillingBlow, "Killing Blow", "4 jabs land: the last punch does 150%", "10% less health", "one block, one step aside");
            Spec(SpecId.Warrior, "Warrior", "+3 attack damage a hit, up to 30", "4% less health, no cover after W", "hit, leave, come back after 5 s");
            Spec(SpecId.Vanguard, "Vanguard", "W: all within 3.5 m must attack you", "25% less damage to heroes", "a dash out, abilities");
            Spec(SpecId.Hunter, "Hunter", "+5 attack damage a head, all 3 give 20", "reach 6.5 m, dying costs a head", "your death, enemies who stay together");
            Spec(SpecId.Longbow, "Longbow", "reach 7.75 m, 6% more attack damage", "10% slower shots, shorter leap", "whoever gets close");

            Upgrade(UpgradeId.Mountain, "Mountain", "with all 10 layers nothing can hold you", "slows, stuns and pushes");
            Upgrade(UpgradeId.Reversal, "Reversal", "one blocked hit gives all 10 layers", "burst");
            Upgrade(UpgradeId.NoEscape, "No Escape", "the last punch reaches 4.7 m", "runners");
            Upgrade(UpgradeId.Next, "Next!", "help to kill a hero, and Q is ready", "groups");
            Upgrade(UpgradeId.Shieldsplitter, "Shieldsplitter", "35% of Sweep goes through a guard", "blockers");
            Upgrade(UpgradeId.Relentless, "Relentless", "each basic brings Shoulder 2 s sooner", "runners");
            Upgrade(UpgradeId.WarCry, "War Cry", "your shout reaches 5 m", "archers and groups");
            Upgrade(UpgradeId.Unbreakable, "Unbreakable", "a shield of 8% health for each one taunted", "burst");
            Upgrade(UpgradeId.TwinArrow, "Twin Arrow", "after a leap a second arrow for 50%", "blockers");
            Upgrade(UpgradeId.BloodTrail, "Blood Trail", "20% faster toward a missing head", "runners");
            Upgrade(UpgradeId.Nail, "Nail", "Q slows heroes by 30% for 1 s", "whoever jumps on you");
            Upgrade(UpgradeId.EagleEye, "Eagle Eye", "from 7 m on you ignore 20% of the armor", "tanks");
        }

        private SpecCard(string name, string get, string pay, string weak, string against)
        {
            Name = name;
            Get = get;
            Pay = pay;
            Weak = weak;
            Against = against;
        }

        public string Name { get; }
        public string Get { get; }

        /// <summary>Null for an upgrade: it costs nothing but the other one.</summary>
        public string Pay { get; }

        /// <summary>How the enemy beats it. Null for an upgrade.</summary>
        public string Weak { get; }

        /// <summary>What an upgrade is the answer to. Null for a spec.</summary>
        public string Against { get; }

        /// <summary>Of the upgrade if there is one, else of the spec. Null for a hero whose specs are not in the game.</summary>
        public static SpecCard Of(HeroSpec what)
        {
            SpecCard card;
            return (what.Upgrade != UpgradeId.None ? Upgrades.TryGetValue(what.Upgrade, out card) : Specs.TryGetValue(what.Spec, out card)) ? card : null;
        }

        private static void Spec(SpecId id, string name, string get, string pay, string weak) => Specs.Add(id, new SpecCard(name, get, pay, weak, null));
        private static void Upgrade(UpgradeId id, string name, string get, string against) => Upgrades.Add(id, new SpecCard(name, get, null, null, against));
    }
}
