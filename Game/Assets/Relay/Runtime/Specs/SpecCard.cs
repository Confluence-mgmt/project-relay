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
            Spec(SpecId.IronBody, "Iron Body", "each hit: tougher, up to +20 armor, magic resist", "weaker fists, items give you 20% less damage", "whoever walks away for 4 s");
            Spec(SpecId.KillingBlow, "Killing Blow", "Q: if all 4 jabs hit, the last punch does 150%", "10% less health", "one block, one step aside");
            Spec(SpecId.Warrior, "Warrior", "each hit given or taken: +3 damage, up to +30", "4% less health, no protection after the block", "hit, leave, come back after 5 s");
            Spec(SpecId.Vanguard, "Vanguard", "W: all enemies within 3.5 m must attack you", "25% less damage to heroes", "a dash out in time, skills instead of blows");
            Spec(SpecId.Hunter, "Hunter", "each enemy you help kill: +5 damage, all 3: +20", "reach 6.5 m instead of 7, dying costs one +5", "your death, enemies who stay together");
            Spec(SpecId.Longbow, "Longbow", "reach 7.75 m instead of 7, 6% more damage", "10% slower shots, shorter leap", "whoever gets close");

            Upgrade(UpgradeId.Mountain, "Mountain", "at full toughness nothing slows or stuns you", "slows, stuns and pushes");
            Upgrade(UpgradeId.Reversal, "Reversal", "one blocked hit makes you fully tough at once", "burst");
            Upgrade(UpgradeId.NoEscape, "No Escape", "Q: the last punch reaches 4.7 m, not 3.2 m", "runners");
            Upgrade(UpgradeId.Next, "Next!", "help to kill a hero, and Q is ready", "groups");
            Upgrade(UpgradeId.Shieldsplitter, "Shieldsplitter", "35% of Sweep (Q) goes through a block", "blockers");
            Upgrade(UpgradeId.Relentless, "Relentless", "each punch brings Shoulder (E) 2 s sooner", "runners");
            Upgrade(UpgradeId.WarCry, "War Cry", "your shout (W) reaches 5 m, not 3.5 m", "archers and groups");
            Upgrade(UpgradeId.Unbreakable, "Unbreakable", "a shield of 8% health for each one you taunt", "burst");
            Upgrade(UpgradeId.TwinArrow, "Twin Arrow", "after a leap a second arrow with 50% damage", "blockers");
            Upgrade(UpgradeId.BloodTrail, "Blood Trail", "20% faster toward enemies you still need", "runners");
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
